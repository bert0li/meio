using Microsoft.AspNetCore.Http.HttpResults;
using Meio.Application.Rules;

namespace Meio.Api.Endpoints;

internal static class RulePreviewEndpoints
{
    public static void MapRulePreviews(this WebApplication app)
    {
        var group = app.MapGroup("/api/development/rule-previews")
            .WithTags("Revisão de regras");

        group.MapPost("/eligibility", PreviewEligibility)
            .WithName("PreviewEligibility")
            .WithSummary("Simula a triagem de uma empresa com dados fictícios.")
            .ProducesValidationProblem();

        group.MapPost("/revenue", PreviewRevenue)
            .WithName("PreviewRevenue")
            .WithSummary("Simula o cálculo do faturamento em relação ao limite anual.")
            .ProducesValidationProblem();

        group.MapPost("/das", PreviewDas)
            .WithName("PreviewDas")
            .WithSummary("Simula o acompanhamento de uma competência do DAS.")
            .ProducesValidationProblem();

        group.MapPost("/recurring-invoice", PreviewSchedule)
            .WithName("PreviewRecurringInvoice")
            .WithSummary("Simula uma ocorrência mensal de emissão de nota.")
            .ProducesValidationProblem();

        group.MapPost("/annual-declaration", PreviewAnnualDeclaration)
            .WithName("PreviewAnnualDeclaration")
            .WithSummary("Simula o prazo normal da declaração anual.")
            .ProducesValidationProblem();

        group.MapPost("/subscription", PreviewSubscription)
            .WithName("PreviewSubscription")
            .WithSummary("Simula as condições de acesso e os avisos da assinatura.")
            .ProducesValidationProblem();
    }

    private static Ok<EligibilityPreview> PreviewEligibility(EligibilityPreviewRequest request, FiscalRulePreview preview) =>
        TypedResults.Ok(preview.EvaluateEligibility(new(
            request.AsOf, request.OpeningDate, request.ActiveCnpj, request.IsEnrolledAsMei,
            request.IsIndividualEntrepreneur, request.OccupationIsAllowed, request.HasNonBusinessCustomers,
            request.ParticipatesInAnotherCompany, request.Establishments, request.Employees, request.ProjectedRevenue)));

    private static Ok<RevenuePreview> PreviewRevenue(RevenuePreviewRequest request, FiscalRulePreview preview) =>
        TypedResults.Ok(preview.EvaluateRevenue(request.Year, request.OpeningDate, request.AuthorizedRevenue,
            request.OtherNonOverlappingRevenue, request.CompleteCoverage));

    private static Ok<DasPreview> PreviewDas(DasPreviewRequest request, FiscalRulePreview preview) =>
        TypedResults.Ok(preview.EvaluateDas(request.Competence, request.AsOf, request.OfficialDueDate, request.OfficialPaymentDate));

    private static Ok<InvoiceSchedulePreview> PreviewSchedule(SchedulePreviewRequest request, OperationalRulePreview preview) =>
        TypedResults.Ok(preview.EvaluateInvoiceSchedule(request.Month, request.DayOfMonth, request.AsOf,
            request.ServiceDate, request.Paused, request.AuthorizationConfirmed, request.AccountAllowsIssuance));

    private static Ok<AnnualDeclarationPreview> PreviewAnnualDeclaration(AnnualDeclarationPreviewRequest request, FiscalRulePreview preview) =>
        TypedResults.Ok(preview.EvaluateAnnualDeclaration(request.ReferenceYear));

    private static Ok<SubscriptionPreview> PreviewSubscription(SubscriptionPreviewRequest request, OperationalRulePreview preview) =>
        TypedResults.Ok(preview.EvaluateSubscription(request.ActiveInvitation, request.PaymentStatus, request.AsOf, request.UnpaidDueDate));
}
