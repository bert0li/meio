using System.ComponentModel.DataAnnotations;
using Meio.Application.Rules;

namespace Meio.Api.Endpoints;

/// <summary>Fictitious company data used to preview screening.</summary>
public sealed record EligibilityPreviewRequest(
    DateOnly AsOf,
    DateOnly OpeningDate,
    bool ActiveCnpj,
    bool IsEnrolledAsMei,
    bool IsIndividualEntrepreneur,
    bool OccupationIsAllowed,
    bool HasNonBusinessCustomers,
    bool ParticipatesInAnotherCompany,
    [Range(1, int.MaxValue)] int Establishments,
    [Range(0, int.MaxValue)] int Employees,
    [Range(0, 1_000_000_000_000)] decimal ProjectedRevenue) : IValidatableObject
{
    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OpeningDate > AsOf)
            yield return new("A abertura deve ser anterior ou igual à data da avaliação.", [nameof(OpeningDate)]);
    }
}

/// <summary>Revenue totals with external amounts already reconciled to prevent overlap.</summary>
public sealed record RevenuePreviewRequest(
    [Range(2000, 9998)] int Year,
    DateOnly OpeningDate,
    [Range(0, 1_000_000_000_000)] decimal AuthorizedRevenue,
    [Range(0, 1_000_000_000_000)] decimal OtherNonOverlappingRevenue,
    bool CompleteCoverage) : IValidatableObject
{
    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OpeningDate.Year > Year)
            yield return new("O ano de referência não pode ser anterior à abertura.", [nameof(Year)]);
    }
}

/// <summary>Reference month and optional official dates for a DAS preview.</summary>
public sealed record DasPreviewRequest(
    DateOnly Competence,
    DateOnly AsOf,
    DateOnly? OfficialDueDate = null,
    DateOnly? OfficialPaymentDate = null) : IValidatableObject
{
    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Competence.Day != 1 || Competence.Year is < 2000 or > 9998)
            yield return new("Informe a competência no primeiro dia do mês, entre 2000 e 9998.", [nameof(Competence)]);

        if (OfficialDueDate < Competence)
            yield return new("O vencimento oficial não pode ser anterior à competência.", [nameof(OfficialDueDate)]);

        if (OfficialPaymentDate < Competence || OfficialPaymentDate > AsOf)
            yield return new("A data de pagamento deve estar entre a competência e a data de avaliação.",
                [nameof(OfficialPaymentDate)]);
    }
}

/// <summary>Selected issue day and conditions for a monthly NFS-e preview.</summary>
public sealed record SchedulePreviewRequest(
    DateOnly Month,
    DateOnly AsOf,
    bool Paused,
    bool AuthorizationConfirmed,
    bool AccountAllowsIssuance,
    [Range(1, 28)] int? DayOfMonth = null,
    DateOnly? ServiceDate = null) : IValidatableObject
{
    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Month.Day != 1 || Month.Year is < 2000 or > 9998)
            yield return new("Informe o primeiro dia do mês, entre 2000 e 9998.", [nameof(Month)]);
    }
}

/// <summary>Reference year for the ordinary DASN-SIMEI deadline.</summary>
public sealed record AnnualDeclarationPreviewRequest([Range(2000, 9998)] int ReferenceYear);

/// <summary>Fictitious payment and invitation status for a subscription preview.</summary>
public sealed record SubscriptionPreviewRequest(
    bool ActiveInvitation,
    SubscriptionPaymentStatus PaymentStatus,
    DateOnly AsOf,
    DateOnly? UnpaidDueDate = null);
