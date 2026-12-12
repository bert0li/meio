using System.Net;

namespace Meio.Api.Ajuda;

internal static class AjudaPublica
{
    public const string Script = """<script type="module" src="/_content/Meio.Web/js/ajuda-publica.js"></script>""";

    public static string Exibir(string tela) => $"""
        <details class="ajuda-expansivel" data-ajuda-publica="{WebUtility.HtmlEncode(tela)}">
            <summary>Ajuda desta tela</summary>
            <div data-conteudo-ajuda aria-live="polite"></div>
        </details>
        """;
}
