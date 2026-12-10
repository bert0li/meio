using Meio.Domain.Regras;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Testes;

[TestClass]
public sealed class TestesRegrasNegocio
{
    private static readonly ConjuntoRegrasNegocio Regras = new()
    {
        Revisao = "test-revision",
        AnosFiscais = new()
        {
            [2027] = new()
            {
                LimiteAnualFaturamento = 110_000,
                LimiteMensalAnoAbertura = 9_166.67m,
                MaximoEmpregados = 2
            }
        },
        PercentualAvisoFaturamento = 80,
        PercentualLimiteFaturamento = 100,
        PercentualExcessoFaturamento = 120,
        DiasAvisoAssinatura = 5,
        DiasSuspensaoAssinatura = 15,
        DiaVencimentoDas = 20,
        MesVencimentoDeclaracaoAnual = 5,
        DiaVencimentoDeclaracaoAnual = 31
    };

    private readonly RegrasFiscais _fiscais = new(Regras);
    private readonly RegrasOperacionais _operacionais = new(Regras);

    [TestMethod]
    public void TriagemUsaMesDeAberturaEIdentificaPendencias()
    {
        var resultado = _fiscais.AvaliarElegibilidade(new(
            new(2027, 7, 2), new(2027, 7, 1), true, true, true, true, true, false, 1, 3, 55_001));

        Assert.AreEqual(55_000.02m, resultado.LimiteFaturamento);
        CollectionAssert.AreEquivalent(new[]
        {
            PendenciaElegibilidade.ApenasTomadoresComCnpj,
            PendenciaElegibilidade.LimiteProjetadoExcedido,
            PendenciaElegibilidade.EmpregadosRequeremRevisao
        }, resultado.Pendencias.ToArray());
    }

    [TestMethod]
    public void AnoSemConfiguracaoMantemFaturamentoRegistrado()
    {
        var resultado = _fiscais.AvaliarFaturamento(2029, new(2027, 1, 3), 100, 50, false);

        Assert.AreEqual(150m, resultado.FaturamentoRegistrado);
        Assert.IsFalse(resultado.CoberturaCompleta);
        Assert.IsNull(resultado.Limite);
        Assert.IsNull(resultado.FaixaIndicativa);
    }

    [TestMethod]
    [DataRow(87999, FaixaFaturamento.AbaixoDoAviso)]
    [DataRow(88000, FaixaFaturamento.Aviso)]
    [DataRow(110000, FaixaFaturamento.Aviso)]
    [DataRow(110001, FaixaFaturamento.AcimaDoLimite)]
    [DataRow(132000, FaixaFaturamento.AcimaDoLimite)]
    [DataRow(132001, FaixaFaturamento.AcimaDaFaixaDeExcesso)]
    public void FaturamentoUsaLimitesSemArredondar(int faturamento, FaixaFaturamento esperado)
    {
        var resultado = _fiscais.AvaliarFaturamento(2027, new(2026, 1, 1), faturamento, 0, true);
        Assert.AreEqual(esperado, resultado.FaixaIndicativa);
    }

    [TestMethod]
    public void DasUsaVencimentoOficialEExigeComprovacaoDePagamento()
    {
        var competencia = new DateOnly(2027, 1, 1);
        var vencimentoOficial = new DateOnly(2027, 2, 22);

        var pendente = _fiscais.AvaliarDas(competencia, new(2027, 2, 25), null, null);
        var emAberto = _fiscais.AvaliarDas(competencia, new(2027, 2, 21), vencimentoOficial, null);
        var venceHoje = _fiscais.AvaliarDas(competencia, vencimentoOficial, vencimentoOficial, null);
        var vencido = _fiscais.AvaliarDas(competencia, new(2027, 2, 23), vencimentoOficial, null);
        var pago = _fiscais.AvaliarDas(competencia, new(2027, 2, 23), vencimentoOficial, new(2027, 2, 22));

        Assert.AreEqual(new DateOnly(2027, 2, 20), emAberto.VencimentoNominal);
        Assert.AreEqual(SituacaoDas.AguardandoGuiaOficial, pendente.Situacao);
        Assert.AreEqual(SituacaoDas.EmAberto, emAberto.Situacao);
        Assert.AreEqual(SituacaoDas.VenceHoje, venceHoje.Situacao);
        Assert.AreEqual(SituacaoDas.VencidoSemConfirmacao, vencido.Situacao);
        Assert.AreEqual(SituacaoDas.PagamentoConfirmado, pago.Situacao);
    }

