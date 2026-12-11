using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Xml;
using System.Xml.Schema;
using Meio.Infrastructure.Integracoes.Nfse;

namespace Meio.Api.Servicos.Fiscal;

internal static class HomologacaoNfse
{
    public const string Comando = "homologar-nfse";
    private const int LimiteResposta = 1_048_576;
    private static readonly Uri EnderecoRestrito =
        new("https://sefin.producaorestrita.nfse.gov.br/API/SefinNacional/");

    public static async Task<int> ExecutarAsync(IConfiguration configuracao, string[] argumentos)
    {
        if (argumentos is not [("validar" or "emitir" or "conciliar") and var acao, var argumento])
        {
            Console.Error.WriteLine("Use homologar-nfse validar|emitir <DPS.xml> ou homologar-nfse conciliar <Id da DPS>.");
            return 2;
        }

        try
        {
            var fiscal = configuracao.GetSection("Nfse:Homologacao");
            using var certificado = CarregarCertificado(fiscal);
            if (acao == "conciliar")
            {
                using var http = CriarHttp(certificado, fiscal);
                var consulta = await new ClienteSefin(http).ConciliarAsync(argumento, CancellationToken.None);
                return await ExibirAsync(consulta, ObterPastaSaida(fiscal), argumento);
            }

            await using var entrada = File.OpenRead(argumento);
            var declaracao = DeclaracaoSefin.Assinar(
                entrada, Exigir(fiscal, "PastaEsquemas"), Exigir(fiscal, "CnpjEmitente"), certificado);
            if (acao == "validar")
            {
                Console.WriteLine("DPS assinada e validada localmente contra os XSD da versão 1.02.");
                return 0;
            }

            using var transporte = CriarHttp(certificado, fiscal);
            var saida = ObterPastaSaida(fiscal);
            await ReservarEnvioAsync(saida, declaracao.Identificador);
            var cliente = new ClienteSefin(transporte);
            var resultado = await cliente.EmitirAsync(declaracao, CancellationToken.None);

            if (resultado.Situacao != SituacaoSefin.Autorizada)
            {
                Console.WriteLine("Emissão sem autorização confirmada. Consulte a mesma DPS antes de decidir nova ação.");
                return await ExibirAsync(resultado, saida, declaracao.Identificador);
            }

            await ExibirAsync(resultado, saida, declaracao.Identificador);
            var conciliacao = await cliente.ConciliarAsync(declaracao.Identificador, CancellationToken.None);
            if (conciliacao.Situacao != SituacaoSefin.Autorizada || conciliacao.Chave != resultado.Chave)
            {
                Console.Error.WriteLine("Nota autorizada. Falta confirmar a mesma chave pelas rotas de consulta.");
                return 3;
            }

            Console.WriteLine("Conciliação confirmada pelo identificador da DPS e pela chave da nota.");
            return 0;
        }
        catch (Exception erro) when (
            erro is InvalidOperationException or ArgumentException or InvalidDataException or IOException
                or UnauthorizedAccessException or CryptographicException or XmlException or XmlSchemaException)
        {
            var mensagem = erro switch
            {
                XmlSchemaException => "Falha na validação do XSD. Revise a DPS e o pacote oficial 1.02.",
                XmlException => "XML inválido ou dependência XSD não reconhecida.",
                CryptographicException => "Falha ao carregar ou usar o e-CNPJ. Confira o arquivo PFX e sua senha.",
                InvalidDataException or InvalidOperationException => erro.Message,
                _ => "Confira o identificador, os arquivos e as permissões de acesso."
            };
            Console.Error.WriteLine(mensagem);
            return 2;
        }
    }

    private static X509Certificate2 CarregarCertificado(IConfiguration fiscal)
    {
        var certificado = X509CertificateLoader.LoadPkcs12FromFile(
            Exigir(fiscal, "Certificado"),
            Exigir(fiscal, "SenhaCertificado"),
            OperatingSystem.IsMacOS() ? X509KeyStorageFlags.DefaultKeySet : X509KeyStorageFlags.EphemeralKeySet);
        var agora = DateTime.UtcNow;
        if (certificado.HasPrivateKey && agora >= certificado.NotBefore.ToUniversalTime()
            && agora <= certificado.NotAfter.ToUniversalTime())
        {
            return certificado;
        }

        certificado.Dispose();
        throw new InvalidOperationException("A homologação exige um e-CNPJ vigente com chave privada.");
    }

