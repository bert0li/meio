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
        return new(faturamentoRegistrado, coberturaCompleta, limite, percentual, ClassificarFaixa(percentual));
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
        var mesSeguinte = competencia.AddMonths(1);
        var vencimentoNominal = new DateOnly(mesSeguinte.Year, mesSeguinte.Month, regras.DiaVencimentoDas);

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

    public DateOnly ObterVencimentoOrdinarioDeclaracao(int anoReferencia) =>
        new(anoReferencia + 1, regras.MesVencimentoDeclaracaoAnual, regras.DiaVencimentoDeclaracaoAnual);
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
    decimal FaturamentoProjetado);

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
    AnoFiscalNaoConfigurado
}

public sealed record AvaliacaoFaturamento(
    decimal FaturamentoRegistrado,
    bool CoberturaCompleta,
    decimal? Limite,
    decimal? Percentual,
    FaixaFaturamento? FaixaIndicativa);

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
