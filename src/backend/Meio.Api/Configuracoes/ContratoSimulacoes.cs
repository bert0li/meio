using System.Reflection;
using System.Text.Json.Serialization.Metadata;
using System.Text.Json.Serialization;
using Meio.Application.Dtos.Simulacoes;
using Meio.Application.Servicos.Regras;
using Meio.Domain.Regras;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.OpenApi;

namespace Meio.Api.Configuracoes;

internal static class ContratoSimulacoes
{
    private static readonly Dictionary<Type, string> NomesPublicadosDosEsquemas = new()
    {
        [typeof(SimulacaoDeclaracaoAnual)] = "AnnualDeclarationPreview",
        [typeof(RequisicaoSimulacaoDeclaracaoAnual)] = "AnnualDeclarationPreviewRequest",
        [typeof(SimulacaoDas)] = "DasPreview",
        [typeof(RequisicaoSimulacaoDas)] = "DasPreviewRequest",
        [typeof(SituacaoDas)] = "DasStatus",
        [typeof(PendenciaElegibilidade)] = "EligibilityIssue",
        [typeof(SimulacaoElegibilidade)] = "EligibilityPreview",
        [typeof(RequisicaoSimulacaoElegibilidade)] = "EligibilityPreviewRequest",
        [typeof(SimulacaoAgendamentoNota)] = "InvoiceSchedulePreview",
        [typeof(SituacaoAgendamentoNota)] = "InvoiceScheduleStatus",
        [typeof(FaixaFaturamento)] = "RevenueBand",
        [typeof(SimulacaoFaturamento)] = "RevenuePreview",
        [typeof(RequisicaoSimulacaoFaturamento)] = "RevenuePreviewRequest",
        [typeof(RequisicaoSimulacaoAgendamento)] = "SchedulePreviewRequest",
        [typeof(AcessoAssinatura)] = "SubscriptionAccess",
        [typeof(SituacaoPagamentoAssinatura)] = "SubscriptionPaymentStatus",
        [typeof(SimulacaoAssinatura)] = "SubscriptionPreview",
        [typeof(RequisicaoSimulacaoAssinatura)] = "SubscriptionPreviewRequest"
    };

    public static string? ObterNomeDoEsquema(JsonTypeInfo tipoJson)
    {
        var tipo = Nullable.GetUnderlyingType(tipoJson.Type) ?? tipoJson.Type;

        return NomesPublicadosDosEsquemas.TryGetValue(tipo, out var nomePublicado)
            ? nomePublicado
            : OpenApiOptions.CreateDefaultSchemaReferenceId(tipoJson);
    }

    public static void PreservarNomesDosCamposNosErros(ProblemDetailsContext contexto)
    {
        if (contexto.ProblemDetails is not HttpValidationProblemDetails problema)
        {
            return;
        }

        var tipoRequisicao = contexto.HttpContext.GetEndpoint()?.Metadata.GetMetadata<IAcceptsMetadata>()?.RequestType;
        if (tipoRequisicao is null || !NomesPublicadosDosEsquemas.ContainsKey(tipoRequisicao))
        {
            return;
        }

        problema.Errors = problema.Errors.ToDictionary(
            erro => ObterNomePublicadoDoCampo(tipoRequisicao, erro.Key),
            erro => erro.Value);
    }

    private static string ObterNomePublicadoDoCampo(Type tipoRequisicao, string campo)
    {
        var nomeJson = tipoRequisicao.GetProperty(campo)?.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name;

        // O contrato original de validação usava PascalCase nas chaves de erro.
        return nomeJson is { Length: > 0 }
            ? char.ToUpperInvariant(nomeJson[0]) + nomeJson[1..]
            : campo;
    }
}
