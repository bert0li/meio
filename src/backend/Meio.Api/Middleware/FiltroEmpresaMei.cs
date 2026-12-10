using System.Security.Claims;
using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;

namespace Meio.Api.Middleware;

internal sealed class FiltroEmpresaMei(IRepositorioCadastro cadastro) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext contexto, EndpointFilterDelegate proximo)
    {
        var http = contexto.HttpContext;
        if (!Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId)
            || !Guid.TryParse(http.Request.RouteValues["empresaId"]?.ToString(), out var empresaId))
        {
            return TypedResults.NotFound();
        }

        return await cadastro.TemAcessoAsync(usuarioId, empresaId, RegimeFiscal.Mei, http.RequestAborted)
            ? await proximo(contexto)
            : TypedResults.NotFound();
    }
}
