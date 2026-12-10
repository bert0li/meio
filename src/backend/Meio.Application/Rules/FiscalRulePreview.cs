namespace Meio.Application.Rules;

/// <summary>Calculates draft fiscal outcomes without modifying customer or government records.</summary>
public sealed class FiscalRulePreview(BusinessRuleSet rules)
{
    public EligibilityPreview EvaluateEligibility(CompanyFacts company)
    {
        List<EligibilityIssue> issues = [];

        if (!company.ActiveCnpj)
            issues.Add(EligibilityIssue.ActiveCnpjRequired);
        if (!company.IsEnrolledAsMei)
            issues.Add(EligibilityIssue.MeiEnrollmentRequired);
        if (!company.IsIndividualEntrepreneur)
            issues.Add(EligibilityIssue.IndividualEntrepreneurRequired);
        if (!company.OccupationIsAllowed)
            issues.Add(EligibilityIssue.OccupationRequiresReview);
        if (company.HasNonBusinessCustomers)
            issues.Add(EligibilityIssue.BusinessCustomersOnly);
        if (company.ParticipatesInAnotherCompany)
            issues.Add(EligibilityIssue.ParticipationInAnotherCompany);
        if (company.Establishments > 1)
            issues.Add(EligibilityIssue.MultipleEstablishments);

        decimal? revenueLimit = null;
        if (rules.FiscalYears.TryGetValue(company.AsOf.Year, out var fiscalYear))
        {
            revenueLimit = fiscalYear.GetRevenueLimit(company.OpeningDate, company.AsOf.Year);
            if (company.ProjectedRevenue > revenueLimit)
                issues.Add(EligibilityIssue.ProjectedLimitExceeded);
            if (company.Employees > fiscalYear.MaximumEmployees)
                issues.Add(EligibilityIssue.EmployeesRequireReview);
        }
        else
        {
            issues.Add(EligibilityIssue.FiscalYearNotConfigured);
        }

        return new(rules.Revision, revenueLimit, issues);
    }

    public RevenuePreview EvaluateRevenue(
        int year, DateOnly openingDate, decimal authorizedRevenue,
        decimal otherNonOverlappingRevenue, bool completeCoverage)
    {
        decimal recordedRevenue = authorizedRevenue + otherNonOverlappingRevenue;
        if (!rules.FiscalYears.TryGetValue(year, out var fiscalYear))
            return new(rules.Revision, recordedRevenue, completeCoverage, null, null, null);

        decimal limit = fiscalYear.GetRevenueLimit(openingDate, year);
        decimal percentage = recordedRevenue / limit * 100;
        var band = percentage switch
        {
            _ when percentage > rules.RevenueExcessPercent => RevenueBand.AboveExcessThreshold,
            _ when percentage > rules.RevenueReviewPercent => RevenueBand.AboveLimit,
            _ when percentage >= rules.RevenueWarningPercent => RevenueBand.Warning,
            _ => RevenueBand.BelowWarning
        };
        return new(rules.Revision, recordedRevenue, completeCoverage, limit, percentage, band);
    }

    public DasPreview EvaluateDas(
        DateOnly competence, DateOnly asOf, DateOnly? officialDueDate, DateOnly? officialPaymentDate)
    {
        var nextMonth = competence.AddMonths(1);
        var nominalDueDate = new DateOnly(nextMonth.Year, nextMonth.Month, rules.DasDueDay);

        var status = (officialPaymentDate, officialDueDate) switch
        {
            ({ } paidOn, _) when paidOn <= asOf => DasStatus.PaymentConfirmed,
            (_, null) => DasStatus.AwaitingOfficialGuide,
            (_, { } dueOn) when asOf > dueOn => DasStatus.PastDueWithoutConfirmation,
            (_, { } dueOn) when asOf == dueOn => DasStatus.DueToday,
            _ => DasStatus.Open
        };

        return new(rules.Revision, nominalDueDate, officialDueDate, status);
    }

    public AnnualDeclarationPreview EvaluateAnnualDeclaration(int referenceYear) =>
        new(rules.Revision, referenceYear,
            new DateOnly(referenceYear + 1, rules.AnnualDeclarationDueMonth, rules.AnnualDeclarationDueDay));
}

public sealed record CompanyFacts(
    DateOnly AsOf, DateOnly OpeningDate, bool ActiveCnpj, bool IsEnrolledAsMei,
    bool IsIndividualEntrepreneur, bool OccupationIsAllowed, bool HasNonBusinessCustomers,
    bool ParticipatesInAnotherCompany, int Establishments, int Employees, decimal ProjectedRevenue);

public sealed record EligibilityPreview(
    string Revision, decimal? RevenueLimit, IReadOnlyList<EligibilityIssue> ReviewIssues);

public enum EligibilityIssue
{
    ActiveCnpjRequired,
    MeiEnrollmentRequired,
    IndividualEntrepreneurRequired,
    OccupationRequiresReview,
    BusinessCustomersOnly,
    ParticipationInAnotherCompany,
    MultipleEstablishments,
    ProjectedLimitExceeded,
    EmployeesRequireReview,
    FiscalYearNotConfigured
}

public sealed record RevenuePreview(
    string Revision, decimal RecordedRevenue, bool CompleteCoverage,
    decimal? Limit, decimal? Percentage, RevenueBand? IndicativeBand);

public enum RevenueBand { BelowWarning, Warning, AboveLimit, AboveExcessThreshold }

public sealed record DasPreview(
    string Revision, DateOnly NominalDueDate, DateOnly? OfficialDueDate, DasStatus Status);

public enum DasStatus { AwaitingOfficialGuide, Open, DueToday, PastDueWithoutConfirmation, PaymentConfirmed }

public sealed record AnnualDeclarationPreview(string Revision, int ReferenceYear, DateOnly OrdinaryDueDate);
