using System.Text.Json.Serialization;

namespace Meio.Domain.Regras;

/// <summary>Avalia as regras fiscais com base nos dados da empresa.</summary>
public sealed class RegrasFiscais(ConjuntoRegrasNegocio regras)
{
    public AvaliacaoElegibilidade AvaliarElegibilidade(DadosEmpresa empresa)
    {
        List<PendenciaElegibilidade> pendencias = [];

        if (!empresa.CnpjAtivo)
        {
            pendencias.Add(PendenciaElegibilidade.CnpjAtivoObrigatorio);
        }

        if (!empresa.EnquadradaComoMei)
        {
            pendencias.Add(PendenciaElegibilidade.EnquadramentoMeiObrigatorio);
        }

        if (!empresa.EmpresariaIndividual)
        {
            pendencias.Add(PendenciaElegibilidade.EmpresariaIndividualObrigatoria);
        }

        if (!empresa.OcupacaoPermitida)
        {
            pendencias.Add(PendenciaElegibilidade.OcupacaoRequerRevisao);
        }

        if (empresa.AtendePessoasFisicas)
        {
            pendencias.Add(PendenciaElegibilidade.ApenasTomadoresComCnpj);
        }

        if (empresa.ParticipaDeOutraEmpresa)
        {
            pendencias.Add(PendenciaElegibilidade.ParticipacaoEmOutraEmpresa);
        }

        if (empresa.Estabelecimentos > 1)
        {
            pendencias.Add(PendenciaElegibilidade.MultiplosEstabelecimentos);
        }

        if (empresa.Startup)
        {
            pendencias.Add(PendenciaElegibilidade.ConstituidaComoStartup);
        }

        if (empresa.CessaoOuLocacaoMaoDeObra)
        {
            pendencias.Add(PendenciaElegibilidade.CessaoOuLocacaoDeMaoDeObra);
        }

        if (empresa.SubordinacaoClienteUnico)
        {
            pendencias.Add(PendenciaElegibilidade.SubordinacaoAUmUnicoCliente);
        }

        if (empresa.Empregados > 0 && empresa.EmpregadosSoPisoOuMinimo == false)
        {
            pendencias.Add(PendenciaElegibilidade.RemuneracaoDeEmpregadoRequerRevisao);
        }

        if (empresa.ReceitaAnoAnterior is { } receitaAnterior
            && AvaliarReceitaAnoAnterior(empresa.DataAvaliacao.Year, empresa.DataAbertura, receitaAnterior)
                .GeraPendencia)
        {
            pendencias.Add(PendenciaElegibilidade.ReceitaAnoAnteriorRequerRevisao);
        }

        decimal? limiteFaturamento = null;
        if (regras.AnosFiscais.TryGetValue(empresa.DataAvaliacao.Year, out var anoFiscal))
        {
            limiteFaturamento = anoFiscal.ObterLimiteFaturamento(empresa.DataAbertura, empresa.DataAvaliacao.Year);
            if (empresa.FaturamentoProjetado > limiteFaturamento)
            {
                pendencias.Add(PendenciaElegibilidade.LimiteProjetadoExcedido);
            }

            if (empresa.Empregados > anoFiscal.MaximoEmpregados)
            {
                pendencias.Add(PendenciaElegibilidade.EmpregadosRequeremRevisao);
            }

        }
        else
        {
            pendencias.Add(PendenciaElegibilidade.AnoFiscalNaoConfigurado);
        }

        return new(limiteFaturamento, pendencias);
    }

    public AvaliacaoFaturamento AvaliarFaturamento(
        int ano,
        DateOnly dataAbertura,
        decimal faturamentoAutorizado,
        decimal outroFaturamentoSemSobreposicao,
        bool coberturaCompleta)
    {
        decimal faturamentoRegistrado = faturamentoAutorizado + outroFaturamentoSemSobreposicao;
        if (!regras.AnosFiscais.TryGetValue(ano, out var anoFiscal))
        {
            return new(faturamentoRegistrado, coberturaCompleta, null, null, null);
        }

        decimal limite = anoFiscal.ObterLimiteFaturamento(dataAbertura, ano);
        decimal percentual = faturamentoRegistrado / limite * 100;
        return new(faturamentoRegistrado, coberturaCompleta, limite, percentual, ClassificarFaixa(percentual),
            AvaliarExcesso(ano, dataAbertura, faturamentoRegistrado));
    }

