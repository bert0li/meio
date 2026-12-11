using Meio.Api.Rotas.Mei;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Entrada;
using Meio.Application.Servicos.Mei;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Meio.Api.Servicos.Fiscal;

internal sealed class ProcessadorDasSimulado(
    IServiceScopeFactory escopos,
    IHostEnvironment ambiente,
    IConfiguration configuracao,
    ILogger<ProcessadorDasSimulado> registro) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancelamento)
    {
        if (!RotasDasSimulado.Habilitada(ambiente, configuracao)
            || !AutenticacaoMeio.EstaHabilitada(configuracao, ambiente))
        {
            return;
        }

        using var intervalo = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            try
            {
                await ProcessarAsync(cancelamento);
            }
            catch (Exception erro) when (erro is DbUpdateException or MySqlException or TimeoutException)
            {
                registro.LogWarning("Geração mensal de DAS simulado adiada. Tipo: {Tipo}", erro.GetType().Name);
            }
        }
        while (await intervalo.WaitForNextTickAsync(cancelamento));
    }

    internal async Task ProcessarAsync(CancellationToken cancelamento)
    {
        await using var escopo = escopos.CreateAsyncScope();
        var servicos = escopo.ServiceProvider;
        var banco = servicos.GetRequiredService<ContextoBancoMeio>();
        var ativacao = servicos.GetRequiredService<ServicoAtivacaoMei>();
        var das = servicos.GetRequiredService<ServicoDasSimulado>();
        var mes = das.ObterCompetenciaAnterior();
        var fimCompetencia = mes.AddMonths(1);
        var eventos = banco.Set<EventoDasSimulado>();
        var empresas = await banco.Set<Empresa>()
            .Where(empresa => empresa.RegimeFiscal == RegimeFiscal.Mei && empresa.DataAbertura < fimCompetencia
                && !eventos.Any(evento => evento.EmpresaId == empresa.Id
                    && evento.MesReferencia == mes && evento.Tipo == TipoEventoDasSimulado.GuiaEmitida))
            .Select(empresa => empresa.Id)
            .ToListAsync(cancelamento);

        foreach (var empresaId in empresas)
        {
            if (await ativacao.AcessoAtivoAsync(empresaId, cancelamento))
            {
                await das.EmitirAutomaticamenteAsync(empresaId, mes, cancelamento);
            }
        }

        registro.LogDebug("Rotina mensal do DAS simulado executada para {Competencia}.", mes);
    }
}
