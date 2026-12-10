using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net.Mail;
using System.Security.Claims;
using Meio.Application.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Persistencia.Repositorios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using MensagemJwt = Microsoft.AspNetCore.Authentication.JwtBearer.MessageReceivedContext;
using TokenJwtValidado = Microsoft.AspNetCore.Authentication.JwtBearer.TokenValidatedContext;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Meio.Api.Seguranca;

internal static class AutenticacaoMeio
{
    public const string CookieSessao = "__Host-Meio.Sessao";
    public const string PoliticaSessao = "sessao-meio";
    public const string PoliticaOperacao = "operacao-mei";
    public const string PoliticaSaida = "saida-meio";
    private const string EsquemaSaida = "sessao-local-de-saida";
    private const string EsquemaRetorno = "retorno-auth0";
    private const string TermosVigentes = "termos-vigentes";
    private const string Operador = "operador-mei";

    public static bool EstaHabilitada(IConfiguration configuracao, IHostEnvironment ambiente)
    {
        if (string.IsNullOrWhiteSpace(configuracao.GetConnectionString("DefaultConnection")))
        {
            return false;
        }

        if (!ambiente.IsDevelopment() || !configuracao.GetValue<bool>("Auth0:PermitirAusenciaEmDesenvolvimento"))
        {
            return true;
        }

        string[] chaves = ["Emissor", "Audiencia", "ClienteId", "SegredoCliente", "OrigemPublica"];
        return chaves.Any(chave => !string.IsNullOrWhiteSpace(configuracao[$"Auth0:{chave}"]));
    }

