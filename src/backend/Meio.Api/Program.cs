using Meio.Api.Documentacao;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Meio.Api.Migracoes;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.DataProtection;
using Meio.Api.Mei;
using Meio.Api.Seguranca;
using Meio.Application.Mei;
using Meio.Application.Persistencia;
using Meio.Infrastructure.Persistencia.Repositorios;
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

if (args is [MigracaoPublicacao.Conferir or MigracaoPublicacao.Aplicar])
{
    Environment.ExitCode = await MigracaoPublicacao.ExecutarAsync(args[0] == MigracaoPublicacao.Aplicar);
    return;
}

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
    opcoes.AddDocumentTransformer((documento, _, _) =>
    {
        documento.Info.Title = "API do Meio";
        documento.Info.Description = "Documentação local dos serviços MEI. Para rotas protegidas, entre no Meio "
            + "no mesmo navegador. A interface envia a proteção CSRF nas operações de escrita.";
        documento.Servers = [new OpenApiServer { Url = "/" }];
        return Task.CompletedTask;
    });
    opcoes.AddOperationTransformer((operacao, contexto, _) =>
    {
        var metadados = contexto.Description.ActionDescriptor.EndpointMetadata;
        if (!metadados.OfType<IAllowAnonymous>().Any() && metadados.OfType<IAuthorizeData>().Any())
        {
            const string instrucao = "Entre no Meio pelo mesmo navegador para usar a sessão desta operação.";
            operacao.Description = string.IsNullOrWhiteSpace(operacao.Description)
                ? instrucao
                : operacao.Description + "\n\n" + instrucao;
            operacao.Responses ??= new OpenApiResponses();
            operacao.Responses.TryAdd("401", new OpenApiResponse { Description = "Sessão ausente ou inválida." });
            operacao.Responses.TryAdd("403", new OpenApiResponse { Description = "Acesso não autorizado." });
        }

        return Task.CompletedTask;
    });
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

var protecao = construtor.Services.AddDataProtection().SetApplicationName("Meio.Api");
var diretorioChaves = construtor.Configuration["Sessao:DiretorioChaves"];
if (!string.IsNullOrWhiteSpace(diretorioChaves))
{
    protecao.PersistKeysToFileSystem(new DirectoryInfo(diretorioChaves));
}

construtor.ConfigurarAutenticacao();
construtor.ConfigurarProtecaoApi();
construtor.Services.AddAutoMapper(_ => { }, typeof(PerfilMapeamentoMei));
construtor.Services.AddSingleton(TimeProvider.System);
construtor.Services.AddScoped<IRepositorioCadastro, RepositorioCadastro>();
construtor.Services.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();
construtor.Services.AddScoped(typeof(IRepositorioDaEmpresa<>), typeof(RepositorioDaEmpresa<>));
construtor.Services.AddScoped(typeof(ServicoConsultaMei<>));
construtor.Services.AddScoped<ServicoCadastroMei>();
construtor.Services.AddScoped<ServicoNotasMei>();
construtor.Services.AddScoped<ServicoDasMei>();
construtor.Services.AddScoped<ServicoConvitesMei>();
construtor.Services.AddDbContext<ContextoBancoMeio>((servicos, opcoes) =>
{
    var configuracao = servicos.GetRequiredService<IConfiguration>();
    opcoes.UseMySQL(configuracao.GetConnectionString("DefaultConnection")!);
});

construtor.Services.AddHealthChecks()
    .AddCheck<VerificacaoProntidaoBanco>("mysql", tags: ["ready"], timeout: TimeSpan.FromSeconds(5));

if (construtor.Configuration.GetValue<bool>("FORWARDEDHEADERS_ENABLED"))
{
    throw new InvalidOperationException("Use Auth0:ProxyConfiavel para indicar o proxy reverso explicitamente.");
}

construtor.Services.AddOptions<ForwardedHeadersOptions>().Configure<IConfiguration>((opcoes, configuracao) =>
{
    var proxyConfiavel = configuracao["Auth0:ProxyConfiavel"];
    if (string.IsNullOrWhiteSpace(proxyConfiavel))
    {
        return;
    }

    if (!IPAddress.TryParse(proxyConfiavel, out var enderecoProxy))
    {
        throw new InvalidOperationException("Auth0:ProxyConfiavel deve conter o IP do proxy reverso.");
    }

    opcoes.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    opcoes.ForwardLimit = 1;
    opcoes.RequireHeaderSymmetry = true;
    opcoes.KnownIPNetworks.Clear();
    opcoes.KnownProxies.Clear();
    opcoes.KnownProxies.Add(enderecoProxy);
});

var aplicacao = construtor.Build();
aplicacao.UseForwardedHeaders();

aplicacao.UseExceptionHandler();
aplicacao.UseStatusCodePages();
aplicacao.Use(SwaggerMeio.ProtegerAsync);
if (aplicacao.Environment.IsProduction())
{
    aplicacao.UseHsts();
}

aplicacao.Use(ProtecaoApi.AplicarAsync);
aplicacao.UseRouting();
aplicacao.UseWhen(contexto => contexto.Request.Path.StartsWithSegments("/api"),
    ramo => ramo.UseCors(ProtecaoApi.PoliticaCors));
aplicacao.UseRateLimiter();

if (AutenticacaoMeio.EstaHabilitada(aplicacao.Configuration, aplicacao.Environment))
{
    aplicacao.UseAuthentication();
    aplicacao.UseAuthorization();
    aplicacao.Use(AutenticacaoMeio.ProtegerEscritasAsync);
    aplicacao.MapearAcesso();
    aplicacao.MapearMei();
}
else
{
    var esquemas = aplicacao.Services.GetRequiredService<IAuthenticationSchemeProvider>();
    esquemas.RemoveScheme(OpenIdConnectDefaults.AuthenticationScheme);
    esquemas.RemoveScheme(JwtBearerDefaults.AuthenticationScheme);
    if (aplicacao.Environment.IsDevelopment())
    {
        aplicacao.Logger.LogInformation("Rotas autenticadas indisponíveis neste ambiente. Configure MySQL e Auth0.");
    }
}

aplicacao.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
}).AllowAnonymous();

aplicacao.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = verificacao => verificacao.Tags.Contains("ready")
}).AllowAnonymous();

if (aplicacao.Environment.IsDevelopment())
{
    aplicacao.MapearSwagger(AutenticacaoMeio.EstaHabilitada(aplicacao.Configuration, aplicacao.Environment));
    aplicacao.MapOpenApi().AllowAnonymous();
    aplicacao.MapearSimulacoesDeRegras();
}

await MigracaoLocal.AplicarSeHabilitadaAsync(aplicacao);
aplicacao.Run();

/// <summary>Ponto de entrada da API do Meio e dos testes de integração HTTP.</summary>
public partial class Program
{
}
