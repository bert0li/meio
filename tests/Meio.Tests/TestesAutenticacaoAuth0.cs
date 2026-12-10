using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Testes;

[TestClass]
public sealed class TestesAutenticacaoAuth0
{
    [TestMethod]
    public async Task EntradaSaidaGlobalEReentradaUsamJwtESessoesPersistidas()
    {
        using var provedor = new ProvedorTeste();
        using var fabrica = CriarApi(provedor);
        using var celular = CriarNavegador(fabrica);
        using var notebook = CriarNavegador(fabrica);
        var sujeito = Guid.NewGuid().ToString("N");

        await EntrarAsync(celular, provedor, sujeito);
        var conta = await celular.GetFromJsonAsync<JsonElement>("/api/acesso/conta");
        var usuarioId = conta.GetProperty("id").GetGuid();
        using var antesDoAceite = await celular.GetAsync("/api/mei/empresas");
        Assert.AreEqual(HttpStatusCode.Forbidden, antesDoAceite.StatusCode);

        using var termos = await EscreverAsync(celular, "/api/acesso/termos",
            new Dictionary<string, string> { ["versao"] = "teste", ["aceitou"] = "sim" });
        Assert.AreEqual(HttpStatusCode.SeeOther, termos.StatusCode);
        await EntrarAsync(notebook, provedor, sujeito);

        using var antesDaSaida = await notebook.GetAsync("/api/mei/empresas");
        Assert.AreEqual(HttpStatusCode.OK, antesDaSaida.StatusCode);
        using var escritaSemProtecao = await celular.PostAsync("/api/acesso/sair", content: null);
        Assert.AreEqual(HttpStatusCode.BadRequest, escritaSemProtecao.StatusCode);

        using var saida = await EscreverAsync(celular, "/api/acesso/sair");
        Assert.AreEqual(HttpStatusCode.SeeOther, saida.StatusCode);
        using var revogada = await notebook.GetAsync("/api/acesso/conta");
        Assert.AreEqual(HttpStatusCode.Unauthorized, revogada.StatusCode);

        await EntrarAsync(notebook, provedor, sujeito);
        var reentrada = await notebook.GetFromJsonAsync<JsonElement>("/api/acesso/conta");
        Assert.AreEqual(usuarioId, reentrada.GetProperty("id").GetGuid());

        await using var escopo = fabrica.Services.CreateAsyncScope();
        var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
        await banco.Set<SessaoAcesso>().Where(sessao => sessao.UsuarioId == usuarioId && sessao.RevogadaEm == null)
            .ExecuteUpdateAsync(colunas => colunas.SetProperty(sessao => sessao.TokenExpiraEm, DateTimeOffset.UtcNow));

        var requisicoes = await Task.WhenAll(
            notebook.GetAsync("/api/acesso/conta"),
            notebook.GetAsync("/api/acesso/conta"));
        foreach (var resposta in requisicoes)
        {
            using (resposta)
            {
                Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
            }
        }

        Assert.AreEqual(1, provedor.Renovacoes);

        await banco.Set<Usuario>().Where(usuario => usuario.Id == usuarioId)
            .ExecuteUpdateAsync(colunas => colunas.SetProperty(usuario => usuario.OperadorMei, true));
        using var comoOperador = await EscreverAsync(notebook, "/api/operacao/mei/empresas");
        Assert.AreEqual(HttpStatusCode.BadRequest, comoOperador.StatusCode);
        await banco.Set<Usuario>().Where(usuario => usuario.Id == usuarioId)
            .ExecuteUpdateAsync(colunas => colunas.SetProperty(usuario => usuario.OperadorMei, false));
        using var semPermissao = await EscreverAsync(notebook, "/api/operacao/mei/empresas");
        Assert.AreEqual(HttpStatusCode.Forbidden, semPermissao.StatusCode);

        var empresa = new Empresa
        {
            Id = Guid.NewGuid(),
            Cnpj = "00000000E08G12",
            RazaoSocial = "Empresa de teste de autorização",
            RegimeFiscal = RegimeFiscal.Mei,
            DataAbertura = new DateOnly(2026, 1, 1),
            CriadaEm = DateTimeOffset.UtcNow
        };
        banco.Add(empresa);
        banco.Add(new VinculoEmpresa
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = empresa.Id,
            VinculadoEm = DateTimeOffset.UtcNow
        });
        await banco.SaveChangesAsync();