    /// <summary>
    /// Projeta o faturamento do ano pela média dos meses decorridos e calcula a folga até cada faixa.
    /// O mês corrente conta como decorrido. No ano de abertura, a contagem começa no mês de abertura.
    /// </summary>
    public ProjecaoFaturamento? ProjetarFaturamento(
        int ano,
        DateOnly dataAbertura,
        DateOnly dataAvaliacao,
        decimal faturamentoRegistrado)
    {
        if (!regras.AnosFiscais.TryGetValue(ano, out var anoFiscal) || dataAbertura.Year > ano
            || dataAvaliacao.Year < ano)
        {
            return null;
        }

        int mesInicial = dataAbertura.Year == ano ? dataAbertura.Month : 1;
        int mesesAtividade = 13 - mesInicial;
        bool anoEncerrado = dataAvaliacao.Year > ano;
        int mesesDecorridos = anoEncerrado
            ? mesesAtividade
            : Math.Max(1, dataAvaliacao.Month - mesInicial + 1);
        int mesesRestantes = anoEncerrado ? 0 : mesesAtividade - mesesDecorridos + 1;

        decimal limite = anoFiscal.ObterLimiteFaturamento(dataAbertura, ano);
        decimal projecao = anoEncerrado
            ? faturamentoRegistrado
            : decimal.Round(faturamentoRegistrado / mesesDecorridos * mesesAtividade, 2);
        decimal folgaLimite = Folga(limite, regras.PercentualLimiteFaturamento, faturamentoRegistrado);
        decimal percentualProjetado = projecao / limite * 100;

        return new(
            projecao,
            percentualProjetado,
            ClassificarFaixa(percentualProjetado),
            mesesDecorridos,
            mesesAtividade,
            mesesRestantes,
            Folga(limite, regras.PercentualAvisoFaturamento, faturamentoRegistrado),
            folgaLimite,
            Folga(limite, regras.PercentualExcessoFaturamento, faturamentoRegistrado),
            mesesRestantes > 0 ? decimal.Round(folgaLimite / mesesRestantes, 2) : 0);
    }

    /// <summary>
    /// Indica se os valores registrados cobrem o ano desde o início da atividade.
    /// O Meio acompanha as notas a partir do início do acompanhamento. O período anterior precisa estar
    /// coberto por faturamento informado, sem intervalos.
    /// </summary>
    public static bool AvaliarCobertura(
        int ano,
        DateOnly dataAbertura,
        DateOnly inicioAcompanhamento,
        IEnumerable<PeriodoInformado> periodosInformados)
    {
        var inicioAno = new DateOnly(ano, 1, 1);
        var inicioExigido = dataAbertura > inicioAno ? dataAbertura : inicioAno;
        if (inicioAcompanhamento <= inicioExigido)
        {
            return true;
        }

        var fimAno = new DateOnly(ano, 12, 31);
        var fimExigido = inicioAcompanhamento.AddDays(-1) < fimAno ? inicioAcompanhamento.AddDays(-1) : fimAno;
        var coberto = inicioExigido;
        foreach (var periodo in periodosInformados.OrderBy(item => item.Inicio))
        {
            if (periodo.Inicio > coberto)
            {
                break;
            }

            if (periodo.Fim >= coberto)
            {
                coberto = periodo.Fim.AddDays(1);
            }
        }

        return coberto > fimExigido;
    }

    private FaixaFaturamento ClassificarFaixa(decimal percentual) => percentual switch
    {
        _ when percentual > regras.PercentualExcessoFaturamento => FaixaFaturamento.AcimaDaFaixaDeExcesso,
        _ when percentual > regras.PercentualLimiteFaturamento => FaixaFaturamento.AcimaDoLimite,
        _ when percentual >= regras.PercentualAvisoFaturamento => FaixaFaturamento.Aviso,
        _ => FaixaFaturamento.AbaixoDoAviso
    };

    private static decimal Folga(decimal limite, int percentual, decimal faturamentoRegistrado) =>
        Math.Max(0, decimal.Round(limite * percentual / 100 - faturamentoRegistrado, 2));

    public AvaliacaoDas AvaliarDas(
        DateOnly competencia,
        DateOnly dataAvaliacao,
        DateOnly? vencimentoOficial,
        DateOnly? pagamentoOficial)
    {
        var vencimentoNominal = ObterVencimentoDas(competencia);

        var situacao = (pagamentoOficial, vencimentoOficial) switch
        {
            ({ } pagoEm, _) when pagoEm <= dataAvaliacao => SituacaoDas.PagamentoConfirmado,
            (_, null) => SituacaoDas.AguardandoGuiaOficial,
            (_, { } venceEm) when dataAvaliacao > venceEm => SituacaoDas.VencidoSemConfirmacao,
            (_, { } venceEm) when dataAvaliacao == venceEm => SituacaoDas.VenceHoje,
            _ => SituacaoDas.EmAberto
        };

        return new(vencimentoNominal, vencimentoOficial, situacao);
    }

