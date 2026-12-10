namespace Meio.Application.Rules;

/// <summary>Previews scheduling and account access without initiating external operations.</summary>
public sealed class OperationalRulePreview(BusinessRuleSet rules)
{
    public InvoiceSchedulePreview EvaluateInvoiceSchedule(
        DateOnly month, int? dayOfMonth, DateOnly asOf, DateOnly? serviceDate,
        bool paused, bool authorizationConfirmed, bool accountAllowsIssuance)
    {
        var scheduledDate = new DateOnly(month.Year, month.Month,
            dayOfMonth ?? DateTime.DaysInMonth(month.Year, month.Month));

        var status = true switch
        {
            _ when paused => InvoiceScheduleStatus.Paused,
            _ when !authorizationConfirmed => InvoiceScheduleStatus.AuthorizationRequired,
            _ when !accountAllowsIssuance => InvoiceScheduleStatus.AccountAccessRequired,
            _ when asOf < scheduledDate => InvoiceScheduleStatus.Scheduled,
            _ when asOf > scheduledDate => InvoiceScheduleStatus.LateExecutionRequiresReview,
            _ when serviceDate is null || serviceDate > asOf => InvoiceScheduleStatus.ServiceDateRequiresReview,
            _ => InvoiceScheduleStatus.ReadyForReview
        };

        return new(rules.Revision, scheduledDate, scheduledDate.AddDays(-1), status);
    }

    public SubscriptionPreview EvaluateSubscription(
        bool activeInvitation, SubscriptionPaymentStatus paymentStatus, DateOnly asOf, DateOnly? unpaidDueDate)
    {
        if (activeInvitation || paymentStatus == SubscriptionPaymentStatus.Confirmed)
            return new(rules.Revision, SubscriptionAccess.Available, false, false, null);

        if (paymentStatus != SubscriptionPaymentStatus.Unpaid || unpaidDueDate is null)
            return new(rules.Revision, SubscriptionAccess.RequiresPaymentReview, false, false, null);

        int daysPastDue = Math.Max(0, asOf.DayNumber - unpaidDueDate.Value.DayNumber);
        return new(rules.Revision, SubscriptionAccess.RequiresPaymentReview,
            daysPastDue >= rules.SubscriptionWarningDays, daysPastDue >= rules.SubscriptionSuspensionDays,
            daysPastDue);
    }
}

public sealed record InvoiceSchedulePreview(
    string Revision, DateOnly ScheduledDate, DateOnly ReminderDate, InvoiceScheduleStatus Status);

public enum InvoiceScheduleStatus
{
    Paused,
    AuthorizationRequired,
    AccountAccessRequired,
    Scheduled,
    LateExecutionRequiresReview,
    ServiceDateRequiresReview,
    ReadyForReview
}

public enum SubscriptionPaymentStatus { None, Processing, Confirmed, Unpaid, Refunded, Cancelled }

public sealed record SubscriptionPreview(
    string Revision, SubscriptionAccess Access, bool WouldWarn, bool WouldSuspendIssuance, int? DaysPastDue);

public enum SubscriptionAccess { Available, RequiresPaymentReview }
