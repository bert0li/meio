using Meio.Application.Persistencia;

namespace Meio.Api.Seguranca;

internal sealed class RevogacaoPendente(
    IServiceScopeFactory escopos,
    IConfiguration configuracaoAplicacao,
    IHostEnvironment ambiente,
    ConfiguracaoAuth0 configuracao,
    TimeProvider relogio,
    ILogger<RevogacaoPendente> registros) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancelamento)
    {
        if (!AutenticacaoMeio.EstaHabilitada(configuracaoAplicacao, ambiente))
        {
            return;
        }

        using var intervalo = new PeriodicTimer(TimeSpan.FromMinutes(1), relogio);
        while (await intervalo.WaitForNextTickAsync(cancelamento))
        {
            try
            {
                await using var escopo = escopos.CreateAsyncScope();
                var acesso = escopo.ServiceProvider.GetRequiredService<IRepositorioAcesso>();
                var sessao = escopo.ServiceProvider.GetRequiredService<ServicoSessao>();
                var agora = relogio.GetUtcNow();
                var pendentes = await acesso.BuscarCredenciaisRevogadasAsync(
                    agora, agora.AddMinutes(-configuracao.MinutosInatividade), cancelamento);
                foreach (var registro in pendentes)
                {
                    await sessao.RevogarCredencialAsync(registro, cancelamento);
                }
            }
            catch (Exception) when (!cancelamento.IsCancellationRequested)
            {
                registros.LogWarning("A limpeza das credenciais de sessão será tentada no próximo ciclo.");
            }
        }
    }
}