    /// <summary>
    /// Vencimento único do DAS quando não há guia oficial: dia 20 do mês seguinte ao da competência, levado ao
    /// primeiro dia com expediente bancário (Resolução CGSN 140/2018, art. 40, § 3º). Havendo guia oficial, vale o
    /// vencimento impresso nela.
    /// </summary>
    public DateOnly ObterVencimentoDas(DateOnly competencia)
    {
        var mesSeguinte = competencia.AddMonths(1);
        var dia20 = new DateOnly(mesSeguinte.Year, mesSeguinte.Month, regras.DiaVencimentoDas);
        return regras.DiasSemExpedienteBancario.PrimeiroDiaComExpediente(dia20);
    }

    public DateOnly ObterVencimentoOrdinarioDeclaracao(int anoReferencia) =>
        new(anoReferencia + 1, regras.MesVencimentoDeclaracaoAnual, regras.DiaVencimentoDeclaracaoAnual);

    /// <summary>
    /// Prazo da declaração anual. Comum: último dia de maio do ano seguinte, sem prorrogação. Baixa entre janeiro e
    /// abril: último dia de junho do ano da baixa. Baixa nos demais meses: último dia do mês seguinte ao da baixa
    /// (Resolução CGSN 140/2018, art. 109, conforme o documento de ajustes).
    /// </summary>
    public DateOnly ObterPrazoDeclaracao(int anoReferencia, DateOnly? dataBaixa)
    {
        if (dataBaixa is not { } baixa || baixa.Year != anoReferencia)
        {
            return ObterVencimentoOrdinarioDeclaracao(anoReferencia);
        }

        var mesPrazo = baixa.Month <= 4 ? new DateOnly(baixa.Year, 6, 1) : new DateOnly(baixa.Year, baixa.Month, 1)
            .AddMonths(1);
        return mesPrazo.AddMonths(1).AddDays(-1);
    }

    /// <summary>
    /// Data em que a receita da nota conta para o limite. Notas emitidas antes do início da regra contam pela
    /// prestação. Depois dela, a nota emitida no mesmo mês do serviço conta pela emissão; emitida em mês posterior,
    /// conta pela prestação e fica marcada para revisão. Critério provisório do documento de ajustes, enquanto a
    /// norma não definir o que é emissão fora do prazo para o MEI. Este é o único ponto a trocar.
    /// </summary>
    public CompetenciaReceita DefinirCompetenciaReceita(DateOnly prestacao, DateOnly emissao)
    {
        if (emissao < regras.InicioRegraDataEmissao)
        {
            return new(prestacao, false);
        }

        var mesmoMes = emissao.Year == prestacao.Year && emissao.Month == prestacao.Month;
        return mesmoMes ? new(emissao, false) : new(prestacao, emissao > prestacao);
    }

    /// <summary>
    /// Classifica o excesso sobre o limite do ano (LC 123/2006, art. 18-A, §§ 7º e 10, conforme o documento de
    /// ajustes). O Meio só informa: não desenquadra, não calcula a diferença e não bloqueia a emissão.
    /// </summary>
    public SituacaoExcessoLimite AvaliarExcesso(int ano, DateOnly dataAbertura, decimal faturamento)
    {
        if (!regras.AnosFiscais.TryGetValue(ano, out var anoFiscal))
        {
            return SituacaoExcessoLimite.SemExcesso;
        }

        var limite = anoFiscal.ObterLimiteFaturamento(dataAbertura, ano);
        if (faturamento <= limite)
        {
            return SituacaoExcessoLimite.SemExcesso;
        }

        if (faturamento <= limite * regras.PercentualExcessoFaturamento / 100)
        {
            return SituacaoExcessoLimite.AteVintePorCento;
        }

        return dataAbertura.Year == ano
            ? SituacaoExcessoLimite.AcimaDeVintePorCentoNoAnoDeAbertura
            : SituacaoExcessoLimite.AcimaDeVintePorCento;
    }

