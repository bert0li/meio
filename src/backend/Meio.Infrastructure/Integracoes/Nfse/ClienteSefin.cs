using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Meio.Infrastructure.Integracoes.Nfse;

/// <summary>Cliente do autorizador nacional para emissão e conciliação de NFS-e.</summary>
public sealed class ClienteSefin(HttpClient http)
{
    private const int LimiteResposta = 1_048_576;
    private static readonly XNamespace NamespaceFiscal = "http://www.sped.fazenda.gov.br/nfse";

    /// <summary>Transmite uma única vez. Uma resposta inconclusiva deve ser conciliada pela DPS.</summary>
    public async Task<ResultadoSefin> EmitirAsync(DeclaracaoSefin declaracao, CancellationToken cancelamento)
    {
        var corpo = new
        {
            dpsXmlGZipB64 = Compactar(declaracao.Xml)
        };
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "nfse")
        {
            Content = JsonContent.Create(corpo)
        };

        return await EnviarAsync(
            requisicao, raiz => LerNota(raiz, declaracao.Identificador), cancelamento);
    }

    /// <summary>Consulta a chave pelo identificador original da DPS e recupera o XML autorizado.</summary>
    public async Task<ResultadoSefin> ConciliarAsync(string identificador, CancellationToken cancelamento)
    {
        if (!DeclaracaoSefin.IdentificadorValido(identificador))
        {
            throw new ArgumentException("Identificador da DPS inválido.", nameof(identificador));
        }

        using var consulta = new HttpRequestMessage(HttpMethod.Get, "dps/" + identificador);
        var resultado = await EnviarAsync(consulta, raiz =>
        {
            var chave = LerTexto(raiz, "chaveAcesso");
            return ChaveValida(chave)
                ? new ResultadoSefin(SituacaoSefin.Localizada, Chave: chave)
                : new ResultadoSefin(SituacaoSefin.Inconclusiva);
        }, cancelamento);

        if (resultado.Situacao != SituacaoSefin.Localizada)
        {
            return resultado;
        }

        using var pedidoXml = new HttpRequestMessage(HttpMethod.Get, "nfse/" + resultado.Chave);
        return await EnviarAsync(
            pedidoXml, raiz => LerNota(raiz, identificador, resultado.Chave), cancelamento);
    }

    private async Task<ResultadoSefin> EnviarAsync(
        HttpRequestMessage requisicao,
        Func<JsonElement, ResultadoSefin> interpretar,
        CancellationToken cancelamento)
    {
        try
        {
            using var resposta = await http.SendAsync(requisicao, cancelamento);
            if (resposta.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
            {
                return new ResultadoSefin(SituacaoSefin.AcessoNegado, resposta.StatusCode);
            }

            if (resposta.StatusCode == HttpStatusCode.NotFound)
            {
                return new ResultadoSefin(SituacaoSefin.NaoLocalizada, resposta.StatusCode);
            }

            using var json = JsonDocument.Parse(await resposta.Content.ReadAsByteArrayAsync(cancelamento));
            if (resposta.IsSuccessStatusCode)
            {
                return interpretar(json.RootElement) with
                {
                    CodigoHttp = resposta.StatusCode
                };
            }

            var codigos = LerCodigos(json.RootElement);
            // A rejeição deve ser fiscal e explícita. Outros retornos ficam para conciliação.
            var rejeitada = requisicao.Method == HttpMethod.Post
                && resposta.StatusCode == HttpStatusCode.BadRequest && codigos.Count > 0;
            return new ResultadoSefin(
                rejeitada ? SituacaoSefin.Rejeitada : SituacaoSefin.Inconclusiva,
                resposta.StatusCode,
                Codigos: codigos);
        }
        catch (Exception erro) when (erro is HttpRequestException or IOException or JsonException
            or FormatException or XmlException or DecoderFallbackException or InvalidDataException
            || erro is OperationCanceledException && !cancelamento.IsCancellationRequested)
        {
            return new ResultadoSefin(SituacaoSefin.Inconclusiva);
        }
    }

    private static ResultadoSefin LerNota(JsonElement raiz, string identificador, string? chaveConsultada = null)
    {
        var chave = LerTexto(raiz, "chaveAcesso") ?? chaveConsultada;
        if (!ChaveValida(chave) || (chaveConsultada is not null && chaveConsultada != chave)
            || LerTexto(raiz, "nfseXmlGZipB64") is not { } compactado)
        {
            return new ResultadoSefin(SituacaoSefin.Inconclusiva);
        }

        using var entrada = new MemoryStream(Convert.FromBase64String(compactado));
        using var gzip = new GZipStream(entrada, CompressionMode.Decompress);
        using var dados = new MemoryStream();
        var bloco = new byte[8192];
        int quantidade;
        while ((quantidade = gzip.Read(bloco)) > 0)
        {
            if (dados.Length + quantidade > LimiteResposta)
            {
                throw new InvalidDataException("O XML autorizado excede o limite previsto.");
            }

            dados.Write(bloco, 0, quantidade);
        }

        dados.Position = 0;
        using var leitor = XmlReader.Create(dados, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = LimiteResposta
        });
        var documento = XDocument.Load(leitor, LoadOptions.PreserveWhitespace);
        var nota = documento.Root?.Element(NamespaceFiscal + "infNFSe");
        var idRecebido = nota?.Element(NamespaceFiscal + "DPS")?.Element(NamespaceFiscal + "infDPS")?.Attribute("Id");
        if (documento.Root?.Name != NamespaceFiscal + "NFSe" || idRecebido?.Value != identificador
            || nota?.Attribute("Id")?.Value != "NFS" + chave)
        {
            return new ResultadoSefin(SituacaoSefin.Inconclusiva);
        }

        dados.Position = 0;
        using var textoXml = new StreamReader(dados, new UTF8Encoding(false, true));
        return new ResultadoSefin(SituacaoSefin.Autorizada, Chave: chave, Xml: textoXml.ReadToEnd());
    }

    private static bool ChaveValida(string? chave) =>
        chave is not null && Regex.IsMatch(chave, @"\A[A-Z0-9]{50}\z");

    private static string? LerTexto(JsonElement raiz, string nome) =>
        raiz.ValueKind == JsonValueKind.Object && raiz.TryGetProperty(nome, out var valor)
        && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;

    private static List<string> LerCodigos(JsonElement raiz)
    {
        var codigos = new List<string>();
        if (raiz.ValueKind != JsonValueKind.Object || !raiz.TryGetProperty("erros", out var erros)
            || erros.ValueKind != JsonValueKind.Array)
        {
            return codigos;
        }

        foreach (var item in erros.EnumerateArray())
        {
            if ((LerTexto(item, "Codigo") ?? LerTexto(item, "codigo")) is { } codigo
                && Regex.IsMatch(codigo, @"\A[A-Z][0-9]{3,5}\z"))
            {
                codigos.Add(codigo);
            }
        }

        return codigos;
    }

    private static string Compactar(string xml)
    {
        using var destino = new MemoryStream();
        using (var gzip = new GZipStream(destino, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(xml));
        }

        return Convert.ToBase64String(destino.ToArray());
    }
}

/// <summary>Classificação operacional da resposta oficial.</summary>
public enum SituacaoSefin
{
    Autorizada,
    Localizada,
    Rejeitada,
    NaoLocalizada,
    AcessoNegado,
    Inconclusiva
}

/// <summary>Resultado com os identificadores, o XML autorizado ou os códigos fiscais retornados.</summary>
public sealed record ResultadoSefin(
    SituacaoSefin Situacao,
    HttpStatusCode? CodigoHttp = null,
    string? Chave = null,
    string? Xml = null,
    IReadOnlyList<string>? Codigos = null);
