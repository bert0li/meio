using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Meio.Api.Servicos.Fiscal;

internal sealed class ProcessadorNfseSimulada(
    IServiceScopeFactory escopos, ILogger<ProcessadorNfseSimulada> registro) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancelamento)
    {
        using var intervalo = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await intervalo.WaitForNextTickAsync(cancelamento))
        {
            await using var escopo = escopos.CreateAsyncScope();
            try
            {
                await escopo.ServiceProvider.GetRequiredService<ServicoNfseSimulada>().ProcessarAsync(cancelamento);
            }
            catch (Exception erro) when (erro is DbUpdateException or MySqlException or TimeoutException)
            {
                registro.LogWarning("Processamento de NFS-e simulada adiado. Tipo: {Tipo}", erro.GetType().Name);
            }
        }
    }
}
