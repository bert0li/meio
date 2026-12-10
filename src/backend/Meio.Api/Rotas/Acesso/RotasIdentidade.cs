using System.Net;
using Meio.Api.Servicos.Acesso;
using Microsoft.AspNetCore.Antiforgery;

namespace Meio.Api.Rotas.Acesso;

internal static class RotasIdentidade
{
    private const string Cadastro = "/identidade/cadastrar";
    private const string Recuperacao = "/identidade/recuperar";
    private const string Redefinicao = "/identidade/redefinir";
    private const string Confirmacao = "/identidade/confirmar";

    public static void MapearIdentidade(this WebApplication aplicacao)
    {
        var grupo = aplicacao.MapGroup("/identidade").AllowAnonymous().ExcludeFromDescription();
        grupo.MapGet("/entrar", () => TypedResults.LocalRedirect("/acesso"));
        grupo.MapGet("/cadastrar", (HttpContext contexto, IAntiforgery protecao) =>
            Formulario(contexto, protecao, "Criar conta", Cadastro, nome: true, email: true, senhaNova: true));
        grupo.MapPost("/cadastrar", CadastrarAsync);
        grupo.MapGet("/recuperar", (HttpContext contexto, IAntiforgery protecao) =>
            Formulario(contexto, protecao, "Recuperar senha", Recuperacao, email: true));
        grupo.MapPost("/recuperar", SolicitarRecuperacaoAsync);
        grupo.MapGet("/confirmar", (HttpContext contexto, IAntiforgery protecao, string id, string codigo) =>
            Formulario(contexto, protecao, "Confirmar e-mail", Confirmacao, ocultos: Credencial(id, codigo)));
        grupo.MapPost("/confirmar", ConfirmarAsync);
        grupo.MapGet("/redefinir", (HttpContext contexto, IAntiforgery protecao, string id, string codigo) =>
            Formulario(contexto, protecao, "Definir nova senha", Redefinicao, senhaNova: true,
                ocultos: Credencial(id, codigo)));
        grupo.MapPost("/redefinir", RedefinirAsync);
        if (aplicacao.Environment.IsDevelopment())
        {
            aplicacao.MapGet("/acesso/termos-de-teste", () =>
                TypedResults.Text("Termos fictícios para testes locais do Meio. Use apenas dados de teste."))
                .AllowAnonymous().ExcludeFromDescription();
        }
    }

    private static async Task<IResult> CadastrarAsync(
        HttpContext contexto, IAntiforgery protecao, ServicoContas contas, CancellationToken cancelamento)
    {
        var formulario = await LerFormularioAsync(contexto, protecao, cancelamento);
        if (formulario is null)
        {
            return TypedResults.BadRequest();
        }

        var cadastrado = await contas.CadastrarAsync(formulario["nome"].ToString().Trim(),
            formulario["email"].ToString().Trim(), formulario["senha"].ToString(), cancelamento);
        return Mensagem(cadastrado
            ? "Se o cadastro puder ser concluído, você receberá um e-mail de confirmação."
            : "Confira os dados e use ao menos 12 caracteres, com maiúscula, minúscula, número e símbolo.");
    }

    private static async Task<IResult> SolicitarRecuperacaoAsync(
        HttpContext contexto, IAntiforgery protecao, ServicoContas contas, CancellationToken cancelamento)
    {
        var formulario = await LerFormularioAsync(contexto, protecao, cancelamento);
        if (formulario is null)
        {
            return TypedResults.BadRequest();
        }

        await contas.SolicitarRecuperacaoAsync(formulario["email"].ToString().Trim(), cancelamento);
        return Mensagem("Se houver uma conta apta, você receberá as instruções por e-mail.");
    }

