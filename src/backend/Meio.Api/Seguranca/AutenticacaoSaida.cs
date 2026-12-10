using System.Security.Claims;
using System.Text.Encodings.Web;
using Meio.Application.Persistencia;
using Meio.Domain.Entidade;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Meio.Api.Seguranca;

internal sealed class AutenticacaoSaida(
    IOptionsMonitor<AuthenticationSchemeOptions> opcoes,
    ILoggerFactory registros,
    UrlEncoder codificador,
    IRepositorioAcesso acesso,
    IRepositorioCadastro cadastro,
    ServicoSessao servico,
    TimeProvider relogio) : AuthenticationHandler<AuthenticationSchemeOptions>(opcoes, registros, codificador)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Guid.TryParseExact(Request.Cookies[AutenticacaoMeio.CookieSessao], "N", out var id))
        {
            return AuthenticateResult.NoResult();
        }

        var sessao = await acesso.BuscarSessaoAsync(id, Context.RequestAborted);
        if (sessao is null || !servico.Ativa(sessao, relogio.GetUtcNow()))
        {
            return AuthenticateResult.NoResult();
        }

        var usuario = await cadastro.BuscarUsuarioAsync(sessao.UsuarioId, Context.RequestAborted);
        if (usuario is null)
        {
            return AuthenticateResult.NoResult();
        }

        Context.Items[typeof(Usuario)] = usuario;
        var identidade = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString())], Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidade), Scheme.Name));
    }
}