    [TestMethod]
    public void NotaRecorrenteTrataAnoBissextoEExigeDataDaPrestacao()
    {
        var mes = new DateOnly(2028, 2, 1);
        var ultimoDia = new DateOnly(2028, 2, 29);
        var semDataPrestacao = _operacionais.AvaliarAgendamentoNota(mes, null, ultimoDia, null, false, true, true);
        var semProcuracao = _operacionais.AvaliarAgendamentoNota(
            mes,
            null,
            ultimoDia,
            ultimoDia,
            false,
            false,
            true);
        var emAtraso = _operacionais.AvaliarAgendamentoNota(
            mes,
            null,
            ultimoDia.AddDays(1),
            ultimoDia,
            false,
            true,
            true);
        var pausado = _operacionais.AvaliarAgendamentoNota(mes, null, ultimoDia, ultimoDia, true, true, true);
        var prontoParaRevisao = _operacionais.AvaliarAgendamentoNota(
            mes,
            null,
            ultimoDia,
            ultimoDia,
            false,
            true,
            true);

        Assert.AreEqual(ultimoDia, semDataPrestacao.DataProgramada);
        Assert.AreEqual(ultimoDia.AddDays(-1), semDataPrestacao.DataLembrete);
        Assert.AreEqual(SituacaoAgendamentoNota.DataPrestacaoRequerRevisao, semDataPrestacao.Situacao);
        Assert.AreEqual(SituacaoAgendamentoNota.ProcuracaoObrigatoria, semProcuracao.Situacao);
        Assert.AreEqual(SituacaoAgendamentoNota.ExecucaoAtrasadaRequerRevisao, emAtraso.Situacao);
        Assert.AreEqual(SituacaoAgendamentoNota.Pausado, pausado.Situacao);
        Assert.AreEqual(SituacaoAgendamentoNota.ProntoParaRevisao, prontoParaRevisao.Situacao);
    }

    [TestMethod]
    public void AssinaturaDistingueConviteEProcessamentoDeAtraso()
    {
        DateOnly dataAvaliacao = new(2027, 3, 16);
        DateOnly vencimento = new(2027, 3, 1);
        var porConvite = _operacionais.AvaliarAssinatura(
            true,
            SituacaoPagamentoAssinatura.SemPagamento,
            dataAvaliacao,
            null);
        var emProcessamento = _operacionais.AvaliarAssinatura(
            false,
            SituacaoPagamentoAssinatura.EmProcessamento,
            dataAvaliacao,
            vencimento);
        var somenteAviso = _operacionais.AvaliarAssinatura(
            false,
            SituacaoPagamentoAssinatura.NaoPago,
            vencimento.AddDays(5),
            vencimento);
        var emAtraso = _operacionais.AvaliarAssinatura(
            false,
            SituacaoPagamentoAssinatura.NaoPago,
            dataAvaliacao,
            vencimento);

        Assert.AreEqual(AcessoAssinatura.Disponivel, porConvite.Acesso);
        Assert.IsFalse(emProcessamento.IndicariaAviso);
        Assert.IsTrue(somenteAviso.IndicariaAviso);
        Assert.IsFalse(somenteAviso.IndicariaSuspensaoEmissao);
        Assert.IsTrue(emAtraso.IndicariaSuspensaoEmissao);
        Assert.AreEqual(15, emAtraso.DiasDeAtraso);
    }
}
