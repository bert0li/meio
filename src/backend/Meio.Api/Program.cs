using System.Security.Claims;
using Microsoft.AspNetCore.DataProtection;
using System.Threading.RateLimiting;
using Meio.Api.Mei;
using Meio.Api.Seguranca;
using Meio.Application.Mei;
using Meio.Application.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Persistencia.Repositorios;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using System.Diagnostics;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Meio.Api;
using Meio.Api.Rotas;
using Meio.Application.Regras;
using Meio.Domain.Regras;
using Meio.Infrastructure.Persistencia;

var construtor = WebApplication.CreateBuilder(args);

construtor.Services.AddProblemDetails(opcoes =>
{
    opcoes.CustomizeProblemDetails = contexto =>
    {
        contexto.ProblemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? contexto.HttpContext.TraceIdentifier;

        ContratoSimulacoes.PreservarNomesDosCamposNosErros(contexto);
    };
});
construtor.Services.AddValidation();
construtor.Services.AddOpenApi(opcoes =>
{
    opcoes.CreateSchemaReferenceId = ContratoSimulacoes.ObterNomeDoEsquema;
});
construtor.Services.Configure<RouteHandlerOptions>(opcoes => opcoes.ThrowOnBadRequest = false);
construtor.Services.ConfigureHttpJsonOptions(opcoes =>
{
    opcoes.SerializerOptions.RespectRequiredConstructorParameters = true;
    opcoes.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
});

construtor.Services.AddOptions<ConjuntoRegrasNegocio>()
    .BindConfiguration("RegrasDeNegocio")
    .Validate(regras => regras.EhValido(), "A revisão ou os parâmetros das regras de negócio são inválidos.")
    .ValidateOnStart();
construtor.Services.AddSingleton(servicos => servicos.GetRequiredService<IOptions<ConjuntoRegrasNegocio>>().Value);
construtor.Services.AddSingleton<RegrasFiscais>();
construtor.Services.AddSingleton<RegrasOperacionais>();
construtor.Services.AddSingleton<SimuladorRegrasFiscais>();
construtor.Services.AddSingleton<SimuladorRegrasOperacionais>();

var conexao = construtor.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(conexao))
{
    var protecao = construtor.Services.AddDataProtection().SetApplicationName("Meio.Api");
    var diretorioChaves = construtor.Configuration["Sessao:DiretorioChaves"];
    if (!string.IsNullOrWhiteSpace(diretorioChaves))
    {
        protecao.PersistKeysToFileSystem(new DirectoryInfo(diretorioChaves));
    }

    construtor.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme)
        .AddBearerToken(opcoes => opcoes.BearerTokenExpiration = TimeSpan.FromMinutes(30));
    var operadoresMei = construtor.Configuration.GetSection("Cadastro:OperadoresMei").Get<string[]>() ?? [];
    construtor.Services.AddAuthorization(opcoes =>
    {
        opcoes.AddPolicy("operacao-mei", politica =>
        {
            politica.RequireAuthenticatedUser();
            politica.RequireAssertion(contexto => operadoresMei.Contains(
                contexto.User.FindFirstValue(ClaimTypes.Email), StringComparer.OrdinalIgnoreCase));
        });
    });
    construtor.Services.AddRateLimiter(opcoes =>
    {
        opcoes.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        opcoes.AddPolicy("acesso", contexto =>
            RateLimitPartition.GetFixedWindowLimiter(
                contexto.Connection.RemoteIpAddress?.ToString() ?? "local",
                _ => new FixedWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(1),
                    PermitLimit = 10
                }));
    });
    construtor.Services.AddOptions<ConfiguracaoCadastro>().BindConfiguration("Cadastro");
    construtor.Services.AddAutoMapper(_ => { }, typeof(PerfilMapeamentoMei));
    construtor.Services.AddSingleton(TimeProvider.System);
    construtor.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
    construtor.Services.AddScoped<ServicoAcesso>();
    construtor.Services.AddScoped<ConfirmacaoEmail>();
    construtor.Services.AddScoped<IRepositorioCadastro, RepositorioCadastro>();
    construtor.Services.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();
    construtor.Services.AddScoped(typeof(IRepositorioDaEmpresa<>), typeof(RepositorioDaEmpresa<>));
    construtor.Services.AddScoped(typeof(ServicoConsultaMei<>));
    construtor.Services.AddScoped<ServicoCadastroMei>();
    construtor.Services.AddScoped<ServicoNotasMei>();
    construtor.Services.AddScoped<ServicoDasMei>();
    construtor.Services.AddScoped<ServicoConvitesMei>();
    construtor.Services.AddDbContext<ContextoBancoMeio>(opcoes =>
    {
        opcoes.UseMySQL(conexao);
    });
}

construtor.Services.AddHealthChecks()
    .AddCheck<VerificacaoProntidaoBanco>("mysql", tags: ["ready"], timeout: TimeSpan.FromSeconds(5));

var aplicacao = construtor.Build();

aplicacao.UseExceptionHandler();
aplicacao.UseStatusCodePages();

if (!string.IsNullOrWhiteSpace(conexao))
{
    aplicacao.UseAuthentication();
    aplicacao.UseAuthorization();
    aplicacao.UseRateLimiter();
    aplicacao.MapearAcesso();
    aplicacao.MapearMei();
}

aplicacao.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

aplicacao.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = verificacao => verificacao.Tags.Contains("ready")
});

if (aplicacao.Environment.IsDevelopment())
{
    aplicacao.MapOpenApi();
    aplicacao.MapearSimulacoesDeRegras();
}

aplicacao.Run();

/// <summary>Ponto de entrada da API do Meio e dos testes de integração HTTP.</summary>
public partial class Program
{
}
