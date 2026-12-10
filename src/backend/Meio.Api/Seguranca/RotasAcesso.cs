using System.Net;
using AutoMapper;
using Meio.Application.Persistencia;
using Meio.Domain.Entidade;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace Meio.Api.Seguranca;

internal static class RotasAcesso
{
    public static void MapearAcesso(this WebApplication aplicacao)
    {
        aplicacao.MapGet("/acesso", ExibirAcesso)
            .AllowAnonymous()
            .ExcludeFromDescription();

        aplicacao.MapGet("/acesso/entrar", (TimeProvider relogio) => TypedResults.Challenge(
            AutenticacaoMeio.IniciarFluxo(relogio), [OpenIdConnectDefaults.AuthenticationScheme]))
            .AllowAnonymous()
            .ExcludeFromDescription();

        var grupo = aplicacao.MapGroup("/api/acesso").WithTags("Acesso");

        grupo.MapGet("/conta", ConsultarConta)
            .RequireAuthorization(AutenticacaoMeio.PoliticaSessao)
            .WithSummary("Consulta a conta autenticada.")
            .Produces<ContaAcessoDto>();

        grupo.MapGet("/csrf", (HttpContext contexto, IAntiforgery antifalsificacao) =>
        {
            contexto.Response.Headers.CacheControl = "no-store";
            return TypedResults.Ok(new ProtecaoCsrfDto(antifalsificacao.GetAndStoreTokens(contexto).RequestToken!));
        }).RequireAuthorization(AutenticacaoMeio.PoliticaSessao)
            .WithSummary("Prepara a proteção das requisições de escrita.");

        grupo.MapPost("/termos", AceitarTermosAsync)
            .RequireAuthorization(AutenticacaoMeio.PoliticaSessao)
            .WithSummary("Registra o aceite dos termos vigentes.")
            .Accepts<IFormCollection>("application/x-www-form-urlencoded")
            .Produces(StatusCodes.Status303SeeOther)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        grupo.MapPost("/sair", EncerrarAsync)
            .RequireAuthorization(AutenticacaoMeio.PoliticaSaida)
            .WithSummary("Encerra todas as sessões abertas no Meio.")
            .Produces(StatusCodes.Status303SeeOther)
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static IResult ConsultarConta(HttpContext contexto, IMapper mapeador)
    {
        contexto.Response.Headers.CacheControl = "no-store";
        return TypedResults.Ok(mapeador.Map<ContaAcessoDto>(ObterUsuario(contexto)));
    }

    private static async Task<IResult> AceitarTermosAsync(
        HttpContext contexto, IConfiguration configuracao, IRepositorioAcesso acesso, TimeProvider relogio,
        CancellationToken cancelamento)
    {
        if (contexto.Request.ContentType is not { } tipo
            || !Microsoft.Net.Http.Headers.MediaTypeHeaderValue.TryParse(tipo, out var formato)
            || !formato.MediaType.Equals("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase))
        {
            return TypedResults.Problem("Envie o aceite em um formulário.", statusCode: 400);
        }

        IFormCollection formulario;
        try
        {
            formulario = await contexto.Request.ReadFormAsync(cancelamento);
        }
        catch (InvalidDataException)
        {
            return TypedResults.Problem("Formulário inválido.", statusCode: 400);
        }

        var versao = configuracao["Cadastro:VersaoTermos"]!;
        if (formulario["versao"] != versao || formulario["aceitou"] != "sim")
        {
            return TypedResults.Problem("Aceite a versão vigente dos termos.", statusCode: 400);
        }

        var aceito = await acesso.AceitarTermosAsync(
            ObterUsuario(contexto).Id, versao, relogio.GetUtcNow(), contexto.TraceIdentifier, cancelamento);
        return aceito ? RedirecionarAcesso(contexto) : TypedResults.Unauthorized();
    }

    private static async Task<IResult> EncerrarAsync(
        HttpContext contexto, IRepositorioAcesso acesso, TimeProvider relogio, CancellationToken cancelamento)
    {
        await acesso.EncerrarTodasAsync(
            ObterUsuario(contexto).Id, relogio.GetUtcNow(), contexto.TraceIdentifier, cancelamento);
        contexto.Response.Cookies.Delete(AutenticacaoMeio.CookieSessao, AutenticacaoMeio.OpcoesCookie());
        return RedirecionarAcesso(contexto);
    }

    private static IResult ExibirAcesso(
        HttpContext contexto, IAntiforgery antifalsificacao, IConfiguration configuracao)
    {
        contexto.Response.Headers.CacheControl = "no-store";
        contexto.Response.Headers.ContentSecurityPolicy = "default-src 'none'; form-action 'self'; frame-ancestors 'none'; base-uri 'none'";
        var usuario = contexto.Items[typeof(Usuario)] as Usuario;
        var conteudo = usuario is null
            ? """
              <p>Entre com sua conta para acessar o Meio.</p>
              <a href="/acesso/entrar">Entrar</a>
              """
            : ExibirConta(contexto, usuario, antifalsificacao, configuracao);
        var aviso = contexto.Request.Query.ContainsKey("falha")
            ? "<p>Não foi possível concluir a entrada. Confira sua conta e tente novamente.</p>"
            : "";

        return TypedResults.Content($"""
            <!DOCTYPE html>
            <html lang="pt-BR">
                <head>
                    <meta charset="utf-8">
                    <meta name="viewport" content="width=device-width, initial-scale=1">
                    <title>Acesso ao Meio</title>
                </head>
                <body><main><h1>Acesso ao Meio</h1>{aviso}{conteudo}</main></body>
            </html>
            """, "text/html; charset=utf-8");
    }

    private static string ExibirConta(
        HttpContext contexto, Usuario usuario, IAntiforgery antifalsificacao, IConfiguration configuracao)
    {
        var tokens = antifalsificacao.GetAndStoreTokens(contexto);
        var protecao = $"""
            <input type="hidden" name="{WebUtility.HtmlEncode(tokens.FormFieldName)}"
                value="{WebUtility.HtmlEncode(tokens.RequestToken)}">
            """;
        var versao = configuracao["Cadastro:VersaoTermos"];
        var enderecoTermos = configuracao["Cadastro:EnderecoTermos"];
        var termos = usuario.VersaoTermos == versao ? "" : Uri.TryCreate(
            enderecoTermos, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            ? $"""
               <form action="/api/acesso/termos" method="post">
                   {protecao}
                   <input type="hidden" name="versao" value="{WebUtility.HtmlEncode(versao)}">
                   <label><input type="checkbox" name="aceitou" value="sim" required>
                       Aceito os <a href="{WebUtility.HtmlEncode(enderecoTermos)}">termos de uso</a>
                   </label>
                   <button type="submit">Confirmar</button>
               </form>
               """
            : "<p>Os termos de uso estão indisponíveis.</p>";

        return $"""
            <p>{WebUtility.HtmlEncode(usuario.Nome)}</p>
            {termos}
            <form action="/api/acesso/sair" method="post">
                {protecao}
                <button type="submit">Sair de todos os dispositivos</button>
            </form>
            """;
    }

    private static Usuario ObterUsuario(HttpContext contexto) => (Usuario)contexto.Items[typeof(Usuario)]!;

    private static IResult RedirecionarAcesso(HttpContext contexto)
    {
        contexto.Response.Headers.Location = "/acesso";
        return TypedResults.StatusCode(StatusCodes.Status303SeeOther);
    }
}

/// <summary>Dados da conta autenticada.</summary>
internal sealed record ContaAcessoDto(Guid Id, string Nome, string Email);

/// <summary>Token a enviar no cabeçalho X-CSRF-TOKEN em requisições de escrita.</summary>
internal sealed record ProtecaoCsrfDto(string Token);
