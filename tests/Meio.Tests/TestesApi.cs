using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Testes;

[TestClass]
public sealed class TestesApi
{
    [TestMethod]
    public async Task SimulacaoDeclaracaoAnualUsaRevisaoEPrazoConfigurados()
    {
        using var fabrica = CriarApi("Development", ("RegrasDeNegocio:Revisao", "test-override"),
            ("RegrasDeNegocio:DiaVencimentoDeclaracaoAnual", "30"));
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.PostAsJsonAsync("/api/development/rule-previews/annual-declaration",
            new
            {
                referenceYear = 2027
            });
        resposta.EnsureSuccessStatusCode();

        var resultado = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("test-override", resultado.GetProperty("revision").GetString());
        Assert.AreEqual("2028-05-30", resultado.GetProperty("ordinaryDueDate").GetString());
    }

    [TestMethod]
    public async Task DataEDiaSelecionadosInvalidosRetornamErrosDeValidacao()
    {
        using var fabrica = CriarApi("Development");
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.PostAsJsonAsync("/api/development/rule-previews/recurring-invoice",
            new
            {
                month = "2027-02-05",
                asOf = "2027-02-28",
                paused = false,
                authorizationConfirmed = true,
                accountAllowsIssuance = true,
                dayOfMonth = 31
            });

        Assert.AreEqual(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.AreEqual("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        var problema = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.IsTrue(problema.TryGetProperty("errors", out var erros));
        Assert.IsTrue(erros.TryGetProperty("DayOfMonth", out _));
    }

    [TestMethod]
    public async Task CampoObrigatorioAusenteRetornaErro()
    {
        using var fabrica = CriarApi("Development");
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.PostAsJsonAsync("/api/development/rule-previews/subscription",
            new
            {
                paymentStatus = "None",
                asOf = "2027-02-01"
            });

        Assert.AreEqual(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [TestMethod]
    public async Task OpenApiListaRotasDeSimulacaoEmDesenvolvimento()
    {
        using var fabrica = CriarApi("Development");
        using var cliente = fabrica.CreateClient();

        var documento = await cliente.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.IsTrue(documento.GetProperty("paths").TryGetProperty("/api/development/rule-previews/das", out _));

        var esquemas = documento.GetProperty("components").GetProperty("schemas");
        var estadosPagamento = esquemas.GetProperty("SubscriptionPaymentStatus").GetProperty("enum");

        Assert.IsTrue(esquemas.TryGetProperty("DasPreview", out _));
        Assert.IsTrue(esquemas.TryGetProperty("RevenueBand", out _));
        Assert.IsTrue(estadosPagamento.EnumerateArray().Any(estado => estado.GetString() == "Unpaid"));
    }

    [TestMethod]
    public async Task ProducaoExpoeSaudeENaoExpoeSimulacoesOuOpenApi()
    {
        using var fabrica = CriarApi("Production");
        using var cliente = fabrica.CreateClient();

        using var respostaVida = await cliente.GetAsync("/health/live");
        using var respostaProntidao = await cliente.GetAsync("/health/ready");
        using var respostaOpenApi = await cliente.GetAsync("/openapi/v1.json");
        using var simulador = await cliente.PostAsJsonAsync("/api/development/rule-previews/annual-declaration",
            new
            {
                referenceYear = 2027
            });

        Assert.AreEqual(HttpStatusCode.OK, respostaVida.StatusCode);
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, respostaProntidao.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, respostaOpenApi.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, simulador.StatusCode);
    }

    [TestMethod]
    [DataRow("Server=banco-remoto.example.test;Database=meio")]
    [DataRow("Server=localhost;Database=outra_base")]
    public void PerfilLocalRecusaDestinoNaoAutorizado(string conexao)
    {
        using var fabrica = CriarApi("Development", ("Migracoes:AplicarNoInicio", "true"),
            ("ConnectionStrings:DefaultConnection", conexao));

        var falha = Assert.ThrowsExactly<InvalidOperationException>(() => fabrica.CreateClient());
        StringAssert.Contains(falha.Message, "Configure o MySQL local do Meio");
    }

    private static WebApplicationFactory<Program> CriarApi(
        string ambiente,
        params (string Chave, string Valor)[] substituicoes)
    {
        var configuracoes = substituicoes.ToDictionary(item => item.Chave, item => (string?)item.Valor);
        configuracoes.TryAdd("ConnectionStrings:DefaultConnection", "");
        return new WebApplicationFactory<Program>().WithWebHostBuilder(construtor =>
        {
            construtor.UseEnvironment(ambiente);
            construtor.ConfigureAppConfiguration((_, configuracao) =>
            {
                configuracao.AddInMemoryCollection(configuracoes);
            });
        });
    }
}