    private static HttpClient CriarHttp(X509Certificate2 certificado, IConfiguration fiscal)
    {
        var endereco = EnderecoRestrito;
        if (fiscal["Endereco"] is { Length: > 0 } enderecoConfigurado)
        {
            if (!Uri.TryCreate(enderecoConfigurado, UriKind.Absolute, out var alternativo)
                || alternativo.Scheme != Uri.UriSchemeHttps || alternativo.Host != EnderecoRestrito.Host
                || !alternativo.IsDefaultPort || alternativo.UserInfo != "" || alternativo.Query != ""
                || alternativo.Fragment != "" || !alternativo.AbsolutePath.EndsWith('/'))
            {
                throw new InvalidOperationException("Use um endereço HTTPS oficial da SEFIN em Produção Restrita.");
            }

            endereco = alternativo;
        }

        var transporte = new HttpClientHandler
        {
            ClientCertificateOptions = ClientCertificateOption.Manual,
            AllowAutoRedirect = false
        };
        transporte.ClientCertificates.Add(certificado);
        return new HttpClient(transporte)
        {
            BaseAddress = endereco,
            MaxResponseContentBufferSize = LimiteResposta,
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    private static string ObterPastaSaida(IConfiguration fiscal)
    {
        var pasta = Exigir(fiscal, "PastaSaida");
        if (!Directory.Exists(pasta))
        {
            throw new InvalidOperationException("Crie a pasta privada de saída antes de enviar ou consultar.");
        }

        return pasta;
    }

    private static async Task ReservarEnvioAsync(string saida, string identificador)
    {
        var caminho = Path.Combine(saida, identificador + ".tentativa");
        if (File.Exists(caminho))
        {
            throw new InvalidOperationException("Já há uma tentativa para a DPS. Use o comando conciliar.");
        }

        await using var reserva = AbrirArquivoNovo(caminho);
        await using var registro = new StreamWriter(reserva);
        await registro.WriteLineAsync(DateTimeOffset.UtcNow.ToString("O"));
    }

    private static async Task<int> ExibirAsync(ResultadoSefin resultado, string saida, string identificador)
    {
        var codigoHttp = resultado.CodigoHttp is { } codigo ? ((int)codigo).ToString() : "indisponível";
        Console.WriteLine($"SEFIN Produção Restrita. Situação: {resultado.Situacao}. HTTP: {codigoHttp}.");
        if (resultado.Codigos is { Count: > 0 })
        {
            Console.WriteLine("Códigos fiscais: " + string.Join(", ", resultado.Codigos));
        }

        if (resultado.Situacao != SituacaoSefin.Autorizada || resultado.Xml is null)
        {
            return 3;
        }

        var caminho = Path.Combine(saida, identificador + "-nfse.xml");
        if (File.Exists(caminho))
        {
            if (await File.ReadAllTextAsync(caminho) != resultado.Xml)
            {
                throw new InvalidOperationException("O XML consultado diverge do arquivo guardado para esta DPS.");
            }
        }
        else
        {
            var temporario = Path.Combine(saida, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                await using (var arquivo = AbrirArquivoNovo(temporario))
                await using (var gravador = new StreamWriter(arquivo))
                {
                    await gravador.WriteAsync(resultado.Xml);
                }

                File.Move(temporario, caminho);
            }
            finally
            {
                File.Delete(temporario);
            }
        }

        Console.WriteLine("XML autorizado disponível na pasta privada de saída.");
        return 0;
    }

    private static FileStream AbrirArquivoNovo(string caminho)
    {
        var opcoes = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Options = FileOptions.Asynchronous
        };
        if (!OperatingSystem.IsWindows())
        {
            opcoes.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return new FileStream(caminho, opcoes);
    }

    private static string Exigir(IConfiguration configuracao, string chave) =>
        configuracao[chave] is { } valor && !string.IsNullOrWhiteSpace(valor)
            ? valor
            : throw new InvalidOperationException($"Configure Nfse:Homologacao:{chave}.");
}
