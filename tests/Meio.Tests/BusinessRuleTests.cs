using Meio.Application.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Tests;

[TestClass]
public sealed class BusinessRuleTests
{
    private static readonly BusinessRuleSet Rules = new()
    {
        Revision = "test-revision",
        FiscalYears = new()
        {
            [2027] = new() { AnnualRevenueLimit = 110_000, OpeningYearMonthlyLimit = 9_166.67m, MaximumEmployees = 2 }
        },
        RevenueWarningPercent = 80,
        RevenueReviewPercent = 100,
        RevenueExcessPercent = 120,
        SubscriptionWarningDays = 5,
        SubscriptionSuspensionDays = 15,
        DasDueDay = 20,
        AnnualDeclarationDueMonth = 5,
        AnnualDeclarationDueDay = 31
    };

    private readonly FiscalRulePreview _fiscal = new(Rules);
    private readonly OperationalRulePreview _operational = new(Rules);

    [TestMethod]
    public void ScreeningUsesTheOpeningMonthAndFlagsCasesForReview()
    {
        var result = _fiscal.EvaluateEligibility(new(
            new(2027, 7, 2), new(2027, 7, 1), true, true, true, true, true, false, 1, 3, 55_001));

        Assert.AreEqual(55_000.02m, result.RevenueLimit);
        CollectionAssert.AreEquivalent(new[]
        {
            EligibilityIssue.BusinessCustomersOnly,
            EligibilityIssue.ProjectedLimitExceeded,
            EligibilityIssue.EmployeesRequireReview
        }, result.ReviewIssues.ToArray());
        Assert.AreEqual(Rules.Revision, result.Revision);
    }

    [TestMethod]
    public void UnknownYearKeepsRecordedRevenueWithoutInventingALimit()
    {
        var result = _fiscal.EvaluateRevenue(2029, new(2027, 1, 3), 100, 50, false);

        Assert.AreEqual(150m, result.RecordedRevenue);
        Assert.IsFalse(result.CompleteCoverage);
        Assert.IsNull(result.Limit);
        Assert.IsNull(result.IndicativeBand);
    }

    [TestMethod]
    [DataRow(87999, RevenueBand.BelowWarning)]
    [DataRow(88000, RevenueBand.Warning)]
    [DataRow(110000, RevenueBand.Warning)]
    [DataRow(110001, RevenueBand.AboveLimit)]
    [DataRow(132000, RevenueBand.AboveLimit)]
    [DataRow(132001, RevenueBand.AboveExcessThreshold)]
    public void RevenueUsesUnroundedThresholds(int revenue, RevenueBand expected)
    {
        var result = _fiscal.EvaluateRevenue(2027, new(2026, 1, 1), revenue, 0, true);
        Assert.AreEqual(expected, result.IndicativeBand);
    }

    [TestMethod]
    public void DasUsesTheOfficialDueDateAndRequiresPaymentEvidence()
    {
        var competence = new DateOnly(2027, 1, 1);
        var officialDueDate = new DateOnly(2027, 2, 22);

        var pending = _fiscal.EvaluateDas(competence, new(2027, 2, 25), null, null);
        var open = _fiscal.EvaluateDas(competence, new(2027, 2, 21), officialDueDate, null);
        var dueToday = _fiscal.EvaluateDas(competence, officialDueDate, officialDueDate, null);
        var pastDue = _fiscal.EvaluateDas(competence, new(2027, 2, 23), officialDueDate, null);
        var paid = _fiscal.EvaluateDas(competence, new(2027, 2, 23), officialDueDate, new(2027, 2, 22));

        Assert.AreEqual(new DateOnly(2027, 2, 20), open.NominalDueDate);
        Assert.AreEqual(DasStatus.AwaitingOfficialGuide, pending.Status);
        Assert.AreEqual(DasStatus.Open, open.Status);
        Assert.AreEqual(DasStatus.DueToday, dueToday.Status);
        Assert.AreEqual(DasStatus.PastDueWithoutConfirmation, pastDue.Status);
        Assert.AreEqual(DasStatus.PaymentConfirmed, paid.Status);
    }

    [TestMethod]
    public void RecurringInvoiceHandlesLeapDayAndKeepsServiceDateExplicit()
    {
        var month = new DateOnly(2028, 2, 1);
        var lastDay = new DateOnly(2028, 2, 29);
        var missingServiceDate = _operational.EvaluateInvoiceSchedule(month, null, lastDay, null, false, true, true);
        var withdrawn = _operational.EvaluateInvoiceSchedule(month, null, lastDay, lastDay, false, false, true);
        var late = _operational.EvaluateInvoiceSchedule(month, null, lastDay.AddDays(1), lastDay, false, true, true);
        var paused = _operational.EvaluateInvoiceSchedule(month, null, lastDay, lastDay, true, true, true);
        var ready = _operational.EvaluateInvoiceSchedule(month, null, lastDay, lastDay, false, true, true);

        Assert.AreEqual(lastDay, missingServiceDate.ScheduledDate);
        Assert.AreEqual(lastDay.AddDays(-1), missingServiceDate.ReminderDate);
        Assert.AreEqual(InvoiceScheduleStatus.ServiceDateRequiresReview, missingServiceDate.Status);
        Assert.AreEqual(InvoiceScheduleStatus.AuthorizationRequired, withdrawn.Status);
        Assert.AreEqual(InvoiceScheduleStatus.LateExecutionRequiresReview, late.Status);
        Assert.AreEqual(InvoiceScheduleStatus.Paused, paused.Status);
        Assert.AreEqual(InvoiceScheduleStatus.ReadyForReview, ready.Status);
    }

    [TestMethod]
    public void SubscriptionSeparatesActiveInvitationAndPaymentInProgressFromLateCharges()
    {
        DateOnly asOf = new(2027, 3, 16);
        DateOnly due = new(2027, 3, 1);
        var invited = _operational.EvaluateSubscription(true, SubscriptionPaymentStatus.None, asOf, null);
        var processing = _operational.EvaluateSubscription(false, SubscriptionPaymentStatus.Processing, asOf, due);
        var warningOnly = _operational.EvaluateSubscription(false, SubscriptionPaymentStatus.Unpaid, due.AddDays(5), due);
        var late = _operational.EvaluateSubscription(false, SubscriptionPaymentStatus.Unpaid, asOf, due);

        Assert.AreEqual(SubscriptionAccess.Available, invited.Access);
        Assert.IsFalse(processing.WouldWarn);
        Assert.IsTrue(warningOnly.WouldWarn);
        Assert.IsFalse(warningOnly.WouldSuspendIssuance);
        Assert.IsTrue(late.WouldSuspendIssuance);
        Assert.AreEqual(15, late.DaysPastDue);
    }
}
