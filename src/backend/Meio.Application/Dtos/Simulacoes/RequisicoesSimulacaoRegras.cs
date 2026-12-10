using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Meio.Domain.Regras;

namespace Meio.Application.Dtos.Simulacoes;

/// <summary>Dados fictícios da empresa usados para simular a triagem.</summary>
public sealed record RequisicaoSimulacaoElegibilidade(
    [property: JsonPropertyName("asOf")]
    DateOnly DataAvaliacao,
    [property: JsonPropertyName("openingDate")]
    DateOnly DataAbertura,
    [property: JsonPropertyName("activeCnpj")]
    bool CnpjAtivo,
    [property: JsonPropertyName("isEnrolledAsMei")]
    bool EnquadradaComoMei,
    [property: JsonPropertyName("isIndividualEntrepreneur")]
    bool EmpresariaIndividual,
    [property: JsonPropertyName("occupationIsAllowed")]
    bool OcupacaoPermitida,
    [property: JsonPropertyName("hasNonBusinessCustomers")]
    bool AtendePessoasFisicas,
    [property: JsonPropertyName("participatesInAnotherCompany")]
    bool ParticipaDeOutraEmpresa,
    [property: JsonPropertyName("establishments")]
    [Range(1, int.MaxValue, ErrorMessage = "O valor deve estar entre {1} e {2}.")]
    int Estabelecimentos,
    [property: JsonPropertyName("employees")]
    [Range(0, int.MaxValue, ErrorMessage = "O valor deve estar entre {1} e {2}.")]
    int Empregados,
    [property: JsonPropertyName("projectedRevenue")]
    [Range(0, 1_000_000_000_000, ErrorMessage = "O valor deve estar entre {1} e {2}.")]
    decimal FaturamentoProjetado) : IValidatableObject
{
    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext contextoValidacao)
    {
        if (DataAbertura > DataAvaliacao)
        {
            yield return new("A abertura deve ser anterior ou igual à data da avaliação.", [nameof(DataAbertura)]);
        }
    }
}

/// <summary>Totais de faturamento com valores externos já conciliados para evitar duplicidade.</summary>
public sealed record RequisicaoSimulacaoFaturamento(
    [property: JsonPropertyName("year")]
    [Range(2000, 9998, ErrorMessage = "O valor deve estar entre {1} e {2}.")]
    int Ano,
    [property: JsonPropertyName("openingDate")]
    DateOnly DataAbertura,
    [property: JsonPropertyName("authorizedRevenue")]
    [Range(0, 1_000_000_000_000, ErrorMessage = "O valor deve estar entre {1} e {2}.")]
    decimal FaturamentoAutorizado,
    [property: JsonPropertyName("otherNonOverlappingRevenue")]
    [Range(0, 1_000_000_000_000, ErrorMessage = "O valor deve estar entre {1} e {2}.")]
    decimal OutroFaturamentoSemSobreposicao,
    [property: JsonPropertyName("completeCoverage")]
    bool CoberturaCompleta) : IValidatableObject
{
    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext contextoValidacao)
    {
        if (DataAbertura.Year > Ano)
        {
            yield return new("O ano de referência não pode ser anterior à abertura.", [nameof(Ano)]);
        }
    }
}

/// <summary>Competência e datas oficiais opcionais para simular o DAS.</summary>
public sealed record RequisicaoSimulacaoDas(
    [property: JsonPropertyName("competence")]
    DateOnly Competencia,
    [property: JsonPropertyName("asOf")]
    DateOnly DataAvaliacao,
    [property: JsonPropertyName("officialDueDate")]
    DateOnly? VencimentoOficial = null,
    [property: JsonPropertyName("officialPaymentDate")]
    DateOnly? DataPagamentoOficial = null) : IValidatableObject
{
    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext contextoValidacao)
    {
        if (Competencia.Day != 1 || Competencia.Year is < 2000 or > 9998)
        {
            yield return new("Informe a competência no primeiro dia do mês, entre 2000 e 9998.", [nameof(Competencia)]);
        }

        if (VencimentoOficial < Competencia)
        {
            yield return new("O vencimento oficial não pode ser anterior à competência.", [nameof(VencimentoOficial)]);
        }

        if (DataPagamentoOficial < Competencia || DataPagamentoOficial > DataAvaliacao)
        {
            yield return new("A data de pagamento deve estar entre a competência e a data de avaliação.",
                [nameof(DataPagamentoOficial)]);
        }
    }
}

/// <summary>Dia e condições para simular a emissão mensal de NFS-e.</summary>
public sealed record RequisicaoSimulacaoAgendamento(
    [property: JsonPropertyName("month")]
    DateOnly Mes,
    [property: JsonPropertyName("asOf")]
    DateOnly DataAvaliacao,
    [property: JsonPropertyName("paused")]
    bool Pausado,
    [property: JsonPropertyName("authorizationConfirmed")]
    bool ProcuracaoConfirmada,
    [property: JsonPropertyName("accountAllowsIssuance")]
    bool ContaPermiteEmissao,
    [property: JsonPropertyName("dayOfMonth")]
    [Range(1, 28, ErrorMessage = "O valor deve estar entre {1} e {2}.")]
    int? DiaDoMes = null,
    [property: JsonPropertyName("serviceDate")]
    DateOnly? DataPrestacao = null) : IValidatableObject
{
    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext contextoValidacao)
    {
        if (Mes.Day != 1 || Mes.Year is < 2000 or > 9998)
        {
            yield return new("Informe o primeiro dia do mês, entre 2000 e 9998.", [nameof(Mes)]);
        }
    }
}

/// <summary>Ano de referência para simular o prazo normal da DASN-SIMEI.</summary>
public sealed record RequisicaoSimulacaoDeclaracaoAnual(
    [property: JsonPropertyName("referenceYear")]
    [Range(2000, 9998, ErrorMessage = "O valor deve estar entre {1} e {2}.")]
    int AnoReferencia);

/// <summary>Dados fictícios de pagamento e convite para simular a assinatura.</summary>
public sealed record RequisicaoSimulacaoAssinatura(
    [property: JsonPropertyName("activeInvitation")]
    bool ConviteAtivo,
    [property: JsonPropertyName("paymentStatus")]
    SituacaoPagamentoAssinatura SituacaoPagamento,
    [property: JsonPropertyName("asOf")]
    DateOnly DataAvaliacao,
    [property: JsonPropertyName("unpaidDueDate")]
    DateOnly? VencimentoEmAberto = null);
