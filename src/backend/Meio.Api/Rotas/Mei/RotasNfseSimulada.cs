using System.Security.Claims;
using Meio.Api.Middleware;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Fiscal;

namespace Meio.Api.Rotas.Mei;

internal static class RotasNfseSimulada
{
    public static bool Habilitada(IHostEnvironment ambiente, IConfiguration configuracao) =>
        ambiente.IsDevelopment() && configuracao.GetValue<bool>("Nfse:Simulacao:Habilitada");

    public static void MapearNfseSimulada(this WebApplication aplicacao)
    {
        var grupo = aplicacao.MapGroup("/api/mei/empresas/{empresaId:guid}/nfse-simulada")
            .RequireAuthorization(AutenticacaoMeio.PoliticaTitular)
            .AddEndpointFilter<FiltroEmpresaMei>()
            .AddEndpointFilter<FiltroAtivacaoMei>()
            .WithTags("NFS-e simulada");

        grupo.MapPost("/pedidos/{id:guid}/confirmar", (
            Guid empresaId, Guid id, ClaimsPrincipal usuario, ServicoNfseSimulada servico, CancellationToken ct) =>
            servico.ConfirmarNotaAsync(empresaId, IdUsuario(usuario), id, ct))
            .WithSummary("Confirma o envio de uma nota à SEFIN simulada.")
            .Produces<PedidoSimuladoRecebido>(202).Produces(404).ProducesProblem(409);
        grupo.MapPatch("/pedidos/{id:guid}/prestacao", (
            Guid empresaId, Guid id, CorrigirPrestacaoSimulada dados, ClaimsPrincipal usuario,
            ServicoNfseSimulada servico, CancellationToken ct) =>
            servico.CorrigirPrestacaoAsync(empresaId, IdUsuario(usuario), id, dados.DataPrestacao, ct))
            .WithSummary("Salva a data corrigida de uma ocorrência simulada.")
            .Produces(204).ProducesProblem(400).Produces(404).ProducesProblem(409);

        grupo.MapPost("/pedidos/{id:guid}/cancelamento", (
            Guid empresaId, Guid id, CancelarNotaSimulada dados, ClaimsPrincipal usuario,
            ServicoNfseSimulada servico, CancellationToken ct) =>
            servico.CancelarNotaAsync(empresaId, IdUsuario(usuario), id, dados.Motivo, ct))
            .WithSummary("Cancela a nota simulada e estorna a receita no mês em que ela entrou.")
            .Produces(204).ProducesProblem(400).Produces(404).ProducesProblem(409);

        grupo.MapPost("/agendamentos/{id:guid}", (
            Guid empresaId, Guid id, DadosAgendaSimulada dados, ClaimsPrincipal usuario,
            ServicoNfseSimulada servico, CancellationToken ct) =>
            servico.GravarAgendaAsync(empresaId, IdUsuario(usuario), id, dados, false, ct))
            .WithSummary("Registra um agendamento autorizado para emissão simulada.")
            .Produces(201).ProducesProblem(400).ProducesProblem(404).ProducesProblem(409);
        grupo.MapPatch("/agendamentos/{id:guid}", (
            Guid empresaId, Guid id, DadosAgendaSimulada dados, ClaimsPrincipal usuario,
            ServicoNfseSimulada servico, CancellationToken ct) =>
            servico.GravarAgendaAsync(empresaId, IdUsuario(usuario), id, dados, true, ct))
            .WithSummary("Edita o agendamento simulado e registra se é necessária uma nova autorização.")
            .Produces(200).ProducesProblem(400).ProducesProblem(404).ProducesProblem(409);
        grupo.MapPost("/agendamentos/{id:guid}/autorizar", (
            Guid empresaId, Guid id, AutorizarAgendaSimulada dados, ClaimsPrincipal usuario,
            ServicoNfseSimulada servico, CancellationToken ct) =>
            servico.ReautorizarAsync(empresaId, IdUsuario(usuario), id, dados.Revisao, ct))
            .WithSummary("Autoriza os próximos envios do agendamento simulado após uma alteração.")
            .Produces(204).Produces(404).ProducesProblem(409);
        grupo.MapPost("/agendamentos/{id:guid}/simular", (
            Guid empresaId, Guid id, ServicoNfseSimulada servico, CancellationToken ct) =>
            servico.SimularProximaAsync(empresaId, id, ct))
            .WithSummary("Simula a ocorrência programada sem esperar o dia de envio.")
            .Produces<PedidoSimuladoRecebido>(202).Produces(404).ProducesProblem(409);
    }

    private static Guid IdUsuario(ClaimsPrincipal usuario) =>
        Guid.Parse(usuario.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private sealed record CorrigirPrestacaoSimulada(DateOnly DataPrestacao);

    private sealed record AutorizarAgendaSimulada(Guid Revisao);

    private sealed record CancelarNotaSimulada(string? Motivo);
}
