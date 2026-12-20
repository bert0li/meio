using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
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
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var documento = await cliente.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.IsTrue(documento.GetProperty("paths").TryGetProperty("/api/development/rule-previews/das", out _));

        var esquemas = documento.GetProperty("components").GetProperty("schemas");
        var estadosPagamento = esquemas.GetProperty("SubscriptionPaymentStatus").GetProperty("enum");

        Assert.IsTrue(esquemas.TryGetProperty("DasPreview", out _));
        Assert.IsTrue(esquemas.TryGetProperty("RevenueBand", out _));
        Assert.IsTrue(estadosPagamento.EnumerateArray().Any(estado => estado.GetString() == "Unpaid"));
    }

    [TestMethod]
    public async Task PaginaInicialESwaggerLocalSaoServidosComPoliticaDeConteudo()
    {
        using var fabrica = CriarApi("Development");
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        using var raiz = await cliente.GetAsync("/");
        Assert.AreEqual(HttpStatusCode.OK, raiz.StatusCode);
        StringAssert.Contains(await raiz.Content.ReadAsStringAsync(), "Entrar no sistema");
        StringAssert.Contains(raiz.Headers.GetValues("Content-Security-Policy").Single(), "style-src 'self'");
        using var estilos = await cliente.GetAsync("/_content/Meio.Web/css/meio.css");
        Assert.AreEqual(HttpStatusCode.OK, estilos.StatusCode);

        using var pagina = await cliente.GetAsync("/swagger/index.html");
        Assert.AreEqual(HttpStatusCode.OK, pagina.StatusCode);
        StringAssert.Contains(await pagina.Content.ReadAsStringAsync(), "Documentação da API do Meio");
        StringAssert.Contains(pagina.Headers.GetValues("Content-Security-Policy").Single(), "connect-src 'self'");
        Assert.IsTrue(pagina.Headers.CacheControl?.NoStore);

        using var script = await cliente.GetAsync("/swagger/swagger-ui-bundle.js");
        Assert.AreEqual(HttpStatusCode.OK, script.StatusCode);
        Assert.AreEqual("text/javascript", script.Content.Headers.ContentType?.MediaType);
    }

    [TestMethod]
    [DataRow("https://localhost", false)]
    [DataRow("https://externo.example.test", true)]
    [DataRow("http://localhost", true)]
    public async Task SwaggerEOpenApiRecusamAcessoForaDoHttpsLocal(string endereco, bool loopback)
    {
        using var fabrica = CriarApi("Development", ("Testes:Loopback", loopback.ToString()),
            ("AllowedHosts", "localhost;externo.example.test"));
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(endereco),
            AllowAutoRedirect = false
        });

        using var swagger = await cliente.GetAsync("/swagger/index.html");
        using var openApi = await cliente.GetAsync("/openapi/v1.json");

        Assert.AreEqual(HttpStatusCode.NotFound, swagger.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, openApi.StatusCode);
    }

    [TestMethod]
    public async Task ProducaoExpoeSaudeENaoExpoeSimulacoesOuOpenApi()
    {
        using var fabrica = CriarApi("Production");
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        using var respostaVida = await cliente.GetAsync("/health/live");
        using var respostaProntidao = await cliente.GetAsync("/health/ready");
        using var respostaOpenApi = await cliente.GetAsync("/openapi/v1.json");
        using var respostaSwagger = await cliente.GetAsync("/swagger/index.html");
        using var respostaRecursoSwagger = await cliente.GetAsync("/swagger/swagger-ui-bundle.js");
        using var simulador = await cliente.PostAsJsonAsync("/api/development/rule-previews/annual-declaration",
            new
            {
                referenceYear = 2027
            });

        Assert.AreEqual(HttpStatusCode.OK, respostaVida.StatusCode);
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, respostaProntidao.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, respostaOpenApi.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, respostaSwagger.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, respostaRecursoSwagger.StatusCode);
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

    [TestMethod]
    public async Task DesenvolvimentoSemMySqlExpoeSimulacoesEPreservaRotasProtegidasFechadas()
    {
        using var fabrica = CriarApi("Development");
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        using var saude = await cliente.GetAsync("/health/live");
        using var documentacao = await cliente.GetAsync("/openapi/v1.json");
        using var conta = await cliente.GetAsync("/api/acesso/conta");
        using var empresas = await cliente.GetAsync("/api/mei/empresas");

        Assert.AreEqual(HttpStatusCode.OK, saude.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, documentacao.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, conta.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, empresas.StatusCode);
    }

    [TestMethod]
    public void ProducaoComBancoExigeConfiguracaoDeIdentidade()
    {
        using var fabrica = CriarApi("Production",
            ("ConnectionStrings:DefaultConnection", "Server=localhost;Database=meio"),
            ("Correio:Servidor", "smtp.example.test"),
            ("Correio:Remetente", "meio@example.test"));

        var falha = Assert.ThrowsExactly<OptionsValidationException>(() => fabrica.CreateClient());
        StringAssert.Contains(falha.Message, "Configure a origem HTTPS e a chave de assinatura JWT do Meio.");
    }

    [TestMethod]
    public void DesenvolvimentoRecusaSmtpExternoSemStartTls()
    {
        using var fabrica = CriarApi("Development",
            ("ConnectionStrings:DefaultConnection", "Server=localhost;Database=meio"),
            ("Correio:Servidor", "smtp.example.test"),
            ("Correio:UsarStartTls", "false"));

        var falha = Assert.ThrowsExactly<OptionsValidationException>(() => fabrica.CreateClient());
        StringAssert.Contains(falha.Message, "Confira Correio:Servidor");
    }

    [TestMethod]
    public async Task CorsAutorizaSomenteOrigemExataSemCredenciais()
    {
        using var fabrica = CriarApi("Development",
            ("SegurancaApi:OrigensCorsPermitidas:0", "https://cliente.example.test"));
        using var cliente = fabrica.CreateClient();

        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/mei/empresas");
        preflight.Headers.Add("Origin", "https://cliente.example.test");
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type,authorization");
        using var permitido = await cliente.SendAsync(preflight);
        Assert.AreEqual(HttpStatusCode.NoContent, permitido.StatusCode);
        Assert.AreEqual("https://cliente.example.test",
            permitido.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.IsFalse(permitido.Headers.Contains("Access-Control-Allow-Credentials"));
        StringAssert.Contains(permitido.Headers.GetValues("Access-Control-Allow-Headers").Single(), "Authorization",
            StringComparison.OrdinalIgnoreCase);

        using var alheio = new HttpRequestMessage(HttpMethod.Get, "/api/mei/empresas");
        alheio.Headers.Add("Origin", "https://outro.cliente.example.test");
        using var recusado = await cliente.SendAsync(alheio);
        Assert.IsFalse(recusado.Headers.Contains("Access-Control-Allow-Origin"));

        using var saude = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        saude.Headers.Add("Origin", "https://cliente.example.test");
        using var respostaSaude = await cliente.SendAsync(saude);
        Assert.IsFalse(respostaSaude.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [TestMethod]
    [DataRow("*")]
    [DataRow("https://cliente.example.test/caminho")]
    [DataRow("http://cliente.example.test")]
    public void CorsRejeitaConfiguracaoInvalida(string origem)
    {
        using var fabrica = CriarApi("Development", ("SegurancaApi:OrigensCorsPermitidas:0", origem));
        Assert.ThrowsExactly<OptionsValidationException>(() => fabrica.CreateClient());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task LimiteDeLoginSoUsaIpEncaminhadoPorProxyConfiavel(bool proxyConfiavel)
    {
        using var fabrica = CriarApi("Development",
            ("Testes:Loopback", "false"),
            ("SegurancaApi:ProxyConfiavel", proxyConfiavel ? "192.0.2.10" : ""),
            ("SegurancaApi:RequisicoesLoginPorMinuto", "1"));
        using var cliente = fabrica.CreateClient();

        using var primeiro = await AcessarLoginAsync(cliente, "192.0.2.15");
        Assert.AreEqual(HttpStatusCode.NotFound, primeiro.StatusCode);
        using var segundo = await AcessarLoginAsync(cliente, "192.0.2.16");
        Assert.AreEqual(proxyConfiavel ? HttpStatusCode.NotFound : HttpStatusCode.TooManyRequests, segundo.StatusCode);
        using var repeticao = await AcessarLoginAsync(cliente, "192.0.2.15");
        Assert.AreEqual(HttpStatusCode.TooManyRequests, repeticao.StatusCode);
        Assert.IsNotNull(repeticao.Headers.RetryAfter?.Delta);
        Assert.AreEqual("application/problem+json", repeticao.Content.Headers.ContentType?.MediaType);

        using var respostaSaude = await cliente.GetAsync("/health/live");
        Assert.AreEqual(HttpStatusCode.OK, respostaSaude.StatusCode);
    }

    [TestMethod]
    public async Task ProducaoRestringeHttpsECabecalhosDeHost()
    {
        using var fabrica = CriarApi("Production", ("AllowedHosts", "localhost;servico.example.test"));
        using var cliente = fabrica.CreateClient();

        using var semTls = await cliente.GetAsync("http://servico.example.test/api/mei/empresas");
        Assert.AreEqual(HttpStatusCode.BadRequest, semTls.StatusCode);

        using var hostExterno = await cliente.GetAsync("https://nao-autorizado.example.test/health/live");
        Assert.AreEqual(HttpStatusCode.BadRequest, hostExterno.StatusCode);

        using var tls = await cliente.GetAsync("https://servico.example.test/health/live");
        Assert.AreEqual(HttpStatusCode.OK, tls.StatusCode);
        Assert.IsTrue(tls.Headers.Contains("Strict-Transport-Security"));
        Assert.AreEqual("nosniff", tls.Headers.GetValues("X-Content-Type-Options").Single());

        using var prontidao = await cliente.GetAsync("http://localhost/health/ready");
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, prontidao.StatusCode);
    }

    [TestMethod]
    public async Task ApiRejeitaCorpoExcessivoAntesDeProcessarEntrada()
    {
        using var fabrica = CriarApi("Development");
        using var cliente = fabrica.CreateClient();
        using var conteudo = new StringContent(new string('x', 256 * 1024 + 1));
        using var resposta = await cliente.PostAsync("/api/development/rule-previews/eligibility", conteudo);

        Assert.AreEqual(HttpStatusCode.RequestEntityTooLarge, resposta.StatusCode);
        Assert.AreEqual("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
    }

    private static async Task<HttpResponseMessage> AcessarLoginAsync(HttpClient cliente, string ip)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, "/acesso/entrar");
        requisicao.Headers.Add("X-Forwarded-For", ip);
        requisicao.Headers.Add("X-Forwarded-Proto", "https");
        return await cliente.SendAsync(requisicao);
    }

    private static WebApplicationFactory<Program> CriarApi(
        string ambiente,
        params (string Chave, string Valor)[] substituicoes)
    {
        var configuracoes = substituicoes.ToDictionary(item => item.Chave, item => (string?)item.Valor);
        configuracoes.TryAdd("ConnectionStrings:DefaultConnection", "");
        configuracoes.TryAdd("OperadoresIniciais:Habilitado", "false");
        return new WebApplicationFactory<Program>().WithWebHostBuilder(construtor =>
        {
            construtor.UseEnvironment(ambiente);
            construtor.ConfigureServices(servicos => servicos.AddSingleton<IStartupFilter, OrigemRequisicaoTeste>());
            construtor.ConfigureAppConfiguration((_, configuracao) =>
            {
                configuracao.AddInMemoryCollection(configuracoes);
            });
        });
    }

    private sealed class OrigemRequisicaoTeste(IConfiguration configuracao) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> configurar)
        {
            return aplicacao =>
            {
                aplicacao.Use(async (contexto, proximo) =>
                {
                    contexto.Connection.RemoteIpAddress = configuracao.GetValue("Testes:Loopback", true)
                        ? IPAddress.Loopback
                        : IPAddress.Parse("192.0.2.10");
                    await proximo(contexto);
                });
                configurar(aplicacao);
            };
        }
    }
}
