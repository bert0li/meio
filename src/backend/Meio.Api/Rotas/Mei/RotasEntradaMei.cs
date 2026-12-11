using System.Security.Claims;
using System.Text.Json;
using Meio.Api.Middleware;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Entrada;
using Meio.Application.Dtos.Mei;
using Meio.Domain.Entidade;

namespace Meio.Api.Rotas.Mei;

internal static class RotasEntradaMei
{
    public static void MapearEntradaMei(this WebApplication aplicacao)
    {
        var titular = aplicacao.MapGroup("/api/mei/solicitacao")
            .RequireAuthorization(AutenticacaoMeio.PoliticaTitular).WithTags("Cadastro MEI");
        titular.MapGet("", ConsultarAsync).WithSummary("Consulta a solicitação do titular.");
        titular.MapPost("", EnviarAsync).WithSummary("Envia ou corrige uma solicitação de empresa.");

        var operacao = aplicacao.MapGroup("/api/operacao/mei/solicitacoes")
            .RequireAuthorization(AutenticacaoMeio.PoliticaOperacao).WithTags("Operação MEI");
        operacao.MapGet("", ListarAsync).WithSummary("Lista solicitações para análise.");
        operacao.MapPatch("/{id:guid}", DecidirAsync).WithSummary("Registra a decisão do operador.");

        var empresa = aplicacao.MapGroup("/api/mei/empresas/{empresaId:guid}/ativacao")
            .RequireAuthorization(AutenticacaoMeio.PoliticaTitular)
            .AddEndpointFilter<FiltroEmpresaMei>().WithTags("Ativação MEI");
        empresa.MapGet("", ConsultarAtivacaoAsync).WithSummary("Consulta a situação de acesso e o checkout.");
        empresa.MapPost("/checkout", IniciarCheckoutAsync).WithSummary("Abre ou retoma o checkout mensal.");

        aplicacao.MapPost("/api/integracoes/asaas/eventos", ReceberAsaasAsync)
            .AllowAnonymous().ExcludeFromDescription();
    }

    private static async Task<IResult> ConsultarAsync(
        ClaimsPrincipal usuario, ServicoSolicitacaoMei servico, CancellationToken cancelamento)
    {
        var pedido = await servico.ConsultarAsync(ObterUsuario(usuario), cancelamento);
        return pedido is null ? TypedResults.NoContent() : TypedResults.Ok(pedido);
    }

    private static Task<IResult> EnviarAsync(
        ClaimsPrincipal usuario, PedidoCadastroMei pedido, ServicoSolicitacaoMei servico,
        CancellationToken cancelamento)
    {
        return servico.EnviarAsync(ObterUsuario(usuario), pedido, cancelamento);
    }

    private static async Task<IResult> ListarAsync(
        ServicoSolicitacaoMei servico, CancellationToken cancelamento, int pagina = 1,
        SituacaoSolicitacaoEmpresa? situacao = null)
    {
        if (pagina is < 1 or > 10000)
        {
            return TypedResults.Problem("Informe uma página válida.", statusCode: 400);
        }

        return TypedResults.Ok(await servico.ListarAsync(pagina, situacao, cancelamento));
    }

    private static Task<IResult> DecidirAsync(
        Guid id, ClaimsPrincipal operador, DecisaoCadastroMei decisao, ServicoSolicitacaoMei servico,
        CancellationToken cancelamento)
    {
        return servico.DecidirAsync(ObterUsuario(operador), id, decisao, cancelamento);
    }

    private static async Task<IResult> ConsultarAtivacaoAsync(
        Guid empresaId, ServicoAtivacaoMei servico, CancellationToken cancelamento)
    {
        return TypedResults.Ok(await servico.ConsultarAsync(empresaId, cancelamento));
    }

    private static Task<IResult> IniciarCheckoutAsync(
        Guid empresaId, ServicoAtivacaoMei servico, CancellationToken cancelamento)
    {
        return servico.IniciarAsync(empresaId, cancelamento);
    }

    private static async Task<IResult> ReceberAsaasAsync(
        HttpRequest requisicao, ServicoAtivacaoMei servico, CancellationToken cancelamento)
    {
        var token = requisicao.Headers["asaas-access-token"];
        if (token.Count != 1 || !servico.AutenticarWebhook(token.ToString()))
        {
            return TypedResults.Unauthorized();
        }

        if (!requisicao.HasJsonContentType())
        {
            return TypedResults.StatusCode(StatusCodes.Status415UnsupportedMediaType);
        }

        try
        {
            var aviso = await requisicao.ReadFromJsonAsync<NotificacaoAsaas>(cancelamento);
            return aviso is null ? TypedResults.BadRequest() : await servico.ReceberAsync(aviso, cancelamento);
        }
        catch (JsonException)
        {
            return TypedResults.BadRequest();
        }
    }

    private static Guid ObterUsuario(ClaimsPrincipal usuario)
    {
        return Guid.Parse(usuario.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
