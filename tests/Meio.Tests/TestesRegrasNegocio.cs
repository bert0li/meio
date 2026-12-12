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

    [TestMethod]
    public void ProjecaoUsaMediaDosMesesDecorridosEFolgaAteCadaFaixa()
    {
        var projecao = _fiscais.ProjetarFaturamento(2027, new(2020, 5, 10), new(2027, 4, 15), 40_000);

        Assert.IsNotNull(projecao);
        Assert.AreEqual(4, projecao.MesesDecorridos);
        Assert.AreEqual(12, projecao.MesesAtividade);
        Assert.AreEqual(9, projecao.MesesRestantes);
        Assert.AreEqual(120_000m, projecao.FaturamentoProjetado);
        Assert.AreEqual(FaixaFaturamento.AcimaDoLimite, projecao.FaixaProjetada);
        Assert.AreEqual(48_000m, projecao.FolgaAteAviso);
        Assert.AreEqual(70_000m, projecao.FolgaAteLimite);
        Assert.AreEqual(92_000m, projecao.FolgaAteExcesso);
        Assert.AreEqual(7_777.78m, projecao.FolgaMensalAteLimite);
    }

    [TestMethod]
    public void ProjecaoNoAnoDeAberturaComecaNoMesDeAbertura()
    {
        var projecao = _fiscais.ProjetarFaturamento(2027, new(2027, 7, 20), new(2027, 9, 1), 15_000);

        Assert.IsNotNull(projecao);
        Assert.AreEqual(3, projecao.MesesDecorridos);
        Assert.AreEqual(6, projecao.MesesAtividade);
        Assert.AreEqual(30_000m, projecao.FaturamentoProjetado);
        Assert.AreEqual(40_000.02m, projecao.FolgaAteLimite);
    }

    [TestMethod]
    public void ProjecaoDeAnoEncerradoRepeteORegistradoESemParametroRetornaNulo()
    {
        var encerrado = _fiscais.ProjetarFaturamento(2027, new(2020, 1, 1), new(2028, 2, 1), 50_000);

        Assert.IsNotNull(encerrado);
        Assert.AreEqual(50_000m, encerrado.FaturamentoProjetado);
        Assert.AreEqual(0, encerrado.MesesRestantes);
        Assert.AreEqual(0m, encerrado.FolgaMensalAteLimite);
        Assert.IsNull(_fiscais.ProjetarFaturamento(2029, new(2020, 1, 1), new(2029, 2, 1), 1));
        Assert.IsNull(_fiscais.ProjetarFaturamento(2027, new(2028, 1, 1), new(2027, 2, 1), 1));
    }

    [TestMethod]
    public void FolgaNaoFicaNegativaAcimaDoLimite()
    {
        var projecao = _fiscais.ProjetarFaturamento(2027, new(2020, 1, 1), new(2027, 12, 1), 115_000);

        Assert.IsNotNull(projecao);
        Assert.AreEqual(0m, projecao.FolgaAteAviso);
        Assert.AreEqual(0m, projecao.FolgaAteLimite);
        Assert.AreEqual(17_000m, projecao.FolgaAteExcesso);
    }

    [TestMethod]
    public void CoberturaExigeFaturamentoInformadoSemIntervaloAteOInicioDoAcompanhamento()
    {
        DateOnly abertura = new(2020, 3, 1);
        DateOnly acompanhamento = new(2027, 5, 10);

        Assert.IsTrue(RegrasFiscais.AvaliarCobertura(2027, new(2027, 6, 1), acompanhamento, []));
        Assert.IsTrue(RegrasFiscais.AvaliarCobertura(2028, abertura, acompanhamento, []));
        Assert.IsFalse(RegrasFiscais.AvaliarCobertura(2027, abertura, acompanhamento, []));
        Assert.IsTrue(RegrasFiscais.AvaliarCobertura(2027, abertura, acompanhamento,
            [new(new(2027, 3, 1), new(2027, 5, 9)), new(new(2027, 1, 1), new(2027, 2, 28))]));
        Assert.IsFalse(RegrasFiscais.AvaliarCobertura(2027, abertura, acompanhamento,
            [new(new(2027, 1, 1), new(2027, 2, 27)), new(new(2027, 3, 1), new(2027, 5, 9))]));
        Assert.IsFalse(RegrasFiscais.AvaliarCobertura(2027, abertura, acompanhamento,
            [new(new(2027, 1, 1), new(2027, 5, 8))]));
    }

    [TestMethod]
    public void NotaAutorizadaEntraNoFaturamentoPelaDataDaPrestacao()
    {
        var empresaId = Guid.NewGuid();
        var pedido = new Meio.Domain.Entidade.PedidoNotaFiscal
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            TomadorId = Guid.NewGuid(),
            ServicoPrestadoId = Guid.NewGuid(),
            ChaveIdempotencia = "teste",
            DocumentoTomadorNaEmissao = "11222333000181",
            NomeTomadorNaEmissao = "Tomador",
            DescricaoServicoNaEmissao = "Serviço",
            CodigoTributacaoNacional = "010101",
            CodigoMunicipio = "3550308",
            Valor = 1_250.50m,
            DataPrestacao = new(2026, 12, 28),
            Situacao = Meio.Domain.Entidade.SituacaoPedidoNotaFiscal.Autorizado,
            SolicitadoEm = new(2027, 1, 3, 12, 0, 0, TimeSpan.Zero)
        };
        var nota = new Meio.Domain.Entidade.NotaFiscal
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            PedidoNotaFiscalId = pedido.Id,
            Numero = "1",
            ChaveAcesso = "chave",
            AutorizadaEm = new(2027, 1, 3, 12, 0, 0, TimeSpan.Zero)
        };

        var lancamento = Meio.Domain.Entidade.LancamentoReceita.DaNotaAutorizada(nota, pedido, nota.AutorizadaEm);

        Assert.AreEqual(Meio.Domain.Entidade.OrigemReceita.NotaFiscal, lancamento.Origem);
        Assert.AreEqual(nota.Id, lancamento.NotaFiscalId);
        Assert.AreEqual(1_250.50m, lancamento.Valor);
        Assert.AreEqual(new DateOnly(2026, 12, 28), lancamento.InicioPeriodo);
        Assert.AreEqual(new DateOnly(2026, 12, 28), lancamento.FimPeriodo);
    }
}