    /// <summary>
    /// Situação em 2027 conforme a receita de 2026 (Resolução CGSN 140/2018, art. 144-G, conforme o documento de
    /// ajustes). As faixas saem dos parâmetros: limite de 2026, limite de 2026 mais 20% e limite de 2027.
    /// </summary>
    public SituacaoTransicao2027? AvaliarTransicao2027(decimal receita2026)
    {
        if (!regras.AnosFiscais.TryGetValue(2026, out var ano2026) || !regras.AnosFiscais.TryGetValue(2027, out var ano2027))
        {
            return null;
        }

        var limite2026 = ano2026.LimiteAnualFaturamento;
        return receita2026 switch
        {
            _ when receita2026 <= limite2026 => SituacaoTransicao2027.ContinuaMei,
            _ when receita2026 <= limite2026 * regras.PercentualExcessoFaturamento / 100 =>
                SituacaoTransicao2027.ContinuaMeiSemPedido,
            _ when receita2026 <= ano2027.LimiteAnualFaturamento => SituacaoTransicao2027.PodePedirNovaOpcao,
            _ => SituacaoTransicao2027.NaoPodeOptar
        };
    }

    /// <summary>
    /// Indica pendência da receita do ano anterior na triagem. Em 2027 usa a tabela de transição de 2026 (sem
    /// pendência até a faixa "continua MEI sem pedido"); a partir de 2028 compara com o limite do ano anterior,
    /// proporcional quando a empresa abriu naquele ano.
    /// </summary>
    public AvaliacaoReceitaAnoAnterior AvaliarReceitaAnoAnterior(int anoAvaliacao, DateOnly dataAbertura,
        decimal receitaAnoAnterior)
    {
        var anoAnterior = anoAvaliacao - 1;
        if (dataAbertura.Year > anoAnterior)
        {
            return new(null, false, null);
        }

        if (anoAvaliacao == 2027 && AvaliarTransicao2027(receitaAnoAnterior) is { } transicao)
        {
            var limiteTransicao = regras.AnosFiscais[2026].LimiteAnualFaturamento
                * regras.PercentualExcessoFaturamento / 100;
            return new(limiteTransicao, transicao is SituacaoTransicao2027.PodePedirNovaOpcao
                or SituacaoTransicao2027.NaoPodeOptar, transicao);
        }

        if (!regras.AnosFiscais.TryGetValue(anoAnterior, out var anoFiscal))
        {
            return new(null, true, null);
        }

        var limite = anoFiscal.ObterLimiteFaturamento(dataAbertura, anoAnterior);
        return new(limite, receitaAnoAnterior > limite, null);
    }
}

/// <summary>Data em que a receita da nota conta e se o lançamento precisa de revisão da operação.</summary>
public sealed record CompetenciaReceita(DateOnly Data, bool RequerRevisao);

/// <summary>Resultado da conferência da receita do ano anterior na triagem.</summary>
public sealed record AvaliacaoReceitaAnoAnterior(decimal? LimiteReferencia, bool GeraPendencia,
    SituacaoTransicao2027? Transicao);

/// <summary>Efeito do excesso sobre o limite do MEI, para escolher o texto exibido.</summary>
public enum SituacaoExcessoLimite
{
    [JsonStringEnumMemberName("NoExcess")]
    SemExcesso,

    [JsonStringEnumMemberName("UpToTwentyPercent")]
    AteVintePorCento,

    [JsonStringEnumMemberName("AboveTwentyPercent")]
    AcimaDeVintePorCento,

    [JsonStringEnumMemberName("AboveTwentyPercentOpeningYear")]
    AcimaDeVintePorCentoNoAnoDeAbertura
}

/// <summary>Situação em 2027 de quem era MEI em 2026, pela receita de 2026.</summary>
public enum SituacaoTransicao2027
{
    [JsonStringEnumMemberName("RemainsMei")]
    ContinuaMei,

    [JsonStringEnumMemberName("RemainsMeiWithoutRequest")]
    ContinuaMeiSemPedido,

    [JsonStringEnumMemberName("MayRequestNewOption")]
    PodePedirNovaOpcao,

    [JsonStringEnumMemberName("CannotOpt")]
    NaoPodeOptar
}

public sealed record DadosEmpresa(
    DateOnly DataAvaliacao,
    DateOnly DataAbertura,
    bool CnpjAtivo,
    bool EnquadradaComoMei,
    bool EmpresariaIndividual,
    bool OcupacaoPermitida,
    bool AtendePessoasFisicas,
    bool ParticipaDeOutraEmpresa,
    int Estabelecimentos,
    int Empregados,
    decimal FaturamentoProjetado,
    bool Startup = false,
    bool CessaoOuLocacaoMaoDeObra = false,
    bool SubordinacaoClienteUnico = false,
    bool? EmpregadosSoPisoOuMinimo = null,
    decimal? ReceitaAnoAnterior = null,
    decimal[]? FaturamentoMensalAno = null);

