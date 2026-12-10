using Meio.Application.Dtos.Simulacoes;
using Meio.Application.Servicos.Regras;
using Meio.Domain.Regras;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Meio.Api.Rotas.Simulacoes;

internal static class RotasSimulacaoRegras
{
    public static void MapearSimulacoesDeRegras(this WebApplication aplicacao)
    {
        var grupo = aplicacao.MapGroup("/api/development/rule-previews")
            .WithTags("Revisão de regras")
            .AllowAnonymous();

        grupo.MapPost("/eligibility", SimularElegibilidade)
            .WithName("PreviewEligibility")
            .WithSummary("Simula a triagem de uma empresa com dados fictícios.")
            .ProducesValidationProblem();

        grupo.MapPost("/revenue", SimularFaturamento)
            .WithName("PreviewRevenue")
            .WithSummary("Simula o cálculo do faturamento em relação ao limite anual.")
            .ProducesValidationProblem();

        grupo.MapPost("/das", SimularDas)
            .WithName("PreviewDas")
            .WithSummary("Simula o acompanhamento de uma competência do DAS.")
            .ProducesValidationProblem();

        grupo.MapPost("/recurring-invoice", SimularAgendamento)
            .WithName("PreviewRecurringInvoice")
            .WithSummary("Simula uma ocorrência mensal de emissão de nota.")
            .ProducesValidationProblem();

        grupo.MapPost("/annual-declaration", SimularDeclaracaoAnual)
            .WithName("PreviewAnnualDeclaration")
            .WithSummary("Simula o prazo normal da declaração anual.")
            .ProducesValidationProblem();

        grupo.MapPost("/subscription", SimularAssinatura)
            .WithName("PreviewSubscription")
            .WithSummary("Simula as condições de acesso e os avisos da assinatura.")
            .ProducesValidationProblem();
    }

    private static Ok<SimulacaoElegibilidade> SimularElegibilidade(
        RequisicaoSimulacaoElegibilidade requisicao,
        SimuladorRegrasFiscais simulador)
    {
        var dadosEmpresa = new DadosEmpresa(
            requisicao.DataAvaliacao,
            requisicao.DataAbertura,
            requisicao.CnpjAtivo,
            requisicao.EnquadradaComoMei,
            requisicao.EmpresariaIndividual,
            requisicao.OcupacaoPermitida,
            requisicao.AtendePessoasFisicas,
            requisicao.ParticipaDeOutraEmpresa,
            requisicao.Estabelecimentos,
            requisicao.Empregados,
            requisicao.FaturamentoProjetado);

        return TypedResults.Ok(simulador.AvaliarElegibilidade(dadosEmpresa));
    }

    private static Ok<SimulacaoFaturamento> SimularFaturamento(
        RequisicaoSimulacaoFaturamento requisicao,
        SimuladorRegrasFiscais simulador)
    {
        var resultado = simulador.AvaliarFaturamento(
            requisicao.Ano,
            requisicao.DataAbertura,
            requisicao.FaturamentoAutorizado,
            requisicao.OutroFaturamentoSemSobreposicao,
            requisicao.CoberturaCompleta);

        return TypedResults.Ok(resultado);
    }

    private static Ok<SimulacaoDas> SimularDas(
        RequisicaoSimulacaoDas requisicao,
        SimuladorRegrasFiscais simulador)
    {
        var resultado = simulador.AvaliarDas(
            requisicao.Competencia,
            requisicao.DataAvaliacao,
            requisicao.VencimentoOficial,
            requisicao.DataPagamentoOficial);

        return TypedResults.Ok(resultado);
    }

    private static Ok<SimulacaoAgendamentoNota> SimularAgendamento(
        RequisicaoSimulacaoAgendamento requisicao,
        SimuladorRegrasOperacionais simulador)
    {
        var resultado = simulador.AvaliarAgendamentoNota(
            requisicao.Mes,
            requisicao.DiaDoMes,
            requisicao.DataAvaliacao,
            requisicao.DataPrestacao,
            requisicao.Pausado,
            requisicao.ProcuracaoConfirmada,
            requisicao.ContaPermiteEmissao);

        return TypedResults.Ok(resultado);
    }

    private static Ok<SimulacaoDeclaracaoAnual> SimularDeclaracaoAnual(
        RequisicaoSimulacaoDeclaracaoAnual requisicao,
        SimuladorRegrasFiscais simulador)
    {
        return TypedResults.Ok(simulador.AvaliarDeclaracaoAnual(requisicao.AnoReferencia));
    }

    private static Ok<SimulacaoAssinatura> SimularAssinatura(
        RequisicaoSimulacaoAssinatura requisicao,
        SimuladorRegrasOperacionais simulador)
    {
        var resultado = simulador.AvaliarAssinatura(
            requisicao.ConviteAtivo,
            requisicao.SituacaoPagamento,
            requisicao.DataAvaliacao,
            requisicao.VencimentoEmAberto);

        return TypedResults.Ok(resultado);
    }
}
