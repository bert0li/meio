using Meio.Api.Configuracoes;
using Meio.Api.Documentacao;
using Meio.Api.Middleware;
using Meio.Api.Migracoes;
using Meio.Api.Rotas.Acesso;
using Meio.Api.Rotas.Ajuda;
using Meio.Api.Rotas.Mei;
using Meio.Api.Rotas.Simulacoes;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Acesso;
using Meio.Api.Servicos.Entrada;
using Meio.Api.Servicos.Fiscal;
using Meio.Application.InjecaoDeDependencia;
using Meio.Application.Interfaces;
using Meio.Application.Servicos.Mei;
using Meio.Infrastructure.InjecaoDeDependencia;
using Meio.Infrastructure.Integracoes.Das;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

if (args is [MigracaoPublicacao.Conferir or MigracaoPublicacao.Aplicar])
{
    Environment.ExitCode = await MigracaoPublicacao.ExecutarAsync(args[0] == MigracaoPublicacao.Aplicar);
    return;
}

if (args is [HomologacaoNfse.Comando, .. var argumentosHomologacao])
{
    var configuracao = WebApplication.CreateBuilder([]).Configuration;
    Environment.ExitCode = await HomologacaoNfse.ExecutarAsync(configuracao, argumentosHomologacao);
    return;
}

if (args is [ProvaDasTrial.Comando, .. var argumentosDasTrial])
{
    Environment.ExitCode = await ProvaDasTrial.ExecutarAsync(argumentosDasTrial);
    return;
}

var construtor = WebApplication.CreateBuilder(args);

construtor.WebHost.UseStaticWebAssets();
if (construtor.Environment.IsDevelopment()
    && string.IsNullOrWhiteSpace(construtor.Configuration["Documentos:DiretorioPrivado"]))
{
    // Em desenvolvimento, recibos e anexos da aprovação ficam numa pasta ignorada pelo Git.
    construtor.Configuration["Documentos:DiretorioPrivado"] =
        Path.Combine(construtor.Environment.ContentRootPath, ".documentos-dev");
}
construtor.ConfigurarApi();
construtor.Services.AddSingleton(TimeProvider.System);
construtor.Services.AddScoped<ConsultasPainelMei>();
construtor.Services.AddScoped<ConsultasIndicadoresPainelMei>();
construtor.Services.AddScoped<ServicoChamadosMei>();
construtor.Services.AddScoped<ServicoAvisosMei>();
construtor.Services.AddSingleton<ArmazenamentoDocumentosMei>();
construtor.Services.AddScoped<ServicoProcuracoesMei>();
construtor.Services.AddScoped<ServicoReceitasMei>();
construtor.Services.AddScoped<ServicoDeclaracaoAnualMei>();
construtor.Services.AddScoped<RotinaAvisosMei>();
if (AutenticacaoMeio.EstaHabilitada(construtor.Configuration, construtor.Environment))
{
    construtor.Services.AddHostedService<ProcessadorAvisosMei>();
}
construtor.Services.AdicionarAplicacao();
construtor.Services.AdicionarInfraestrutura(FabricaContextoMigracoes.NomeAssemblyMigracoes);

var nfseSimulada = RotasNfseSimulada.Habilitada(construtor.Environment, construtor.Configuration)
    && AutenticacaoMeio.EstaHabilitada(construtor.Configuration, construtor.Environment);
if (nfseSimulada)
{
    construtor.Services.AddSingleton<EmissorNfseSimulado>();
    construtor.Services.AddScoped<ServicoNfseSimulada>();
    construtor.Services.AddHostedService<ProcessadorNfseSimulada>();
}

var dasSimulado = RotasDasSimulado.Habilitada(construtor.Environment, construtor.Configuration)
    && AutenticacaoMeio.EstaHabilitada(construtor.Configuration, construtor.Environment);
if (dasSimulado)
{
    construtor.Services.AddSingleton<IConsultaPagtowebSimulada, ConsultaPagtowebSimulada>();
    construtor.Services.AddScoped<ServicoDasSimulado>();
    construtor.Services.AddHostedService<ProcessadorDasSimulado>();
}

if (RotasDasTrial.Habilitada(construtor.Environment, construtor.Configuration))
{
    construtor.Services.AddHttpClient<ClienteDasTrial>(cliente =>
    {
        cliente.Timeout = TimeSpan.FromSeconds(20);
        cliente.MaxResponseContentBufferSize = 8 * 1024 * 1024;
    }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false
    });
}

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
aplicacao.UseStaticFiles();
aplicacao.UseRouting();
aplicacao.UseWhen(contexto => contexto.Request.Path.StartsWithSegments("/api"),
    ramo => ramo.UseCors(ProtecaoApi.PoliticaCors));
aplicacao.UseRateLimiter();
aplicacao.MapearAjudaPublica();

if (AutenticacaoMeio.EstaHabilitada(aplicacao.Configuration, aplicacao.Environment))
{
    aplicacao.UseAuthentication();
    aplicacao.UseAuthorization();
    aplicacao.MapearAcesso();
    aplicacao.MapearIdentidade();
    aplicacao.MapearAjuda();
    aplicacao.MapearMei();
    aplicacao.MapearEntradaMei();
    aplicacao.MapearPainelMei();
    if (nfseSimulada)
    {
        aplicacao.MapearNfseSimulada();
    }

    if (RotasDasTrial.Habilitada(aplicacao.Environment, aplicacao.Configuration))
    {
        aplicacao.MapearDasTrial();
    }

    if (dasSimulado)
    {
        aplicacao.MapearDasSimulado();
    }
}
else
{
    var esquemas = aplicacao.Services.GetRequiredService<IAuthenticationSchemeProvider>();
    esquemas.RemoveScheme(JwtBearerDefaults.AuthenticationScheme);
    if (aplicacao.Environment.IsDevelopment())
    {
        aplicacao.Logger.LogInformation("Rotas autenticadas indisponíveis neste ambiente. Configure o MySQL.");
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

aplicacao.MapRazorPages().AllowAnonymous().ExcludeFromDescription();

await MigracaoLocal.AplicarSeHabilitadaAsync(aplicacao);
await InicializacaoOperadores.ExecutarAsync(aplicacao);
aplicacao.Run();

/// <summary>Ponto de entrada da API do Meio e dos testes de integração HTTP.</summary>
public partial class Program
{
}
