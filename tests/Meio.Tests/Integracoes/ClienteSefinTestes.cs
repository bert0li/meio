using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using Meio.Infrastructure.Integracoes.Nfse;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Tests.Integracoes;

[TestClass]
public sealed class ClienteSefinTestes
{
    private const string IdDps = "DPS355030821234567800019000001000000000000001";
    private const string Chave = "35503081123456780001900000000000001261200001AB1210";

    [TestMethod]
    public async Task EnviaDeclaracaoCompactadaEConservaXmlAutorizado()
    {
        const string declaracao = "<DPS>Desenvolvimento</DPS>";
        var xml = CriarXmlNota(IdDps);
        using var http = CriarHttp(async requisicao =>
        {
            Assert.AreEqual(HttpMethod.Post, requisicao.Method);
            Assert.AreEqual("/API/SefinNacional/nfse", requisicao.RequestUri!.AbsolutePath);
            using var json = JsonDocument.Parse(await requisicao.Content!.ReadAsStringAsync());
            using var entrada = new MemoryStream(Convert.FromBase64String(
                json.RootElement.GetProperty("dpsXmlGZipB64").GetString()!));
            using var gzip = new GZipStream(entrada, CompressionMode.Decompress);
            using var leitor = new StreamReader(gzip);
            Assert.AreEqual(declaracao, await leitor.ReadToEndAsync());
            return ResponderNota(xml);
        });

        var resultado = await new ClienteSefin(http).EmitirAsync(new DeclaracaoSefin(IdDps, declaracao), default);

        Assert.AreEqual(SituacaoSefin.Autorizada, resultado.Situacao);
        Assert.AreEqual(Chave, resultado.Chave);
        Assert.AreEqual(xml, resultado.Xml);
    }

    [TestMethod]
    public async Task ConciliaPeloIdEConsultaNotaPelaChaveSemRepetirEnvio()
    {
        var caminhoDps = "/API/SefinNacional/dps/" + IdDps;
        var caminhoNota = "/API/SefinNacional/nfse/" + Chave;
        var consultas = new List<string>();
        using var http = CriarHttp(requisicao =>
        {
            Assert.AreEqual(HttpMethod.Get, requisicao.Method);
            var caminho = requisicao.RequestUri!.AbsolutePath;
            consultas.Add(caminho);
            return Task.FromResult(caminho == caminhoDps
                ? Responder(HttpStatusCode.OK, new
                {
                    chaveAcesso = Chave
                })
                : ResponderNota(CriarXmlNota(IdDps)));
        });

        var resultado = await new ClienteSefin(http).ConciliarAsync(IdDps, default);

        CollectionAssert.AreEqual(new[] { caminhoDps, caminhoNota }, consultas);
        Assert.AreEqual(SituacaoSefin.Autorizada, resultado.Situacao);
    }

    [TestMethod]
    public async Task RetornoComOutraDpsPrecisaSerConciliado()
    {
        using var http = CriarHttp(_ => Task.FromResult(ResponderNota(CriarXmlNota(IdDps[..^1] + "2"))));

        var resultado = await new ClienteSefin(http).EmitirAsync(new DeclaracaoSefin(IdDps, "<DPS/>"), default);

        Assert.AreEqual(SituacaoSefin.Inconclusiva, resultado.Situacao);
        Assert.IsNull(resultado.Xml);
    }

    [TestMethod]
    public async Task FalhaDeRedeNaoRepetePost()
    {
        var chamadas = 0;
        using var http = CriarHttp(_ =>
        {
            chamadas++;
            throw new HttpRequestException();
        });

        var resultado = await new ClienteSefin(http).EmitirAsync(new DeclaracaoSefin(IdDps, "<DPS/>"), default);

        Assert.AreEqual(1, chamadas);
        Assert.AreEqual(SituacaoSefin.Inconclusiva, resultado.Situacao);
    }

    private static string CriarXmlNota(string idDps) =>
        $"""
         <?xml version="1.0" encoding="UTF-8"?>
         <NFSe xmlns="http://www.sped.fazenda.gov.br/nfse">
           <infNFSe Id="NFS{Chave}"><DPS><infDPS Id="{idDps}"/></DPS></infNFSe>
         </NFSe>
         """;

    private static HttpResponseMessage ResponderNota(string xml)
    {
        using var destino = new MemoryStream();
        using (var gzip = new GZipStream(destino, CompressionLevel.Fastest, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(xml));
        }

        return Responder(HttpStatusCode.OK, new
        {
            chaveAcesso = Chave,
            nfseXmlGZipB64 = Convert.ToBase64String(destino.ToArray())
        });
    }

    private static HttpResponseMessage Responder(HttpStatusCode codigo, object corpo) =>
        new(codigo)
        {
            Content = new StringContent(JsonSerializer.Serialize(corpo), Encoding.UTF8, "application/json")
        };

    private static HttpClient CriarHttp(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) =>
        new(new TransporteTeste(responder))
        {
            BaseAddress = new Uri("https://sefin.producaorestrita.nfse.gov.br/API/SefinNacional/")
        };

    private sealed class TransporteTeste(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => responder(request);
    }
}
