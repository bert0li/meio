using Meio.Application.Dtos.Mei;
using Meio.Application.Servicos.Mei;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Entrada;

/// <summary>Calcula os indicadores dos painéis do titular e da operação.</summary>
internal sealed class ConsultasIndicadoresPainelMei(
    ContextoBancoMeio banco,
    RegrasFiscais fiscais,
    RegrasOperacionais operacionais,
    ServicoDasMei das,
    TimeProvider relogio)
{
    private const int MaioresTomadores = 3;
    private const int MesesDestaqueDeclaracao = 5;

    public DateOnly Hoje => DateOnly.FromDateTime(relogio.GetUtcNow().ToOffset(TimeSpan.FromHours(-3)).DateTime);

    public async Task<FaturamentoAno> FaturamentoAsync(Empresa empresa, int ano, CancellationToken cancelamento)
    {
        var lancamentos = await LancamentosDoAnoAsync(empresa.Id, ano, cancelamento);
        var registrado = lancamentos.Sum(item => item.Valor);
        var periodosInformados = lancamentos.Where(item => item.Origem == OrigemReceita.FaturamentoAnterior)
            .Select(item => new PeriodoInformado(item.InicioPeriodo, item.FimPeriodo));
        var inicioAcompanhamento = DateOnly.FromDateTime(empresa.CriadaEm.ToOffset(TimeSpan.FromHours(-3)).DateTime);
        var cobertura = RegrasFiscais.AvaliarCobertura(ano, empresa.DataAbertura, inicioAcompanhamento,
            periodosInformados);
        var avaliacao = fiscais.AvaliarFaturamento(ano, empresa.DataAbertura, 0, registrado, cobertura);
        var projecao = fiscais.ProjetarFaturamento(ano, empresa.DataAbertura, Hoje, registrado);
        return new(avaliacao, projecao);
    }

    public async Task<FaturamentoMensalDto> FaturamentoMensalAsync(Empresa empresa, int ano,
        CancellationToken cancelamento)
    {
        var lancamentos = await LancamentosDoAnoAsync(empresa.Id, ano, cancelamento);
        var doMes = lancamentos.Where(item => item.InicioPeriodo.Month == item.FimPeriodo.Month).ToList();
        var meses = Enumerable.Range(1, 12).Select(mes => new FaturamentoMesDto(mes,
                doMes.Where(item => item.InicioPeriodo.Month == mes && item.Origem == OrigemReceita.NotaFiscal)
                    .Sum(item => item.Valor),
                doMes.Where(item => item.InicioPeriodo.Month == mes && item.Origem != OrigemReceita.NotaFiscal)
                    .Sum(item => item.Valor)))
            .ToList();
        var semMes = lancamentos.Except(doMes).Sum(item => item.Valor);
        var limite = fiscais.AvaliarFaturamento(ano, empresa.DataAbertura, 0, 0, false).Limite;
        return new(ano, limite, meses, semMes);
    }

    public async Task<IndicadoresTitularDto> TitularAsync(Empresa empresa, CancellationToken cancelamento)
    {
        var hoje = Hoje;
        var procuracoes = await banco.Set<AutorizacaoFiscal>().AsNoTracking()
            .Where(item => item.EmpresaId == empresa.Id && item.RevogadaEm == null
                && (item.ValidaAte == null || item.ValidaAte >= hoje))
            .Select(item => item.Finalidade).ToListAsync(cancelamento);
        var notasDoAno = await NotasDoAnoAsync(empresa.Id, hoje.Year, cancelamento);

        return new(
            await DasDoMesAsync(empresa.Id, hoje,
                procuracoes.Contains(FinalidadeAutorizacaoFiscal.ConsultaPagamentoDas), cancelamento),
            await DeclaracaoAsync(empresa, hoje, cancelamento),
            await NotasAsync(empresa.Id, hoje, notasDoAno, cancelamento),
            await ProximaNotaAsync(empresa.Id, hoje,
                procuracoes.Contains(FinalidadeAutorizacaoFiscal.EmissaoNotaFiscal), cancelamento),
            ConcentracaoPorTomador(notasDoAno),
            await ContaAsync(empresa.Id, hoje, cancelamento));
    }

    public async Task<IndicadoresOperacaoDto> OperacaoAsync(ConsultasPainelMei consultas,
        CancellationToken cancelamento)
    {
        var hoje = Hoje;
        var solicitacoes = banco.Set<SolicitacaoEmpresaMei>().AsNoTracking();
        var maisAntiga = await solicitacoes.Where(item => item.Situacao == SituacaoSolicitacaoEmpresa.EmAnalise)
            .OrderBy(item => item.AtualizadaEm).Select(item => (DateTimeOffset?)item.AtualizadaEm)
            .FirstOrDefaultAsync(cancelamento);
        var guiasVencidas = await consultas.DasAtrasado().ToListAsync(cancelamento);
        var rejeitadas = banco.Set<PedidoNotaFiscal>().AsNoTracking()
            .Where(item => item.Situacao == SituacaoPedidoNotaFiscal.Rejeitado);
        var chamados = banco.Set<Chamado>().AsNoTracking();

        return new(
            await banco.Set<Empresa>().CountAsync(item => item.RegimeFiscal == RegimeFiscal.Mei, cancelamento),
            await solicitacoes.CountAsync(item => item.Situacao == SituacaoSolicitacaoEmpresa.EmAnalise, cancelamento),
            await solicitacoes.CountAsync(item => item.Situacao == SituacaoSolicitacaoEmpresa.AjusteSolicitado,
                cancelamento),
            maisAntiga is { } data ? Math.Max(0, hoje.DayNumber - DataBrasilia(data).DayNumber) : null,
            guiasVencidas.Select(item => item.Cnpj).Distinct().Count(),
            guiasVencidas.Count,
            await rejeitadas.Select(item => item.EmpresaId).Distinct().CountAsync(cancelamento),
            await rejeitadas.CountAsync(cancelamento),
            await chamados.CountAsync(item => item.Situacao == SituacaoChamado.Aberto
                || item.Situacao == SituacaoChamado.EmAtendimento, cancelamento),
            await chamados.CountAsync(item => item.Situacao == SituacaoChamado.AguardandoCliente, cancelamento),
            await banco.Set<Encaminhamento>().CountAsync(item => item.AutorizadoPeloClienteEm != null, cancelamento));
    }

    private Task<List<LancamentoReceita>> LancamentosDoAnoAsync(Guid empresaId, int ano,
        CancellationToken cancelamento)
    {
        var inicio = new DateOnly(ano, 1, 1);
        var fim = new DateOnly(ano, 12, 31);
        return banco.Set<LancamentoReceita>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId && item.InicioPeriodo >= inicio && item.FimPeriodo <= fim)
            .ToListAsync(cancelamento);
    }

    private Task<List<PedidoNotaFiscal>> NotasDoAnoAsync(Guid empresaId, int ano, CancellationToken cancelamento)
    {
        var inicio = new DateOnly(ano, 1, 1);
        var fim = new DateOnly(ano, 12, 31);
        return banco.Set<PedidoNotaFiscal>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId && item.Situacao == SituacaoPedidoNotaFiscal.Autorizado
                && item.DataPrestacao >= inicio && item.DataPrestacao <= fim)
            .ToListAsync(cancelamento);
    }

    private async Task<DasMesPainelDto> DasDoMesAsync(Guid empresaId, DateOnly hoje, bool procuracaoValida,
        CancellationToken cancelamento)
    {
        var competencia = new DateOnly(hoje.Year, hoje.Month, 1).AddMonths(-1);
        var resumo = await das.ConsultarAsync(empresaId, competencia, cancelamento);
        var avaliacao = resumo?.Avaliacao ?? fiscais.AvaliarDas(competencia, hoje, null, null);
        return new(competencia, resumo?.Guia?.Valor, avaliacao.VencimentoOficial ?? avaliacao.VencimentoNominal,
            avaliacao.Situacao, procuracaoValida);
    }

    private async Task<DeclaracaoPainelDto?> DeclaracaoAsync(Empresa empresa, DateOnly hoje,
        CancellationToken cancelamento)
    {
        var anoReferencia = hoje.Year - 1;
        if (empresa.DataAbertura.Year > anoReferencia)
        {
            return null;
        }

        var empresaId = empresa.Id;
        var prazo = fiscais.ObterVencimentoOrdinarioDeclaracao(anoReferencia);
        var declaracao = await banco.Set<DeclaracaoAnual>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId && item.AnoReferencia == anoReferencia)
            .OrderByDescending(item => item.TransmitidaEm).FirstOrDefaultAsync(cancelamento);
        var registrado = (await LancamentosDoAnoAsync(empresaId, anoReferencia, cancelamento)).Sum(item => item.Valor);
        var transmitida = declaracao?.TransmitidaEm is not null;
        return new(anoReferencia, prazo, prazo.DayNumber - hoje.DayNumber, transmitida,
            declaracao?.FaturamentoDeclarado, registrado,
            !transmitida && hoje.Month <= MesesDestaqueDeclaracao && hoje <= prazo);
    }

    private async Task<NotasIndicadoresDto> NotasAsync(Guid empresaId, DateOnly hoje,
        IReadOnlyList<PedidoNotaFiscal> notasDoAno, CancellationToken cancelamento)
    {
        var doMes = notasDoAno.Where(item => item.DataPrestacao.Month == hoje.Month).ToList();
        var pedidos = banco.Set<PedidoNotaFiscal>().AsNoTracking().Where(item => item.EmpresaId == empresaId);
        return new(doMes.Count, doMes.Sum(item => item.Valor), notasDoAno.Count, notasDoAno.Sum(item => item.Valor),
            await pedidos.CountAsync(item => item.Situacao == SituacaoPedidoNotaFiscal.Rejeitado, cancelamento),
            await pedidos.CountAsync(item => item.Situacao == SituacaoPedidoNotaFiscal.AguardandoAutorizacao
                || item.Situacao == SituacaoPedidoNotaFiscal.RevisarPrestacao
                || item.Situacao == SituacaoPedidoNotaFiscal.ResultadoIncerto, cancelamento));
    }

    private async Task<ProximaNotaDto?> ProximaNotaAsync(Guid empresaId, DateOnly hoje, bool procuracaoValida,
        CancellationToken cancelamento)
    {
        var agendamentos = await (from agenda in banco.Set<AgendamentoNotaFiscal>().AsNoTracking()
                                  join tomador in banco.Set<Tomador>() on new
                                  {
                                      agenda.EmpresaId,
                                      Id = agenda.TomadorId
                                  } equals new
                                  {
                                      tomador.EmpresaId,
                                      tomador.Id
                                  }
                                  where agenda.EmpresaId == empresaId
                                  select new
                                  {
                                      Agenda = agenda,
                                      Tomador = tomador.Nome
                                  }).ToListAsync(cancelamento);
        return agendamentos.Select(item =>
            {
                var data = ProximaData(item.Agenda.DiaDoMes, hoje);
                var avaliacao = operacionais.AvaliarAgendamentoNota(new(data.Year, data.Month, 1),
                    item.Agenda.DiaDoMes, hoje, data, item.Agenda.PausadoEm is not null, procuracaoValida, true);
                return new ProximaNotaDto(data, item.Tomador, item.Agenda.Valor, avaliacao.Situacao,
                    item.Agenda.ReautorizacaoPendente);
            })
            .OrderBy(item => item.Situacao == SituacaoAgendamentoNota.Pausado).ThenBy(item => item.Data)
            .FirstOrDefault();
    }

    private static DateOnly ProximaData(int? diaDoMes, DateOnly hoje)
    {
        var mes = new DateOnly(hoje.Year, hoje.Month, 1);
        var data = DiaNoMes(mes, diaDoMes);
        return data >= hoje ? data : DiaNoMes(mes.AddMonths(1), diaDoMes);
    }

    private static DateOnly DiaNoMes(DateOnly mes, int? diaDoMes) =>
        new(mes.Year, mes.Month, diaDoMes ?? DateTime.DaysInMonth(mes.Year, mes.Month));

    private static List<TomadorParticipacaoDto> ConcentracaoPorTomador(IReadOnlyList<PedidoNotaFiscal> notasDoAno)
    {
        var total = notasDoAno.Sum(item => item.Valor);
        if (total <= 0)
        {
            return [];
        }

        return notasDoAno.GroupBy(item => item.DocumentoTomadorNaEmissao)
            .Select(grupo => new TomadorParticipacaoDto(grupo.OrderByDescending(item => item.SolicitadoEm).First()
                    .NomeTomadorNaEmissao, grupo.Sum(item => item.Valor),
                decimal.Round(grupo.Sum(item => item.Valor) / total * 100, 1)))
            .OrderByDescending(item => item.Valor).Take(MaioresTomadores).ToList();
    }

    private async Task<ContaPainelDto> ContaAsync(Guid empresaId, DateOnly hoje, CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow();
        var conviteAtivo = await banco.Set<Convite>().AnyAsync(item => item.EmpresaId == empresaId
            && item.AceitoEm != null && item.RevogadoEm == null && (item.ExpiraEm == null || item.ExpiraEm > agora),
            cancelamento);
        var emAberto = await banco.Set<CobrancaAssinatura>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId && item.SituacaoPagamento == SituacaoPagamentoAssinatura.NaoPago
                && item.Vencimento <= hoje)
            .OrderBy(item => item.Vencimento).Select(item => (DateOnly?)item.Vencimento)
            .FirstOrDefaultAsync(cancelamento);
        if (conviteAtivo || emAberto is null)
        {
            return new(conviteAtivo, null, false, false);
        }

        var avaliacao = operacionais.AvaliarAssinatura(false, SituacaoPagamentoAssinatura.NaoPago, hoje, emAberto);
        return new(false, avaliacao.DiasDeAtraso, avaliacao.IndicariaAviso, avaliacao.IndicariaSuspensaoEmissao);
    }

    private static DateOnly DataBrasilia(DateTimeOffset instante) =>
        DateOnly.FromDateTime(instante.ToOffset(TimeSpan.FromHours(-3)).DateTime);
}

/// <summary>Avaliação do faturamento registrado e projeção do ano.</summary>
internal sealed record FaturamentoAno(AvaliacaoFaturamento Avaliacao, ProjecaoFaturamento? Projecao);
