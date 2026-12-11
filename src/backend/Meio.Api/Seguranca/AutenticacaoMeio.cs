using System.Security.Claims;
using System.Threading.RateLimiting;
using Meio.Api.Configuracoes;
using Meio.Api.Servicos.Acesso;
using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Meio.Infrastructure.Modelos;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Meio.Api.Seguranca;

internal static class AutenticacaoMeio
{
    public const string PoliticaSessao = "sessao-meio";
    public const string PoliticaTitular = "titular-mei";
    public const string PoliticaOperacao = "operacao-mei";
    public const string PoliticaAdministracao = "administracao-operadores";
    private const string Administrador = "operador-administrador";
    private const string TermosVigentes = "termos-vigentes";
    private const string Operador = "operador-mei";

    public static bool EstaHabilitada(IConfiguration configuracao, IHostEnvironment ambiente)
    {
        return !string.IsNullOrWhiteSpace(configuracao.GetConnectionString("DefaultConnection"));
    }

    public static void ConfigurarAutenticacao(this WebApplicationBuilder construtor)
    {
        construtor.Services.AddSingleton(servicos =>
            servicos.GetRequiredService<IOptions<ConfiguracaoIdentidade>>().Value);
        construtor.Services.AddOptions<ConfiguracaoIdentidade>()
            .BindConfiguration("Identidade")
            .Validate<IConfiguration, IHostEnvironment>((opcoes, configuracao, ambiente) =>
                !EstaHabilitada(configuracao, ambiente) || opcoes.Valida(ambiente.IsDevelopment()),
                "Configure a origem HTTPS e a chave de assinatura JWT do Meio.")
            .Validate<IConfiguration, IHostEnvironment>((_, configuracao, ambiente) =>
                !EstaHabilitada(configuracao, ambiente)
                || ambiente.IsDevelopment() || configuracao["Cadastro:VersaoTermos"] is { Length: > 0 and <= 100 } versao
                    && !string.IsNullOrWhiteSpace(versao)
                    && Uri.TryCreate(configuracao["Cadastro:EnderecoTermos"], UriKind.Absolute, out var endereco)
                    && endereco.Scheme == Uri.UriSchemeHttps,
                "Configure a versão e o endereço HTTPS dos termos vigentes.")
            .ValidateOnStart();
        construtor.Services.AddOptions<ConfiguracaoCorreio>()
            .BindConfiguration("Correio")
            .Validate<IConfiguration, IHostEnvironment>((opcoes, configuracao, ambiente) =>
                !EstaHabilitada(configuracao, ambiente) || opcoes.Valida(ambiente.IsDevelopment()),
                "Confira Correio:Servidor, Correio:Porta, Correio:Remetente, as credenciais e o STARTTLS.")
            .ValidateOnStart();

        construtor.Services.AddIdentityCore<ContaIdentidade>(opcoes =>
        {
            opcoes.User.RequireUniqueEmail = true;
            opcoes.SignIn.RequireConfirmedEmail = true;
            opcoes.Password.RequiredLength = 12;
            opcoes.Lockout.MaxFailedAccessAttempts = 5;
            opcoes.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddSignInManager().AddEntityFrameworkStores<ContextoBancoMeio>().AddDefaultTokenProviders();

        construtor.Services.Configure<DataProtectionTokenProviderOptions>(opcoes =>
            opcoes.TokenLifespan = TimeSpan.FromHours(1));
        construtor.Services.AddScoped<ServicoContas>();
        construtor.Services.AddScoped<ServicoOperadores>();
        construtor.Services.AddScoped<ICorreioIdentidade, CorreioIdentidade>();
        construtor.Services.AddSingleton(_ => PartitionedRateLimiter.Create<Guid, Guid>(id =>
            RateLimitPartition.GetFixedWindowLimiter(id, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 1,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            })));
        construtor.Services.AddAntiforgery(opcoes =>
        {
            opcoes.Cookie.Name = "__Host-Meio.Csrf";
            opcoes.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            opcoes.Cookie.Path = "/";
        });
        construtor.Services.AddScoped<ServicoSessao>();
        construtor.Services.AddSingleton<EmissorMeio>();

        construtor.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        construtor.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<ConfiguracaoIdentidade, EmissorMeio>((opcoes, configuracao, emissor) =>
            {
                opcoes.IncludeErrorDetails = false;
                opcoes.MapInboundClaims = false;
                opcoes.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = configuracao.Emissor,
                    ValidAudience = configuracao.Audiencia,
                    IssuerSigningKey = emissor.Chave,
                    ValidateIssuerSigningKey = true,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidTypes = ["at+jwt"],
                    ClockSkew = TimeSpan.Zero
                };
                opcoes.Events = new JwtBearerEvents { OnTokenValidated = ValidarSessaoAsync };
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
        opcoes.AddPolicy(PoliticaTitular, politica => politica.RequireAuthenticatedUser()
            .RequireClaim(TermosVigentes, "sim").RequireClaim(Operador, "nao"));
        opcoes.AddPolicy(PoliticaOperacao, politica => politica.RequireAuthenticatedUser()
            .RequireClaim(TermosVigentes, "sim").RequireClaim(Operador, "sim"));
        opcoes.AddPolicy(PoliticaAdministracao, politica => politica.RequireAuthenticatedUser()
            .RequireClaim(TermosVigentes, "sim").RequireClaim(Operador, "sim").RequireClaim(Administrador, "sim"));
    }

    public static bool PodeAdministrar(ClaimsPrincipal usuario) => usuario.HasClaim(Administrador, "sim")
        && usuario.HasClaim(Operador, "sim") && usuario.HasClaim(TermosVigentes, "sim");

    public static bool TemTermosVigentes(ClaimsPrincipal usuario) => usuario.HasClaim(TermosVigentes, "sim");

    public static bool AceitouTermos(Usuario usuario, string? versao) =>
        usuario.VersaoTermos == versao && usuario.TermosAceitosEm.HasValue;

    private static async Task ValidarSessaoAsync(TokenValidatedContext contexto)
    {
        var http = contexto.HttpContext;
        var identidade = contexto.Principal!;
        if (!Guid.TryParse(identidade.FindFirstValue("sub"), out var usuarioId)
            || !Guid.TryParse(identidade.FindFirstValue("sid"), out var sessaoId))
        {
            contexto.Fail("Identidade ou sessão inválidas.");
            return;
        }

        var acesso = http.RequestServices.GetRequiredService<IRepositorioAcesso>();
        var cadastro = http.RequestServices.GetRequiredService<IRepositorioCadastro>();
        var servico = http.RequestServices.GetRequiredService<ServicoSessao>();
        var agora = http.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        var sessao = await acesso.BuscarSessaoAsync(sessaoId, http.RequestAborted);
        var usuario = sessao?.UsuarioId == usuarioId && servico.Ativa(sessao, agora)
            ? await cadastro.BuscarUsuarioAsync(usuarioId, http.RequestAborted)
            : null;

        if (usuario is not { EmailConfirmadoEm: not null })
        {
            contexto.Fail("Identidade ou sessão inválidas.");
            return;
        }

        var sessaoLocal = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString())],
            JwtBearerDefaults.AuthenticationScheme);
        sessaoLocal.AddClaim(new Claim(Operador, usuario.OperadorMei ? "sim" : "nao"));
        if (usuario is { OperadorMei: true, EhAdm: true })
        {
            sessaoLocal.AddClaim(new Claim(Administrador, "sim"));
        }

        var versao = http.RequestServices.GetRequiredService<IConfiguration>()["Cadastro:VersaoTermos"];
        if (AceitouTermos(usuario, versao))
        {
            sessaoLocal.AddClaim(new Claim(TermosVigentes, "sim"));
        }

        contexto.Principal = new ClaimsPrincipal(sessaoLocal);
        http.Items[typeof(Usuario)] = usuario;
        if (sessao!.UltimaAtividadeEm.AddMinutes(1) <= agora)
        {
            await acesso.AtualizarAtividadeAsync(sessao.Id, agora, http.RequestAborted);
        }
    }
}
