namespace Meio.Application.Rules;

/// <summary>Versioned values used to preview rules under review.</summary>
public sealed class BusinessRuleSet
{
    public string Revision { get; init; } = "";
    public Dictionary<int, FiscalYearRules> FiscalYears { get; init; } = [];
    public int RevenueWarningPercent { get; init; }
    public int RevenueReviewPercent { get; init; }
    public int RevenueExcessPercent { get; init; }
    public int SubscriptionWarningDays { get; init; }
    public int SubscriptionSuspensionDays { get; init; }
    public int DasDueDay { get; init; }
    public int AnnualDeclarationDueMonth { get; init; }
    public int AnnualDeclarationDueDay { get; init; }

    public bool IsValid() =>
        !string.IsNullOrWhiteSpace(Revision) &&
        FiscalYears.Count > 0 &&
        FiscalYears.All(entry => entry.Key is >= 2000 and <= 9998 && entry.Value.IsValid()) &&
        RevenueWarningPercent is > 0 and < 100 &&
        RevenueReviewPercent == 100 &&
        RevenueExcessPercent > RevenueReviewPercent &&
        SubscriptionWarningDays > 0 &&
        SubscriptionSuspensionDays > SubscriptionWarningDays &&
        DasDueDay is >= 1 and <= 28 &&
        AnnualDeclarationDueMonth is >= 1 and <= 12 &&
        AnnualDeclarationDueDay >= 1 &&
        AnnualDeclarationDueDay <= DateTime.DaysInMonth(2001, AnnualDeclarationDueMonth);
}

/// <summary>Fiscal parameters for one calendar year, subject to accounting review.</summary>
public sealed record FiscalYearRules
{
    public decimal AnnualRevenueLimit { get; init; }
    public decimal OpeningYearMonthlyLimit { get; init; }
    public int MaximumEmployees { get; init; } = -1;

    internal bool IsValid() =>
        AnnualRevenueLimit > 0 &&
        OpeningYearMonthlyLimit > 0 &&
        OpeningYearMonthlyLimit <= AnnualRevenueLimit &&
        MaximumEmployees >= 0;

    internal decimal GetRevenueLimit(DateOnly openingDate, int year) =>
        openingDate.Year == year
            ? OpeningYearMonthlyLimit * (13 - openingDate.Month)
            : AnnualRevenueLimit;
}
