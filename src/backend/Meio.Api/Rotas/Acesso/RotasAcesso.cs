using System.Net;
using AutoMapper;
using Meio.Api.Ajuda;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Acesso;
using Meio.Application.Dtos.Acesso;
using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Web;

namespace Meio.Api.Rotas.Acesso;

internal static class RotasAcesso
{
    public static void MapearAcesso(this WebApplication aplicacao)
    {
        aplicacao.MapGet("/acesso", ExibirAcesso).AllowAnonymous().ExcludeFromDescription();
        aplicacao.MapGet("/acesso/entrar", () => TypedResults.LocalRedirect("/acesso"))
            .AllowAnonymous().ExcludeFromDescription();
        aplicacao.MapGet("/acesso/{recurso:regex(^(sessao|pagina)[.]js$)}", (string recurso) =>
            TypedResults.Stream(typeof(RotasAcesso).Assembly.GetManifestResourceStream("Meio.Acesso." + recurso)
                ?? throw new InvalidOperationException("Recurso do acesso indisponível."),
                "text/javascript; charset=utf-8"))
            .AllowAnonymous().ExcludeFromDescription();

        var grupo = aplicacao.MapGroup("/api/acesso").WithTags("Acesso");
        grupo.MapPost("/entrar", EntrarAsync).AllowAnonymous()
            .WithSummary("Emite o JWT de acesso e a credencial de renovação.")
            .Produces<TokensAcessoDto>().ProducesValidationProblem().ProducesProblem(401);
        grupo.MapPost("/renovar", RenovarAsync).AllowAnonymous()
            .WithSummary("Consome a credencial de renovação e emite um novo par de tokens.")
            .Produces<TokensAcessoDto>().ProducesValidationProblem().ProducesProblem(401);
        grupo.MapGet("/conta", (HttpContext contexto, IMapper mapeador) =>
            TypedResults.Ok(mapeador.Map<ContaAcessoDto>(ObterUsuario(contexto)) with
            {
                TermosVigentes = AutenticacaoMeio.TemTermosVigentes(contexto.User)
            }))
            .RequireAuthorization(AutenticacaoMeio.PoliticaSessao)
            .WithSummary("Consulta a conta autenticada.");
        grupo.MapPost("/termos", AceitarTermosAsync)
            .RequireAuthorization(AutenticacaoMeio.PoliticaSessao)
            .WithSummary("Registra o aceite dos termos vigentes.")
            .Accepts<IFormCollection>("application/x-www-form-urlencoded")
            .Produces(StatusCodes.Status303SeeOther)
            .ProducesProblem(StatusCodes.Status400BadRequest);
        grupo.MapPost("/alterar-senha", AlterarSenhaAsync)
            .RequireAuthorization(AutenticacaoMeio.PoliticaSessao)
            .WithSummary("Altera a senha da conta e encerra as sessões abertas.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(400);
        grupo.MapPost("/sair", EncerrarAsync)
            .RequireAuthorization(AutenticacaoMeio.PoliticaSessao)
            .WithSummary("Encerra todas as sessões abertas no Meio.")
            .Produces(StatusCodes.Status204NoContent);
    }

    private static async Task<IResult> EntrarAsync(
        DadosEntrada entrada, ServicoSessao sessoes, CancellationToken cancelamento)
    {
        var tokens = await sessoes.EntrarAsync(entrada.Email.Trim(), entrada.Senha, cancelamento);
        return tokens is not null ? TypedResults.Ok(tokens)
            : TypedResults.Problem("E-mail ou senha inválidos, ou conta indisponível.", statusCode: 401);
    }

    private static async Task<IResult> RenovarAsync(
        DadosRenovacao entrada, ServicoSessao sessoes, CancellationToken cancelamento)
    {
        var tokens = await sessoes.RenovarAsync(entrada.RefreshToken, cancelamento);
        return tokens is not null ? TypedResults.Ok(tokens)
            : TypedResults.Problem("A sessão não pode ser renovada.", statusCode: 401);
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
        if (!aceito)
        {
            return TypedResults.Unauthorized();
        }

        contexto.Response.Headers.Location = "/acesso";
        return TypedResults.StatusCode(StatusCodes.Status303SeeOther);
    }

    private static async Task<IResult> AlterarSenhaAsync(
        DadosAlteracaoSenha entrada, HttpContext contexto, ServicoContas contas, CancellationToken cancelamento)
    {
        return await contas.AlterarSenhaAsync(
            ObterUsuario(contexto).Id, entrada.SenhaAtual, entrada.NovaSenha, cancelamento)
            ? TypedResults.NoContent()
            : TypedResults.Problem("Confira a senha atual e os critérios da nova senha.", statusCode: 400);
    }

    private static async Task<IResult> EncerrarAsync(
        HttpContext contexto, IRepositorioAcesso acesso, TimeProvider relogio, CancellationToken cancelamento)
    {
        await acesso.EncerrarTodasAsync(
            ObterUsuario(contexto).Id, relogio.GetUtcNow(), contexto.TraceIdentifier, cancelamento);
        return TypedResults.NoContent();
    }

    private static IResult ExibirAcesso(HttpContext contexto, IConfiguration configuracao)
    {
        contexto.Response.Headers.ContentSecurityPolicy = "default-src 'none'; script-src 'self'; connect-src 'self'; "
            + "style-src 'self'; font-src 'self'; form-action 'none'; frame-ancestors 'none'; base-uri 'none'";
        return TypedResults.Content($"""
            <!doctype html>
            <html lang="pt-BR">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>Acesso ao Meio</title>
                <link rel="stylesheet" href="/_content/Meio.Web/css/meio.css">
                <script src="/_content/Meio.Web/js/tema.js"></script>
                <script src="/acesso/sessao.js" defer></script>
                <script src="/acesso/pagina.js" defer></script>
                {AjudaPublica.Script}
            </head>
            <body class="meio-auth">
                {Icones.BotaoTema("meio-botao-tema meio-tema-flutuante theme-toggle")}
                <main class="auth-card">
                    <a class="marca" href="/" aria-label="Meio — página inicial">
                        <span aria-hidden="true">Mei<span class="marca-selo"></span></span>
                    </a>
                    <h1>Acesso ao Meio</h1>
                    <p id="aviso" role="status"></p>
                    <section id="entrada">
                        {AjudaPublica.Exibir("entrar")}
                        <form id="formulario-entrada" method="post">
                            <p><label>E-mail <input name="email" type="email" autocomplete="username"
                                maxlength="254" required></label></p>
                            <p><label>Senha <input name="senha" type="password" autocomplete="current-password"
                                maxlength="128" required></label></p>
                            <button class="botao" type="submit">Entrar</button>
                        </form>
                        <p><a href="/identidade/cadastrar">Criar conta</a> ·
                        <a href="/identidade/reenviar-confirmacao">Reenviar confirmação</a> ·
                        <a href="/identidade/recuperar">Esqueci a senha</a></p>
                    </section>
                    <section id="conta" hidden>
                        <p id="nome"></p>
                        {AjudaPublica.Exibir("minha-conta")}
                        {ExibirTermos(configuracao)}
                        <p id="atalho-painel" hidden><a class="botao" id="abrir-painel">Abrir painel ↗</a></p>
                        <details>
                            <summary>Alterar senha</summary>
                            <form id="formulario-senha" method="post">
                                <p><label>Senha atual <input name="senhaAtual" type="password"
                                    autocomplete="current-password" maxlength="128" required></label></p>
                                <p><label>Nova senha <input name="novaSenha" type="password"
                                    autocomplete="new-password" minlength="12" maxlength="128" required></label></p>
                                <button class="botao" type="submit">Alterar senha</button>
                            </form>
                        </details>
                        <p><button class="botao botao-contorno" type="button" id="sair">Sair de todos os dispositivos</button></p>
                    </section>
                </main>
            </body>
            </html>
            """, "text/html; charset=utf-8");
    }

    private static string ExibirTermos(IConfiguration configuracao)
    {
        var versao = configuracao["Cadastro:VersaoTermos"];
        var endereco = configuracao["Cadastro:EnderecoTermos"];
        return Uri.TryCreate(endereco, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            ? $"""
               <form id="formulario-termos" method="post">
                   <input type="hidden" name="versao" value="{WebUtility.HtmlEncode(versao)}">
                   <label class="meio-opcao">
                       <input type="checkbox" name="aceitou" value="sim" required>
                       <span>Aceito os <a href="{WebUtility.HtmlEncode(endereco)}">termos de uso</a></span>
                   </label>
                   <button class="botao" type="submit">Confirmar</button>
               </form>
               """
            : "<p>Os termos de uso estão indisponíveis.</p>";
    }

    private static Usuario ObterUsuario(HttpContext contexto) => (Usuario)contexto.Items[typeof(Usuario)]!;
}