public sealed record AvaliacaoElegibilidade(
    decimal? LimiteFaturamento,
    IReadOnlyList<PendenciaElegibilidade> Pendencias);

public enum PendenciaElegibilidade
{
    [JsonStringEnumMemberName("ActiveCnpjRequired")]
    CnpjAtivoObrigatorio,

    [JsonStringEnumMemberName("MeiEnrollmentRequired")]
    EnquadramentoMeiObrigatorio,

    [JsonStringEnumMemberName("IndividualEntrepreneurRequired")]
    EmpresariaIndividualObrigatoria,

    [JsonStringEnumMemberName("OccupationRequiresReview")]
    OcupacaoRequerRevisao,

    [JsonStringEnumMemberName("BusinessCustomersOnly")]
    ApenasTomadoresComCnpj,

    [JsonStringEnumMemberName("ParticipationInAnotherCompany")]
    ParticipacaoEmOutraEmpresa,

    [JsonStringEnumMemberName("MultipleEstablishments")]
    MultiplosEstabelecimentos,

    [JsonStringEnumMemberName("ProjectedLimitExceeded")]
    LimiteProjetadoExcedido,

    [JsonStringEnumMemberName("EmployeesRequireReview")]
    EmpregadosRequeremRevisao,

    [JsonStringEnumMemberName("FiscalYearNotConfigured")]
    AnoFiscalNaoConfigurado,

    [JsonStringEnumMemberName("IncorporatedAsStartup")]
    ConstituidaComoStartup,

    [JsonStringEnumMemberName("LaborSupplyService")]
    CessaoOuLocacaoDeMaoDeObra,

    [JsonStringEnumMemberName("SingleClientSubordination")]
    SubordinacaoAUmUnicoCliente,

    [JsonStringEnumMemberName("EmployeePayRequiresReview")]
    RemuneracaoDeEmpregadoRequerRevisao,

    [JsonStringEnumMemberName("PreviousYearRevenueRequiresReview")]
    ReceitaAnoAnteriorRequerRevisao
}

public sealed record AvaliacaoFaturamento(
    decimal FaturamentoRegistrado,
    bool CoberturaCompleta,
    decimal? Limite,
    decimal? Percentual,
    FaixaFaturamento? FaixaIndicativa,
    SituacaoExcessoLimite Excesso = SituacaoExcessoLimite.SemExcesso);

/// <summary>Projeção do ano e folga em reais até as faixas de aviso, limite e excesso.</summary>
public sealed record ProjecaoFaturamento(
    decimal FaturamentoProjetado,
    decimal PercentualProjetado,
    FaixaFaturamento FaixaProjetada,
    int MesesDecorridos,
    int MesesAtividade,
    int MesesRestantes,
    decimal FolgaAteAviso,
    decimal FolgaAteLimite,
    decimal FolgaAteExcesso,
    decimal FolgaMensalAteLimite);

/// <summary>Intervalo de datas coberto por um faturamento informado.</summary>
public sealed record PeriodoInformado(DateOnly Inicio, DateOnly Fim);

public enum FaixaFaturamento
{
    [JsonStringEnumMemberName("BelowWarning")]
    AbaixoDoAviso,

    [JsonStringEnumMemberName("Warning")]
    Aviso,

    [JsonStringEnumMemberName("AboveLimit")]
    AcimaDoLimite,

    [JsonStringEnumMemberName("AboveExcessThreshold")]
    AcimaDaFaixaDeExcesso
}

/// <summary>
/// Situação da guia. <see cref="VencimentoNominal"/> é o dia 20 já levado ao primeiro dia com expediente bancário.
/// </summary>
public sealed record AvaliacaoDas(
    DateOnly VencimentoNominal,
    DateOnly? VencimentoOficial,
    SituacaoDas Situacao);

public enum SituacaoDas
{
    [JsonStringEnumMemberName("AwaitingOfficialGuide")]
    AguardandoGuiaOficial,

    [JsonStringEnumMemberName("Open")]
    EmAberto,

    [JsonStringEnumMemberName("DueToday")]
    VenceHoje,

    [JsonStringEnumMemberName("PastDueWithoutConfirmation")]
    VencidoSemConfirmacao,

    [JsonStringEnumMemberName("PaymentConfirmed")]
    PagamentoConfirmado
}
