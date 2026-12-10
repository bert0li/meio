using System.Net;

namespace Meio.Api.Documentacao;

internal static class SwaggerMeio
{
    private const string PoliticaConteudo = "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; "
        + "img-src 'self' data:; connect-src 'self'; form-action 'none'; frame-ancestors 'none'; base-uri 'none'";

    public static void MapearSwagger(this WebApplication aplicacao, bool acessoHabilitado)
    {
        aplicacao.MapGet("/", () => TypedResults.LocalRedirect("/swagger/index.html"))
            .AllowAnonymous()
            .ExcludeFromDescription();

        var swagger = aplicacao.MapGroup("/swagger").AllowAnonymous().ExcludeFromDescription();
        swagger.MapGet("", () => TypedResults.LocalRedirect("/swagger/index.html"));
        swagger.MapGet("/index.html", () => ExibirPagina(acessoHabilitado));
        MapearRecurso(swagger, "swagger-ui.css", "text/css; charset=utf-8");
        MapearRecurso(swagger, "swagger-ui-bundle.js", "text/javascript; charset=utf-8");
        MapearRecurso(swagger, "inicializar.js", "text/javascript; charset=utf-8");
        MapearRecurso(swagger, "meio.css", "text/css; charset=utf-8");
    }

    public static async Task ProtegerAsync(HttpContext contexto, RequestDelegate proximo)
    {
        var caminho = contexto.Request.Path;
        var desenvolvimento = contexto.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
        if (caminho.StartsWithSegments("/swagger") || caminho.StartsWithSegments("/openapi")
            || desenvolvimento && caminho == "/")
        {
            if (!desenvolvimento || !EhAcessoLocal(contexto))
            {
                contexto.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            contexto.Response.Headers.CacheControl = "no-store";
            contexto.Response.Headers.ContentSecurityPolicy = PoliticaConteudo;
            contexto.Response.Headers.XContentTypeOptions = "nosniff";
            contexto.Response.Headers["Referrer-Policy"] = "no-referrer";
        }

        await proximo(contexto);
    }

    private static bool EhAcessoLocal(HttpContext contexto)
    {
        var origem = contexto.Connection.RemoteIpAddress;
        if (origem?.IsIPv4MappedToIPv6 == true)
        {
            origem = origem.MapToIPv4();
        }

        var host = contexto.Request.Host.Host.Trim('[', ']');
        var hostLocal = string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
            || IPAddress.TryParse(host, out var endereco) && IPAddress.IsLoopback(endereco);
        return contexto.Request.IsHttps && origem is not null && IPAddress.IsLoopback(origem) && hostLocal;
    }

    private static void MapearRecurso(RouteGroupBuilder swagger, string nome, string tipo)
    {
        swagger.MapGet("/" + nome, () => TypedResults.Stream(
            typeof(SwaggerMeio).Assembly.GetManifestResourceStream("Meio.Swagger." + nome)
                ?? throw new InvalidOperationException("Recurso Swagger indisponível."),
            tipo));
    }

    private static IResult ExibirPagina(bool acessoHabilitado)
    {
        var acesso = acessoHabilitado ? """<a href="/acesso">Entrar no Meio</a>""" : "";
        var sessao = acessoHabilitado ? """<script src="/acesso/sessao.js" defer></script>""" : "";
        return TypedResults.Content($"""
            <!doctype html>
            <html lang="pt-BR">
                <head>
                    <meta charset="utf-8">
                    <meta name="viewport" content="width=device-width, initial-scale=1">
                    <title>Documentação da API do Meio</title>
                    <link rel="stylesheet" href="/swagger/swagger-ui.css">
                    <link rel="stylesheet" href="/swagger/meio.css">
                    <script src="/swagger/swagger-ui-bundle.js" defer></script>
                    {sessao}
                    <script src="/swagger/inicializar.js" defer></script>
                </head>
                <body>
                    <header class="cabecalho-meio">
                        <span>Meio <span class="separador-meio" aria-hidden="true">/</span> API</span>
                        <nav aria-label="Documentação">
                            {acesso}
                            <a href="/openapi/v1.json">OpenAPI JSON</a>
                        </nav>
                    </header>
                    <main id="swagger-ui"></main>
                </body>
            </html>
            """, "text/html; charset=utf-8");
    }
}
