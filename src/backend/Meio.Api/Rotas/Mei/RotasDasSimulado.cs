using System.Security.Claims;
using Meio.Api.Middleware;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Fiscal;
using Meio.Application.Dtos.Mei;
using Meio.Application.Interfaces.Persistencia;
using Meio.Application.Servicos.Mei;
using Meio.Domain.Entidade;

namespace Meio.Api.Rotas.Mei;

internal static class RotasDasSimulado
{
    public static bool Habilitada(IHostEnvironment ambiente, IConfiguration configuracao) =>
        ambiente.IsDevelopment() && configuracao.GetValue<bool>("Das:Simulacao:Habilitada");

    public static void MapearDasSimulado(this WebApplication aplicacao)
    {
        var grupo = aplicacao.MapGroup("/api/mei/empresas/{empresaId:guid}/das-simulado")
            .RequireAuthorization(AutenticacaoMeio.PoliticaTitular)
            .AddEndpointFilter<FiltroEmpresaMei>()
            .AddEndpointFilter<FiltroAtivacaoMei>()
            .WithTags("DAS simulado");

        grupo.MapGet("", async (Guid empresaId, int? ano, ServicoDasSimulado servico, CancellationToken ct) =>
            Responder(await servico.ConsultarAnoAsync(empresaId, ano, ct)))
            .WithSummary("Lista as competências e as guias simuladas do ano.")
            .Produces<AnoDasSimuladoDto>().ProducesProblem(400).Produces(404);

        grupo.MapPost("/{mes}/guias", async (
            Guid empresaId, DateOnly mes, RequisicaoGuiaDasSimulada dados, ClaimsPrincipal usuario,
            ServicoDasSimulado servico, CancellationToken ct) =>
            Responder(await servico.EmitirAsync(empresaId, IdUsuario(usuario), mes, dados.GuiaAnteriorId, ct)))
            .WithSummary("Gera ou atualiza uma guia simulada e devolve o estado da competência.")
            .Produces<CompetenciaDasSimuladaDto>().ProducesProblem(400).ProducesProblem(409);

        grupo.MapPost("/{mes}/banco/{guiaId:guid}", async (
            Guid empresaId, DateOnly mes, Guid guiaId, ClaimsPrincipal usuario,
            ServicoDasSimulado servico, CancellationToken ct) =>
            Responder(await servico.SimularBancoAsync(empresaId, IdUsuario(usuario), mes, guiaId, ct)))
            .WithSummary("Simula o recebimento no banco sem confirmar a competência no painel.")
            .Produces<CompetenciaDasSimuladaDto>().ProducesProblem(400).ProducesProblem(409);

        grupo.MapPost("/{mes}/verificacoes-pagamento", async (
            Guid empresaId, DateOnly mes, ClaimsPrincipal usuario, ServicoDasSimulado servico, CancellationToken ct) =>
            Responder(await servico.VerificarAsync(empresaId, IdUsuario(usuario), mes, ct)))
            .WithSummary("Consulta o pagamento fictício e devolve o estado atualizado da competência.")
            .Produces<CompetenciaDasSimuladaDto>().ProducesProblem(400).ProducesProblem(409);

        grupo.MapPost("/{mes}/guias/{guiaId:guid}/conciliacao-pagtoweb", async (
            Guid empresaId, DateOnly mes, Guid guiaId, ClaimsPrincipal usuario,
            ServicoDasSimulado servico, CancellationToken ct) =>
            Responder(await servico.ConciliarPagtowebAsync(empresaId, IdUsuario(usuario), mes, guiaId, ct)))
            .WithSummary("Concilia a guia com o exemplo de pagamento do PAGTOWEB.")
            .Produces<CompetenciaDasSimuladaDto>().ProducesProblem(400).ProducesProblem(409);

        grupo.MapGet("/guias/{guiaId:guid}/arquivo", BaixarGuiaAsync)
            .WithSummary("Baixa o PDF de teste, sem validade fiscal.")
            .Produces(200, contentType: "application/pdf").Produces(404);
    }

    private static async Task<IResult> BaixarGuiaAsync(
        Guid empresaId,
        Guid guiaId,
        IRepositorioDaEmpresa<EventoDasSimulado> repositorio,
        CancellationToken cancelamento)
    {
        var guia = await repositorio.BuscarAsync(empresaId, guiaId, cancelamento);
        if (guia?.Tipo != TipoEventoDasSimulado.GuiaEmitida)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.File(PdfGuiaDasSimulada.Gerar(guia), "application/pdf",
            $"das-simulado-{guia.MesReferencia:yyyy-MM}-{guia.Id:N}.pdf");
    }

    private static IResult Responder<T>(ResultadoOperacao<T> resultado) where T : class =>
        resultado.Valor is { } dados ? TypedResults.Ok(dados) : resultado.Falha switch
        {
            FalhaOperacao.NaoEncontrado => TypedResults.NotFound(),
            FalhaOperacao.Conflito => TypedResults.Problem(resultado.Mensagem, statusCode: 409),
            _ => TypedResults.Problem(resultado.Mensagem, statusCode: 400)
        };

    private static Guid IdUsuario(ClaimsPrincipal usuario) =>
        Guid.Parse(usuario.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
