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
        var faixa = percentual switch
        {
            _ when percentual > regras.PercentualExcessoFaturamento => FaixaFaturamento.AcimaDaFaixaDeExcesso,
            _ when percentual > regras.PercentualLimiteFaturamento => FaixaFaturamento.AcimaDoLimite,
            _ when percentual >= regras.PercentualAvisoFaturamento => FaixaFaturamento.Aviso,
            _ => FaixaFaturamento.AbaixoDoAviso
        };
        return new(faturamentoRegistrado, coberturaCompleta, limite, percentual, faixa);
    }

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