        using var notas = await notebook.GetAsync($"/api/mei/empresas/{empresa.Id}/notas");
        Assert.AreEqual(HttpStatusCode.OK, notas.StatusCode);
        await banco.Set<VinculoEmpresa>().Where(vinculo => vinculo.EmpresaId == empresa.Id)
            .ExecuteUpdateAsync(colunas => colunas.SetProperty(vinculo => vinculo.RevogadoEm, DateTimeOffset.UtcNow));
        using var semVinculo = await notebook.GetAsync($"/api/mei/empresas/{empresa.Id}/notas");
        Assert.AreEqual(HttpStatusCode.NotFound, semVinculo.StatusCode);
        await banco.Set<Usuario>().Where(usuario => usuario.Id == usuarioId)
            .ExecuteUpdateAsync(colunas => colunas.SetProperty(usuario => usuario.DesativadoEm, DateTimeOffset.UtcNow));
        using var bloqueada = await notebook.GetAsync("/api/acesso/conta");
        Assert.AreEqual(HttpStatusCode.Unauthorized, bloqueada.StatusCode);
    }

    [TestMethod]
    [DataRow("audiencia")]
    [DataRow("emissor")]
    [DataRow("expiracao")]
    [DataRow("assinatura")]
    [DataRow("identidade")]
    public async Task JwtInvalidoNaoAutorizaUmaSessao(string falha)
    {
        using var provedor = new ProvedorTeste { FalhaDoToken = falha };
        using var fabrica = CriarApi(provedor);
        using var cliente = CriarNavegador(fabrica);
        await EntrarAsync(cliente, provedor, Guid.NewGuid().ToString("N"));
        using var resposta = await cliente.GetAsync("/api/acesso/conta");
        Assert.AreEqual(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    private static WebApplicationFactory<Program> CriarApi(ProvedorTeste provedor)
    {
        var conexao = Environment.GetEnvironmentVariable("MEIO_TESTE_AUTH0_MYSQL");
        if (string.IsNullOrWhiteSpace(conexao))
        {
            Assert.Inconclusive("Configure MEIO_TESTE_AUTH0_MYSQL para executar com um banco temporário migrado.");
        }

        return new WebApplicationFactory<Program>().WithWebHostBuilder(construtor =>
        {
            construtor.UseEnvironment("Development");
            construtor.ConfigureAppConfiguration((_, configuracao) => configuracao.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = conexao,
                    ["Auth0:Emissor"] = ProvedorTeste.Emissor,
                    ["Auth0:Audiencia"] = ProvedorTeste.Audiencia,
                    ["Auth0:ClienteId"] = ProvedorTeste.Cliente,
                    ["Auth0:SegredoCliente"] = "segredo-ficticio",
                    ["AllowedHosts"] = "localhost;meio.example.test",
                    ["Auth0:OrigemPublica"] = "https://meio.example.test",
                    ["Cadastro:VersaoTermos"] = "teste",
                    ["Cadastro:EnderecoTermos"] = "https://meio.example.test/termos"
                }));
            construtor.ConfigureServices(servicos =>
            {
                servicos.Configure<HttpClientFactoryOptions>("ClienteAuth0", opcoes =>
                {
                    opcoes.HttpMessageHandlerBuilderActions.Add(construcao => construcao.PrimaryHandler = provedor);
                });
                servicos.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme,
                    opcoes =>
                    {
                        opcoes.ConfigurationManager =
                            new Microsoft.IdentityModel.Protocols.StaticConfigurationManager<OpenIdConnectConfiguration>(
                                provedor.Configuracao);
                    });
                servicos.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme,
                    opcoes =>
                    {
                        opcoes.ConfigurationManager =
                            new Microsoft.IdentityModel.Protocols.StaticConfigurationManager<OpenIdConnectConfiguration>(
                                provedor.Configuracao);
                        opcoes.Backchannel = new HttpClient(provedor, disposeHandler: false);
                    });
            });
        });
    }

    private static HttpClient CriarNavegador(WebApplicationFactory<Program> fabrica)
    {
        return fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://meio.example.test"),
            AllowAutoRedirect = false
        });
    }

    private static async Task EntrarAsync(HttpClient cliente, ProvedorTeste provedor, string sujeito)
    {
        using var inicio = await cliente.GetAsync("/acesso/entrar");
        Assert.AreEqual(HttpStatusCode.Redirect, inicio.StatusCode);
        var consulta = QueryHelpers.ParseQuery(inicio.Headers.Location!.Query);
        Assert.AreEqual(ProvedorTeste.Audiencia, consulta["audience"].ToString());
        Assert.AreEqual("S256", consulta["code_challenge_method"].ToString());

        var codigo = Guid.NewGuid().ToString("N");
        provedor.RegistrarCodigo(codigo, consulta["nonce"].ToString(), sujeito);
        var retorno = QueryHelpers.AddQueryString("/signin-oidc", new Dictionary<string, string?>
        {
            ["code"] = codigo,
            ["state"] = consulta["state"].ToString()
        });
        using var resposta = await cliente.GetAsync(retorno);
        Assert.AreEqual("/acesso", resposta.Headers.Location?.OriginalString);
        StringAssert.Contains(string.Join(' ', resposta.Headers.GetValues("Set-Cookie")), "__Host-Meio.Sessao=");
    }

    private static async Task<HttpResponseMessage> EscreverAsync(
        HttpClient cliente, string rota, Dictionary<string, string>? formulario = null)
    {
        var protecao = await cliente.GetFromJsonAsync<JsonElement>("/api/acesso/csrf");
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, rota);
        requisicao.Headers.Add("X-CSRF-TOKEN", protecao.GetProperty("token").GetString());
        requisicao.Content = formulario is null ? null : new FormUrlEncodedContent(formulario);
        return await cliente.SendAsync(requisicao);
    }

    private sealed class ProvedorTeste : HttpMessageHandler
    {
        public const string Emissor = "https://auth0.example.test/";
        public const string Cliente = "cliente-meio";
        public const string Audiencia = "https://api.meio.example.test";
        private readonly RSA rsa = RSA.Create(2048);
        private readonly ConcurrentDictionary<string, (string Nonce, string Sujeito)> codigos = new();
        private string? ultimoSujeito;
        private int renovacoes;

        public ProvedorTeste()
        {
            Chave = new RsaSecurityKey(rsa) { KeyId = "chave-teste" };
            Configuracao = new OpenIdConnectConfiguration
            {
                Issuer = Emissor,
                AuthorizationEndpoint = Emissor + "authorize",
                TokenEndpoint = Emissor + "oauth/token",
                UserInfoEndpoint = Emissor + "userinfo"
            };
            Configuracao.SigningKeys.Add(Chave);
        }

        private RsaSecurityKey Chave
        {
            get;
        }

        public OpenIdConnectConfiguration Configuracao
        {
            get;
        }

        public string? FalhaDoToken
        {
            get;
            init;
        }

        public int Renovacoes => renovacoes;

        public void RegistrarCodigo(string codigo, string nonce, string sujeito)
        {
            codigos[codigo] = (nonce, sujeito);
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage requisicao, CancellationToken cancelamento)
        {
            if (requisicao.RequestUri?.AbsolutePath == "/oauth/token")
            {
                var formulario = await requisicao.Content!.ReadAsStringAsync(cancelamento);
                var args = QueryHelpers.ParseQuery(formulario);
                if (args["grant_type"] == "refresh_token")
                {
                    Interlocked.Increment(ref renovacoes);
                    await Task.Delay(100, cancelamento);
                    return Responder(new
                    {
                        access_token = Emitir(Audiencia, ultimoSujeito!, new Claim("azp", Cliente)),
                        refresh_token = "nova-renovacao-ficticia",
                        expires_in = 600
                    });
                }

                Assert.IsTrue(codigos.TryRemove(args["code"].ToString(), out var entrada));
                ultimoSujeito = entrada.Sujeito;
                return Responder(new
                {
                    access_token = FalhaDoToken == "identidade"
                        ? Emitir(Cliente, entrada.Sujeito, new Claim("nonce", entrada.Nonce))
                        : Emitir(Audiencia, entrada.Sujeito, new Claim("azp", Cliente), FalhaDoToken),
                    id_token = Emitir(Cliente, entrada.Sujeito, new Claim("nonce", entrada.Nonce)),
                    refresh_token = "renovacao-ficticia",
                    token_type = "Bearer",
                    expires_in = 600
                });
            }

            if (requisicao.RequestUri?.AbsolutePath == "/userinfo")
            {
                return Responder(new
                {
                    sub = ultimoSujeito,
                    email = $"{ultimoSujeito}@example.test",
                    email_verified = true,
                    name = "Conta de Teste"
                });
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private string Emitir(string audiencia, string sujeito, Claim extra, string? falha = null)
        {
            var agora = DateTime.UtcNow;
            if (falha == "expiracao")
            {
                agora = agora.AddHours(-1);
            }

            using var outraRsa = falha == "assinatura" ? RSA.Create(2048) : null;
            var chave = outraRsa is null ? Chave : new RsaSecurityKey(outraRsa) { KeyId = Chave.KeyId };
            var emissor = falha == "emissor" ? "https://outro-tenant.example.test/" : Emissor;
            audiencia = falha == "audiencia" ? "https://outra-api.example.test" : audiencia;
            var jwt = new JwtSecurityToken(emissor, audiencia,
                [
                    new Claim("sub", sujeito),
                    new Claim("iat", EpochTime.GetIntDate(agora).ToString(
                        System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64),
                    extra
                ], agora.AddSeconds(-5), agora.AddMinutes(10),
                new SigningCredentials(chave, SecurityAlgorithms.RsaSha256));
            return new JwtSecurityTokenHandler().WriteToken(jwt);
        }

        private static HttpResponseMessage Responder<T>(T dados)
        {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(dados) };
        }

        protected override void Dispose(bool dispondo)
        {
            if (dispondo)
            {
                rsa.Dispose();
            }

            base.Dispose(dispondo);
        }
    }
}
