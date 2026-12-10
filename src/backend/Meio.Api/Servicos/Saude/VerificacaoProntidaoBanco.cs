using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Meio.Api.Servicos.Saude;

internal sealed class VerificacaoProntidaoBanco(IServiceScopeFactory fabricaEscopos, IConfiguration configuracao) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext contexto, CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(configuracao.GetConnectionString("DefaultConnection")))
        {
            return HealthCheckResult.Unhealthy("MySQL não configurado.");
        }

        await using var escopo = fabricaEscopos.CreateAsyncScope();
        var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
        if (!await banco.Database.CanConnectAsync(cancelamento))
        {
            return HealthCheckResult.Unhealthy("MySQL indisponível.");
        }

        var pendentes = await banco.Database.GetPendingMigrationsAsync(cancelamento);
        return pendentes.Any()
            ? HealthCheckResult.Unhealthy("Há migrações do banco não aplicadas.")
            : HealthCheckResult.Healthy();
    }
}
