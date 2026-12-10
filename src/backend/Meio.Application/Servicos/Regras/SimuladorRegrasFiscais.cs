using System.Text.Json.Serialization;
using Meio.Domain.Regras;

namespace Meio.Application.Servicos.Regras;

/// <summary>Apresenta as avaliações fiscais e a revisão usada na simulação.</summary>
public sealed class SimuladorRegrasFiscais(ConjuntoRegrasNegocio regras, RegrasFiscais regrasFiscais)
{
    public SimulacaoElegibilidade AvaliarElegibilidade(DadosEmpresa empresa)
    {
        var avaliacao = regrasFiscais.AvaliarElegibilidade(empresa);
        return new(regras.Revisao, avaliacao.LimiteFaturamento, avaliacao.Pendencias);
    }

    public SimulacaoFaturamento AvaliarFaturamento(
        int ano,
        DateOnly dataAbertura,
        decimal faturamentoAutorizado,
        decimal outroFaturamentoSemSobreposicao,
        bool coberturaCompleta)
    {
        var avaliacao = regrasFiscais.AvaliarFaturamento(
            ano, dataAbertura, faturamentoAutorizado, outroFaturamentoSemSobreposicao, coberturaCompleta);

        return new(regras.Revisao, avaliacao.FaturamentoRegistrado, avaliacao.CoberturaCompleta,
            avaliacao.Limite, avaliacao.Percentual, avaliacao.FaixaIndicativa);
    }

    public SimulacaoDas AvaliarDas(
        DateOnly competencia,
        DateOnly dataAvaliacao,
        DateOnly? vencimentoOficial,
        DateOnly? pagamentoOficial)
    {
        var avaliacao = regrasFiscais.AvaliarDas(competencia, dataAvaliacao, vencimentoOficial, pagamentoOficial);
        return new(regras.Revisao, avaliacao.VencimentoNominal, avaliacao.VencimentoOficial, avaliacao.Situacao);
    }

    public SimulacaoDeclaracaoAnual AvaliarDeclaracaoAnual(int anoReferencia) =>
        new(regras.Revisao, anoReferencia, regrasFiscais.ObterVencimentoOrdinarioDeclaracao(anoReferencia));
}

public sealed record SimulacaoElegibilidade(
    [property: JsonPropertyName("revision")]
    string Revisao,
    [property: JsonPropertyName("revenueLimit")]
    decimal? LimiteFaturamento,
    [property: JsonPropertyName("reviewIssues")]
    IReadOnlyList<PendenciaElegibilidade> Pendencias);

public sealed record SimulacaoFaturamento(
    [property: JsonPropertyName("revision")]
    string Revisao,
    [property: JsonPropertyName("recordedRevenue")]
    decimal FaturamentoRegistrado,
    [property: JsonPropertyName("completeCoverage")]
    bool CoberturaCompleta,
    [property: JsonPropertyName("limit")]
    decimal? Limite,
    [property: JsonPropertyName("percentage")]
    decimal? Percentual,
    [property: JsonPropertyName("indicativeBand")]
    FaixaFaturamento? FaixaIndicativa);

public sealed record SimulacaoDas(
    [property: JsonPropertyName("revision")]
    string Revisao,
    [property: JsonPropertyName("nominalDueDate")]
    DateOnly VencimentoNominal,
    [property: JsonPropertyName("officialDueDate")]
    DateOnly? VencimentoOficial,
    [property: JsonPropertyName("status")]
    SituacaoDas Situacao);

public sealed record SimulacaoDeclaracaoAnual(
    [property: JsonPropertyName("revision")]
    string Revisao,
    [property: JsonPropertyName("referenceYear")]
    int AnoReferencia,
    [property: JsonPropertyName("ordinaryDueDate")]
    DateOnly VencimentoOrdinario);
