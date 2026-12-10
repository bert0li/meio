using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Meio.Infrastructure.Persistencia;

namespace Meio.Api;

internal sealed class VerificacaoProntidaoBanco(IServiceScopeFactory fabricaEscopos) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext contexto, CancellationToken cancelamento = default)
    {
        await using var escopo = fabricaEscopos.CreateAsyncScope();
        var banco = escopo.ServiceProvider.GetService<ContextoBancoMeio>();

        if (banco is null)
        {
            return HealthCheckResult.Unhealthy("MySQL não configurado.");
        }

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
