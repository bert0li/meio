using Meio.Api.Configuracoes;
using Meio.Api.Documentacao;
using Meio.Api.Middleware;
using Meio.Api.Migracoes;
using Meio.Api.Rotas.Acesso;
using Meio.Api.Rotas.Mei;
using Meio.Api.Rotas.Simulacoes;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Entrada;
using Meio.Application.InjecaoDeDependencia;
using Meio.Infrastructure.InjecaoDeDependencia;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

if (args is [MigracaoPublicacao.Conferir or MigracaoPublicacao.Aplicar])
{
    Environment.ExitCode = await MigracaoPublicacao.ExecutarAsync(args[0] == MigracaoPublicacao.Aplicar);
    return;
}

var construtor = WebApplication.CreateBuilder(args);

construtor.WebHost.UseStaticWebAssets();
construtor.ConfigurarApi();
construtor.Services.AddSingleton(TimeProvider.System);
construtor.Services.AddScoped<ConsultasPainelMei>();
construtor.Services.AddScoped<ServicoChamadosMei>();
construtor.Services.AdicionarAplicacao();
construtor.Services.AdicionarInfraestrutura(FabricaContextoMigracoes.NomeAssemblyMigracoes);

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

if (AutenticacaoMeio.EstaHabilitada(aplicacao.Configuration, aplicacao.Environment))
{
    aplicacao.UseAuthentication();
    aplicacao.UseAuthorization();
    aplicacao.MapearAcesso();
    aplicacao.MapearIdentidade();
    aplicacao.MapearMei();
    aplicacao.MapearEntradaMei();
    aplicacao.MapearPainelMei();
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
aplicacao.Run();

/// <summary>Ponto de entrada da API do Meio e dos testes de integração HTTP.</summary>
public partial class Program
{
}