    public static void ConfigurarAutenticacao(this WebApplicationBuilder construtor)
    {
        construtor.Services.AddSingleton(servicos =>
            servicos.GetRequiredService<IOptions<ConfiguracaoAuth0>>().Value);
        construtor.Services.AddOptions<ConfiguracaoAuth0>()
            .BindConfiguration("Auth0")
            .Validate<IConfiguration, IHostEnvironment>((opcoes, configuracao, ambiente) =>
                !EstaHabilitada(configuracao, ambiente) || opcoes.Valida(),
                "Configure o emissor, a audiência e o cliente Auth0.")
            .Validate<IConfiguration, IHostEnvironment>((_, configuracao, ambiente) =>
                !EstaHabilitada(configuracao, ambiente)
                || configuracao["Cadastro:VersaoTermos"] is { Length: > 0 and <= 100 } versao
                    && !string.IsNullOrWhiteSpace(versao)
                    && Uri.TryCreate(configuracao["Cadastro:EnderecoTermos"], UriKind.Absolute, out var endereco)
                    && endereco.Scheme == Uri.UriSchemeHttps,
                "Configure a versão e o endereço HTTPS dos termos vigentes.")
            .ValidateOnStart();

        construtor.Services.AddAntiforgery(opcoes =>
        {
            opcoes.HeaderName = "X-CSRF-TOKEN";
            opcoes.Cookie.Name = "__Host-Meio.Csrf";
            opcoes.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            opcoes.Cookie.Path = "/";
        });
        construtor.Services.AddScoped<IRepositorioAcesso, RepositorioAcesso>();
        construtor.Services.AddScoped<ServicoSessao>();
        construtor.Services.AddHostedService<RevogacaoPendente>();
        construtor.Services.AddHttpClient<ClienteAuth0>((servicos, cliente) =>
        {
            cliente.BaseAddress = new Uri(servicos.GetRequiredService<ConfiguracaoAuth0>().Emissor);
            cliente.Timeout = TimeSpan.FromSeconds(5);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

        construtor.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer()
            .AddScheme<AuthenticationSchemeOptions, AutenticacaoSaida>(EsquemaSaida, _ => { })
            .AddCookie(EsquemaRetorno)
            .AddOpenIdConnect();

        construtor.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<ConfiguracaoAuth0>((opcoes, configuracao) =>
            {
                opcoes.Authority = configuracao.Emissor;
                opcoes.Audience = configuracao.Audiencia;
                opcoes.IncludeErrorDetails = false;
                opcoes.MapInboundClaims = false;
                opcoes.TokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
                opcoes.TokenValidationParameters.ValidIssuer = configuracao.Emissor;
                opcoes.TokenValidationParameters.ClockSkew = TimeSpan.FromSeconds(15);
                opcoes.Events = new JwtBearerEvents
                {
                    OnMessageReceived = PrepararTokenAsync,
                    OnTokenValidated = ValidarSessaoAsync
                };
            });

        construtor.Services.AddOptions<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme)
            .Configure<ConfiguracaoAuth0>((opcoes, configuracao) =>
            {
                opcoes.SignInScheme = EsquemaRetorno;
                opcoes.Authority = configuracao.Emissor;
                opcoes.ClientId = configuracao.ClienteId;
                opcoes.ClientSecret = configuracao.SegredoCliente;
                opcoes.ResponseType = OpenIdConnectResponseType.Code;
                opcoes.UsePkce = true;
                opcoes.SaveTokens = true;
                opcoes.MapInboundClaims = false;
                opcoes.BackchannelTimeout = TimeSpan.FromSeconds(10);
                opcoes.GetClaimsFromUserInfoEndpoint = true;
                opcoes.Scope.Add("email");
                opcoes.Scope.Add("offline_access");
                opcoes.ClaimActions.MapUniqueJsonKey("email_verified", "email_verified", ClaimValueTypes.Boolean);
                opcoes.Events = new OpenIdConnectEvents
                {
                    OnRedirectToIdentityProvider = contexto =>
                    {
                        contexto.ProtocolMessage.SetParameter("audience", configuracao.Audiencia);
                        contexto.ProtocolMessage.RedirectUri = configuracao.OrigemPublica + "/signin-oidc";
                        return Task.CompletedTask;
                    },
                    OnTicketReceived = ReceberIdentidadeAsync,
                    OnRemoteFailure = contexto =>
                    {
                        contexto.HandleResponse();
                        contexto.Response.Redirect("/acesso?falha=autenticacao");
                        return Task.CompletedTask;
                    }
                };
            });

        construtor.Services.AddAuthorization();
        construtor.Services.AddOptions<AuthorizationOptions>().Configure<IConfiguration, IHostEnvironment>(
            ConfigurarPoliticas);
    }

    private static void ConfigurarPoliticas(
        AuthorizationOptions opcoes, IConfiguration configuracao, IHostEnvironment ambiente)
    {
        if (!EstaHabilitada(configuracao, ambiente))
        {
            return;
        }

        opcoes.DefaultPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser()
            .RequireClaim(TermosVigentes, "sim").Build();
        opcoes.FallbackPolicy = opcoes.DefaultPolicy;
        opcoes.AddPolicy(PoliticaSessao, politica => politica.RequireAuthenticatedUser());
        opcoes.AddPolicy(PoliticaSaida, politica => politica.AddAuthenticationSchemes(EsquemaSaida)
            .RequireAuthenticatedUser());
        opcoes.AddPolicy(PoliticaOperacao, politica => politica.RequireAuthenticatedUser()
            .RequireClaim(TermosVigentes, "sim").RequireClaim(Operador, "sim"));
    }

    public static async Task ProtegerEscritasAsync(HttpContext contexto, RequestDelegate proximo)
    {
        if (contexto.User.Identity?.IsAuthenticated == true)
        {
            contexto.Response.Headers.CacheControl = "no-store";
        }

        var metodo = contexto.Request.Method;
        if (contexto.User.Identity?.IsAuthenticated == true
            && contexto.GetEndpoint()?.Metadata.GetMetadata<IAuthorizeData>() is not null
            && !HttpMethods.IsGet(metodo) && !HttpMethods.IsHead(metodo) && !HttpMethods.IsOptions(metodo))
        {
            try
            {
                var antifalsificacao = contexto.RequestServices.GetRequiredService<IAntiforgery>();
                await antifalsificacao.ValidateRequestAsync(contexto);
            }
            catch (AntiforgeryValidationException)
            {
                await Results.Problem("Proteção CSRF ausente ou inválida.", statusCode: 400).ExecuteAsync(contexto);
                return;
            }
        }

        await proximo(contexto);
    }

    private static async Task PrepararTokenAsync(MensagemJwt contexto)
    {
        var endpoint = contexto.HttpContext.GetEndpoint();
        var paginaAcesso = contexto.Request.Path.Equals("/acesso", StringComparison.OrdinalIgnoreCase)
            || contexto.Request.Path.Equals("/acesso/", StringComparison.OrdinalIgnoreCase);

        // A camada web só encaminha o token associado à sessão deste navegador.
        if (endpoint is null || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null && !paginaAcesso
            || contexto.Request.Path.Equals("/api/acesso/sair", StringComparison.OrdinalIgnoreCase)
            || contexto.Request.Headers.ContainsKey("Authorization")
            || !Guid.TryParseExact(contexto.Request.Cookies[CookieSessao], "N", out var id))
        {
            contexto.NoResult();
            return;
        }

        var servico = contexto.HttpContext.RequestServices.GetRequiredService<ServicoSessao>();
        var credencial = await servico.PrepararAsync(id, contexto.HttpContext.RequestAborted);
        if (credencial is null)
        {
            contexto.NoResult();
            return;
        }

        contexto.HttpContext.Items[typeof(SessaoAcesso)] = credencial.Value.Sessao;
        contexto.Token = credencial.Value.Token;
    }

    private static async Task ValidarSessaoAsync(TokenJwtValidado contexto)
    {
        var http = contexto.HttpContext;
        var identidade = contexto.Principal!;
        var configuracao = http.RequestServices.GetRequiredService<ConfiguracaoAuth0>();
        var cliente = identidade.FindFirstValue("azp") ?? identidade.FindFirstValue("client_id");
        if (cliente != configuracao.ClienteId || http.Items[typeof(SessaoAcesso)] is not SessaoAcesso sessao)
        {
            contexto.Fail("Cliente ou sessão inválidos.");
            return;
        }

        var acesso = http.RequestServices.GetRequiredService<IRepositorioAcesso>();
        var cadastro = http.RequestServices.GetRequiredService<IRepositorioCadastro>();
        var usuario = await cadastro.BuscarUsuarioAsync(sessao.UsuarioId, http.RequestAborted);
        if (usuario is null || usuario.EmissorIdentidade != contexto.SecurityToken.Issuer
            || usuario.SujeitoIdentidade != identidade.FindFirstValue("sub")
            || await acesso.BuscarSessaoAsync(sessao.Id, http.RequestAborted) is null)
        {
            contexto.Fail("Identidade ou sessão inválidas.");
            return;
        }

        var sessaoLocal = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString())],
            JwtBearerDefaults.AuthenticationScheme);
        if (usuario.OperadorMei)
        {
            sessaoLocal.AddClaim(new Claim(Operador, "sim"));
        }

        var versao = http.RequestServices.GetRequiredService<IConfiguration>()["Cadastro:VersaoTermos"];
        if (usuario.VersaoTermos == versao && usuario.TermosAceitosEm.HasValue)
        {
            sessaoLocal.AddClaim(new Claim(TermosVigentes, "sim"));
        }

        contexto.Principal = new ClaimsPrincipal(sessaoLocal);
        http.Items[typeof(Usuario)] = usuario;
        var agora = http.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        if (sessao.UltimaAtividadeEm.AddMinutes(1) <= agora)
        {
            await acesso.AtualizarAtividadeAsync(sessao.Id, agora, http.RequestAborted);
        }
    }

    private static async Task ReceberIdentidadeAsync(TicketReceivedContext contexto)
    {
        contexto.HandleResponse();
        var http = contexto.HttpContext;
        var identidade = contexto.Principal!;
        var configuracao = http.RequestServices.GetRequiredService<ConfiguracaoAuth0>();
        var sujeito = identidade.FindFirstValue("sub");
        var email = identidade.FindFirstValue("email")?.Trim().ToLowerInvariant();
        if (sujeito is not { Length: > 0 and <= 255 }
            || email is not { Length: > 0 and <= 254 }
            || !MailAddress.TryCreate(email, out var endereco) || endereco.Address != email
            || !bool.TryParse(identidade.FindFirstValue("email_verified"), out var verificado) || !verificado)
        {
            http.Response.Redirect("/acesso?falha=identidade");
            return;
        }

        var nome = identidade.FindFirstValue("name")?.Trim();
        nome = string.IsNullOrWhiteSpace(nome) ? email.Split('@')[0] : nome;
        var servico = http.RequestServices.GetRequiredService<ServicoSessao>();
        var id = await servico.AbrirAsync(
            new IdentidadeExterna(configuracao.Emissor, sujeito, nome[..Math.Min(nome.Length, 150)], email),
            contexto.Properties!, http.RequestAborted);
        if (id is null)
        {
            http.Response.Redirect("/acesso?falha=sessao");
            return;
        }

        http.Response.Cookies.Append(CookieSessao, id.Value.ToString("N"), OpcoesCookie());
        http.Response.Redirect("/acesso");
    }

    public static CookieOptions OpcoesCookie()
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        };
    }

    public static AuthenticationProperties IniciarFluxo(TimeProvider relogio)
    {
        return new AuthenticationProperties(new Dictionary<string, string?>
        {
            ["inicio_fluxo"] = relogio.GetUtcNow().ToString("o", CultureInfo.InvariantCulture)
        })
        {
            RedirectUri = "/acesso"
        };
    }
}