    private static async Task<IResult> ConfirmarAsync(
        HttpContext contexto, IAntiforgery protecao, ServicoContas contas, CancellationToken cancelamento)
    {
        var formulario = await LerFormularioAsync(contexto, protecao, cancelamento);
        if (formulario is null || !Guid.TryParse(formulario["id"], out var id))
        {
            return TypedResults.BadRequest();
        }

        var confirmado = await contas.ConfirmarAsync(id, formulario["codigo"].ToString(), cancelamento);
        return Mensagem(confirmado ? "E-mail confirmado." : "O código é inválido ou expirou.");
    }

    private static async Task<IResult> RedefinirAsync(HttpContext contexto, IAntiforgery protecao, ServicoContas contas,
        CancellationToken cancelamento)
    {
        var formulario = await LerFormularioAsync(contexto, protecao, cancelamento);
        if (formulario is null || !Guid.TryParse(formulario["id"], out var id))
        {
            return TypedResults.BadRequest();
        }

        if (!await contas.RedefinirAsync(id, formulario["codigo"].ToString(), formulario["senha"].ToString(), cancelamento))
        {
            return Mensagem("O código expirou ou a senha não atende aos critérios.");
        }

        return Mensagem("Senha redefinida. Entre novamente.");
    }

    private static async Task<IFormCollection?> LerFormularioAsync(
        HttpContext contexto, IAntiforgery protecao, CancellationToken cancelamento)
    {
        if (contexto.Request.ContentType is not { } tipo
            || !Microsoft.Net.Http.Headers.MediaTypeHeaderValue.TryParse(tipo, out var formato)
            || !formato.MediaType.Equals("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            await protecao.ValidateRequestAsync(contexto);
            return await contexto.Request.ReadFormAsync(cancelamento);
        }
        catch (Exception excecao) when (excecao is AntiforgeryValidationException or InvalidDataException)
        {
            return null;
        }
    }

    private static IResult Formulario(
        HttpContext contexto, IAntiforgery protecao, string titulo, string rota, bool nome = false,
        bool email = false, bool senhaNova = false, string ocultos = "")
    {
        contexto.Response.Headers.CacheControl = "no-store";
        contexto.Response.Headers.ContentSecurityPolicy =
            "default-src 'none'; form-action 'self'; frame-ancestors 'none'; base-uri 'none'";
        var token = protecao.GetAndStoreTokens(contexto);
        var csrf = Oculto(token.FormFieldName, token.RequestToken!);
        var campoNome = nome ? """<p><label>Nome <input name="nome" maxlength="150" required></label></p>""" : "";
        var campoEmail = email
            ? """<p><label>E-mail <input type="email" autocomplete="username" name="email" maxlength="254" required></label></p>"""
            : "";
        var campoSenha = senhaNova
            ? $"""<p><label>Senha <input type="password" autocomplete="new-password" name="senha" maxlength="128" required></label></p>"""
            : "";
        return Pagina(titulo, $"""
            <form action="{rota}" method="post">
                {csrf}{ocultos}{campoNome}{campoEmail}{campoSenha}
                <button type="submit">{titulo}</button>
            </form>
            <p><a href="/identidade/cadastrar">Criar conta</a> ·
            <a href="/identidade/recuperar">Esqueci a senha</a> · <a href="/acesso">Voltar</a></p>
            """);
    }

    private static IResult Mensagem(string mensagem) => Pagina("Acesso ao Meio",
        $"""<p>{WebUtility.HtmlEncode(mensagem)}</p><a href="/acesso/entrar">Entrar no Meio</a>""");

    private static IResult Pagina(string titulo, string conteudo) => TypedResults.Content($"""
        <!doctype html>
        <html lang="pt-BR">
        <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
        <title>{titulo} · Meio</title></head>
        <body><main><h1>{titulo}</h1>{conteudo}</main></body>
        </html>
        """, "text/html; charset=utf-8");

    private static string Credencial(string id, string codigo) => Oculto("id", id) + Oculto("codigo", codigo);

    private static string Oculto(string nome, string valor) =>
        $"""<input type="hidden" name="{WebUtility.HtmlEncode(nome)}" value="{WebUtility.HtmlEncode(valor)}">""";
}
