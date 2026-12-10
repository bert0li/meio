using Meio.Api.Servicos.Entrada;

namespace Meio.Api.Middleware;

internal sealed class FiltroAtivacaoMei(ServicoAtivacaoMei ativacao) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext contexto, EndpointFilterDelegate proximo)
    {
        var http = contexto.HttpContext;
        if (!Guid.TryParse(http.Request.RouteValues["empresaId"]?.ToString(), out var empresaId)
            || !await ativacao.AcessoAtivoAsync(empresaId, http.RequestAborted))
        {
            return TypedResults.Problem("Ative o acesso da empresa por convite ou assinatura.", statusCode: 403);
        }

        return await proximo(contexto);
    }
}
