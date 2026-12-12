using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Meio.Infrastructure.Integracoes.Das;

/// <summary>Executa exclusivamente os cenários fictícios do Integra Contador.</summary>
public sealed class ClienteDasTrial(HttpClient http)
{
    private const string BaseTrial = "https://gateway.apiserpro.serpro.gov.br/integra-contador-trial/v1/";
    private const string TokenDemonstracao = "06aef429-a981-3ec5-a1f8-71d38d86481e";

    /// <summary>Solicita o PDF fictício do PGMEI, com consolidação opcional.</summary>
    public Task<JsonElement> GerarAsync(DateOnly? consolidacao, CancellationToken cancelamento)
    {
        var dados = new Dictionary<string, string> { ["periodoApuracao"] = "201901" };
        if (consolidacao is { } data)
        {
            dados["dataConsolidacao"] = data.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        }

        return EnviarAsync("Emitir", "PGMEI", "GERARDASPDF21", "00000000000100", dados, cancelamento);
    }

    /// <summary>Consulta o intervalo fictício publicado no cenário PAGTOWEB.</summary>
    public Task<JsonElement> ConsultarPagamentosAsync(CancellationToken cancelamento) =>
        EnviarAsync("Consultar", "PAGTOWEB", "PAGAMENTOS71", "99999999999999", new
        {
            intervaloDataArrecadacao = new
            {
                dataInicial = "2019-09-01",
                dataFinal = "2019-11-30"
            },
            primeiroDaPagina = 0,
            tamanhoDaPagina = 100
        }, cancelamento);

    private async Task<JsonElement> EnviarAsync(
        string operacao, string sistema, string servico, string cnpjFicticio, object dados, CancellationToken ct)
    {
        var participante = new
        {
            numero = cnpjFicticio,
            tipo = 2
        };
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, BaseTrial + operacao);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TokenDemonstracao);
        requisicao.Headers.Accept.ParseAdd("text/plain");
        requisicao.Content = JsonContent.Create(new
        {
            contratante = participante,
            autorPedidoDados = participante,
            contribuinte = participante,
            pedidoDados = new
            {
                idSistema = sistema,
                idServico = servico,
                versaoSistema = "1.0",
                dados = JsonSerializer.Serialize(dados)
            }
        });

        using var resposta = await http.SendAsync(requisicao, ct);
        resposta.EnsureSuccessStatusCode();
        using var envelope = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync(ct));
        var retorno = envelope.RootElement;
        if (retorno.ValueKind != JsonValueKind.Object
            || !retorno.TryGetProperty("status", out var status)
            || !int.TryParse(status.ToString(), out var codigo))
        {
            throw new InvalidDataException("O Trial devolveu um envelope sem status válido.");
        }

        if (codigo is < 200 or >= 300)
        {
            throw new InvalidDataException($"O Trial devolveu o status de negócio {codigo}.");
        }

        if (!retorno.TryGetProperty("dados", out var conteudo) || conteudo.ValueKind != JsonValueKind.String)
        {
            throw new InvalidDataException("O Trial devolveu um envelope sem dados serializados.");
        }

        using var resultado = JsonDocument.Parse(conteudo.GetString()!);
        if (resultado.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("O Trial devolveu dados em formato diferente de uma lista.");
        }

        return resultado.RootElement.Clone();
    }
}
