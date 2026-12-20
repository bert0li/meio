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
            [2026] = new()
            {
                LimiteAnualFaturamento = 81_000,
                LimiteMensalAnoAbertura = 6_750,
                MaximoEmpregados = 1
            },
            [2027] = new()
            {
                LimiteAnualFaturamento = 110_000,
                LimiteMensalAnoAbertura = 9_166.67m,
                MaximoEmpregados = 2
            },
            [2028] = new()
            {
                LimiteAnualFaturamento = 140_000,
                LimiteMensalAnoAbertura = 11_666.67m,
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
        DiaVencimentoDeclaracaoAnual = 31,
        InicioRegraDataEmissao = new(2027, 1, 1),
        DiasAvisoVencimentoDas = 5,
        DiasAvisoVencimentoProcuracao = 30,
        DiasSemExpedienteBancario = new()
        {
            DatasFixas = ["01-01", "04-21", "05-01", "09-07", "10-12", "11-02", "11-15", "11-20", "12-25"],
            DatasMoveis = new()
            {
                [2027] = [new(2027, 2, 8), new(2027, 2, 9), new(2027, 3, 26), new(2027, 5, 27)]
            }
        }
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

        Assert.AreEqual(new DateOnly(2027, 2, 22), emAberto.VencimentoNominal);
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
    public void NotaAutorizadaEntraNoFaturamentoPelaDataDefinida()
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
            DataPrestacao = new(2027, 12, 28),
            Situacao = Meio.Domain.Entidade.SituacaoPedidoNotaFiscal.Autorizado,
            SolicitadoEm = new(2028, 1, 5, 12, 0, 0, TimeSpan.Zero)
        };
        var nota = new Meio.Domain.Entidade.NotaFiscal
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            PedidoNotaFiscalId = pedido.Id,
            Numero = "1",
            ChaveAcesso = "chave",
            AutorizadaEm = new(2028, 1, 5, 12, 0, 0, TimeSpan.Zero)
        };
        var emissao = new DateOnly(2028, 1, 5);
        var competencia = _fiscais.DefinirCompetenciaReceita(pedido.DataPrestacao, emissao);

        var lancamento = Meio.Domain.Entidade.LancamentoReceita.DaNotaAutorizada(nota, pedido, competencia, emissao,
            nota.AutorizadaEm);

        Assert.AreEqual(Meio.Domain.Entidade.OrigemReceita.NotaFiscal, lancamento.Origem);
        Assert.AreEqual(nota.Id, lancamento.NotaFiscalId);
        Assert.AreEqual(1_250.50m, lancamento.Valor);
        Assert.AreEqual(new DateOnly(2027, 12, 28), lancamento.InicioPeriodo);
        Assert.AreEqual(new DateOnly(2027, 12, 28), lancamento.FimPeriodo);
        Assert.AreEqual(emissao, lancamento.DataEmissaoNota);
        Assert.IsTrue(lancamento.RevisaoPendente);
    }

    [TestMethod]
    public void Caso9NotaNoMesDoServicoContaPelaEmissao()
    {
        var competencia = _fiscais.DefinirCompetenciaReceita(new(2027, 3, 10), new(2027, 3, 25));

        Assert.AreEqual(new DateOnly(2027, 3, 25), competencia.Data);
        Assert.IsFalse(competencia.RequerRevisao);
    }

    [TestMethod]
    public void NotaEmitidaAntesDoInicioDaRegraContaPelaPrestacao()
    {
        var competencia = _fiscais.DefinirCompetenciaReceita(new(2026, 12, 3), new(2026, 12, 20));

        Assert.AreEqual(new DateOnly(2026, 12, 3), competencia.Data);
        Assert.IsFalse(competencia.RequerRevisao);
    }

    [TestMethod]
    [DataRow(2027, 3, 15, 91_666.70)]
    [DataRow(2027, 1, 5, 110_000)]
    [DataRow(2027, 7, 1, 55_000.02)]
    [DataRow(2028, 1, 2, 140_000)]
    public void Casos1E2E6LimiteDoAnoDeAberturaNuncaPassaDoAnual(int ano, int mes, int dia, double esperado)
    {
        var avaliacao = _fiscais.AvaliarFaturamento(ano, new(ano, mes, dia), 0, 0, true);

        Assert.AreEqual((decimal)esperado, avaliacao.Limite);
    }

    [TestMethod]
    public void Caso3FaixasDe2027()
    {
        var abertura = new DateOnly(2020, 5, 1);

        Assert.AreEqual(FaixaFaturamento.Aviso, _fiscais.AvaliarFaturamento(2027, abertura, 0, 88_000, true)
            .FaixaIndicativa);
        Assert.AreEqual(FaixaFaturamento.Aviso, _fiscais.AvaliarFaturamento(2027, abertura, 0, 110_000, true)
            .FaixaIndicativa);
        Assert.AreEqual(FaixaFaturamento.AcimaDoLimite, _fiscais.AvaliarFaturamento(2027, abertura, 0, 132_000, true)
            .FaixaIndicativa);
        Assert.AreEqual(FaixaFaturamento.AcimaDaFaixaDeExcesso, _fiscais
            .AvaliarFaturamento(2027, abertura, 0, 132_000.01m, true).FaixaIndicativa);
    }

    [TestMethod]
    public void Casos4A6TextoDoExcessoDependeDaFaixaEDoAnoDeAbertura()
    {
        Assert.AreEqual(SituacaoExcessoLimite.SemExcesso, _fiscais.AvaliarExcesso(2027, new(2020, 1, 1), 110_000));
        Assert.AreEqual(SituacaoExcessoLimite.AteVintePorCento,
            _fiscais.AvaliarExcesso(2027, new(2020, 1, 1), 120_000));
        Assert.AreEqual(SituacaoExcessoLimite.AcimaDeVintePorCento,
            _fiscais.AvaliarExcesso(2027, new(2020, 1, 1), 135_000));
        Assert.AreEqual(SituacaoExcessoLimite.AteVintePorCento,
            _fiscais.AvaliarExcesso(2027, new(2027, 7, 1), 66_000.02m));
        Assert.AreEqual(SituacaoExcessoLimite.AcimaDeVintePorCentoNoAnoDeAbertura,
            _fiscais.AvaliarExcesso(2027, new(2027, 7, 1), 70_000));
    }

    [TestMethod]
    [DataRow(81_000, SituacaoTransicao2027.ContinuaMei)]
    [DataRow(90_000, SituacaoTransicao2027.ContinuaMeiSemPedido)]
    [DataRow(97_200, SituacaoTransicao2027.ContinuaMeiSemPedido)]
    [DataRow(100_000, SituacaoTransicao2027.PodePedirNovaOpcao)]
    [DataRow(110_000, SituacaoTransicao2027.PodePedirNovaOpcao)]
    [DataRow(115_000, SituacaoTransicao2027.NaoPodeOptar)]
    public void Casos7E8TransicaoDe2026(int receita, SituacaoTransicao2027 esperado)
    {
        Assert.AreEqual(esperado, _fiscais.AvaliarTransicao2027(receita));
    }

    [TestMethod]
    [DataRow(2026, 11, 2026, 12, 21)]
    [DataRow(2026, 10, 2026, 11, 23)]
    [DataRow(2027, 5, 2027, 6, 21)]
    [DataRow(2027, 10, 2027, 11, 22)]
    [DataRow(2027, 1, 2027, 2, 22)]
    public void Casos11A13VencimentoDoDasVaiAoPrimeiroDiaComExpediente(int ano, int mes, int anoVence, int mesVence,
        int diaVence)
    {
        Assert.AreEqual(new DateOnly(anoVence, mesVence, diaVence), _fiscais.ObterVencimentoDas(new(ano, mes, 1)));
    }

    [TestMethod]
    public void DasSoVenceNoDiaSeguinteAoVencimentoAjustado()
    {
        var competencia = new DateOnly(2027, 10, 1);
        var vencimento = new DateOnly(2027, 11, 22);

        Assert.AreEqual(SituacaoDas.VenceHoje, _fiscais.AvaliarDas(competencia, vencimento, vencimento, null).Situacao);
        Assert.AreEqual(SituacaoDas.VencidoSemConfirmacao,
            _fiscais.AvaliarDas(competencia, vencimento.AddDays(1), vencimento, null).Situacao);
    }

    [TestMethod]
    public void Casos14E15EmpregadosNaTriagem()
    {
        var acimaDoPiso = _fiscais.AvaliarElegibilidade(new(new(2027, 2, 1), new(2020, 1, 1), true, true, true, true,
            false, false, 1, 2, 10_000, EmpregadosSoPisoOuMinimo: false));
        var doisEm2026 = _fiscais.AvaliarElegibilidade(new(new(2026, 6, 1), new(2020, 1, 1), true, true, true, true,
            false, false, 1, 2, 10_000, EmpregadosSoPisoOuMinimo: true));
        var doisEm2027 = _fiscais.AvaliarElegibilidade(new(new(2027, 6, 1), new(2020, 1, 1), true, true, true, true,
            false, false, 1, 2, 10_000, EmpregadosSoPisoOuMinimo: true));

        CollectionAssert.Contains(acimaDoPiso.Pendencias.ToArray(),
            PendenciaElegibilidade.RemuneracaoDeEmpregadoRequerRevisao);
        CollectionAssert.Contains(doisEm2026.Pendencias.ToArray(), PendenciaElegibilidade.EmpregadosRequeremRevisao);
        Assert.AreEqual(0, doisEm2027.Pendencias.Count);
    }

    [TestMethod]
    public void TriagemDe2027UsaTabelaDeTransicaoParaReceitaDe2026()
    {
        DadosEmpresa Dados(decimal receita) => new(new(2027, 1, 10), new(2020, 1, 1), true, true, true, true, false,
            false, 1, 0, 1_000, ReceitaAnoAnterior: receita);

        Assert.AreEqual(0, _fiscais.AvaliarElegibilidade(Dados(97_200)).Pendencias.Count);
        CollectionAssert.Contains(_fiscais.AvaliarElegibilidade(Dados(97_200.01m)).Pendencias.ToArray(),
            PendenciaElegibilidade.ReceitaAnoAnteriorRequerRevisao);
    }

    [TestMethod]
    public void TriagemDe2028ComparaReceitaComLimiteProporcionalDoAnoAnterior()
    {
        var avaliacao = _fiscais.AvaliarReceitaAnoAnterior(2028, new(2027, 7, 1), 55_000.03m);

        Assert.AreEqual(55_000.02m, avaliacao.LimiteReferencia);
        Assert.IsTrue(avaliacao.GeraPendencia);
    }

    [TestMethod]
    [DataRow(null, null, 2028, 5, 31)]
    [DataRow(2027, 3, 2027, 6, 30)]
    [DataRow(2027, 8, 2027, 9, 30)]
    [DataRow(2027, 12, 2028, 1, 31)]
    public void PrazoDaDeclaracaoConsideraBaixa(int? anoBaixa, int? mesBaixa, int ano, int mes, int dia)
    {
        DateOnly? baixa = anoBaixa is null ? null : new DateOnly(anoBaixa.Value, mesBaixa!.Value, 10);

        Assert.AreEqual(new DateOnly(ano, mes, dia), _fiscais.ObterPrazoDeclaracao(2027, baixa));
    }
}
