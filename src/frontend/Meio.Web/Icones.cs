using System.Net;
using Microsoft.AspNetCore.Html;

namespace Meio.Web;

/// <summary>
/// Ícones de traço dos painéis, no mesmo desenho do Gentelella (grade 24×24, traço 1,5).
/// Substituem os caracteres Unicode que variavam de tamanho e de fonte entre sistemas.
/// </summary>
public static class Icones
{
    private static readonly Dictionary<string, string> Tracos = new(StringComparer.Ordinal)
    {
        ["painel"] = """<rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="4" rx="1.5"/>"""
            + """<rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="10" width="7" height="11" rx="1.5"/>""",
        ["cadastros"] = """<rect x="4" y="4" width="16" height="16" rx="2"/><path d="M9 9h6M9 13h4"/>""",
        ["empresas"] = """<path d="M4 21V5a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2v16"/><path d="M16 9h2a2 2 0 0 1 2 2v10"/>"""
            + """<path d="M2 21h20M8 7h4M8 11h4M8 15h4"/>""",
        ["fiscal"] = """<path d="M5 21V3h14v18l-3-2-3 2-3-2-3 2-2-2z"/><path d="M9 8h6M9 12h6M9 16h4"/>""",
        ["acompanhamento"] = """<path d="M12 3a6 6 0 0 0-6 6c0 6-3 7-3 7h18s-3-1-3-7a6 6 0 0 0-6-6z"/>"""
            + """<path d="M10.5 21a1.5 1.5 0 0 0 3 0"/>""",
        ["atendimento"] = """<path d="M21 11.5a8.4 8.4 0 0 1-9 8.5 8.4 8.4 0 0 1-3.8-.9L3 21l1.9-5.7A8.4 8.4 0 0 1 12 3h.5"""
            + """a8.5 8.5 0 0 1 8.5 8v.5z"/>""",
        ["administracao"] = """<circle cx="12" cy="12" r="3"/><path d="M12 2v3M12 19v3M2 12h3M19 12h3M5.6 5.6l2.1 2.1"""
            + """M16.3 16.3l2.1 2.1M5.6 18.4l2.1-2.1M16.3 7.7l2.1-2.1"/>""",
        ["conta"] = """<rect x="2" y="5" width="20" height="14" rx="2"/><path d="M2 10h20M6 15h4"/>""",
        ["ajuda"] = """<circle cx="12" cy="12" r="10"/><path d="M9.1 9a3 3 0 0 1 5.8 1c0 2-3 3-3 3"/>"""
            + """<path d="M12 17h.01"/>""",
        ["perfil"] = """<path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/>""",
        ["dinheiro"] = """<path d="M12 2v20M16 6H9.5a3.5 3.5 0 1 0 0 7h5a3.5 3.5 0 0 1 0 7H7"/>""",
        ["tendencia"] = """<path d="M3 17l6-6 4 4 8-8"/><path d="M15 7h6v6"/>""",
        ["folga"] = """<path d="M4 12h11M11 7l5 5-5 5M20 5v14"/>""",
        ["editar"] = """<path d="M4 20h4L19 9l-4-4L4 16v4z"/><path d="M13.5 6.5l4 4"/>""",
        ["calendario"] = """<rect x="3" y="4" width="18" height="17" rx="2"/><path d="M3 10h18M8 2v4M16 2v4M12 14v2"/>""",
        ["rejeitada"] = """<circle cx="12" cy="12" r="9"/><path d="M9 9l6 6M15 9l-6 6"/>""",
        ["encaminhar"] = """<path d="M7 17L17 7M8 7h9v9"/>""",
        ["percentual"] = """<path d="M19 5L5 19"/><circle cx="7" cy="7" r="2.5"/><circle cx="17" cy="17" r="2.5"/>""",
        ["alerta"] = """<path d="M10.3 3.9L2.4 18a2 2 0 0 0 1.7 3h15.8a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0z"/>"""
            + """<path d="M12 9v4M12 17h.01"/>""",
        ["chave"] = """<circle cx="7.5" cy="15.5" r="4.5"/><path d="M10.7 12.3L21 2M17 6l3 3M15 8l2 2"/>""",
        ["documento"] = """<path d="M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z"/><path d="M14 3v6h6M8 13h8M8 17h5"/>""",
        ["revisao"] = """<path d="M3 12a9 9 0 1 0 3-6.7L3 8"/><path d="M3 3v5h5"/>""",
        ["menu"] = """<path d="M4 6h16M4 12h16M4 18h16"/>""",
        ["fechar"] = """<path d="M6 6l12 12M18 6L6 18"/>""",
        ["buscar"] = """<circle cx="11" cy="11" r="7"/><path d="M20 20l-3.5-3.5"/>""",
        ["sol"] = """<circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41"""
            + """M2 12h2M20 12h2M4.93 19.07l1.41-1.41M17.66 6.34l1.41-1.41"/>""",
        ["lua"] = """<path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z"/>"""
    };

    /// <summary>Marcação do botão que alterna entre os temas claro e escuro (comportamento em js/tema.js).</summary>
    public static string BotaoTema(string classes) =>
        $"""<button class="{WebUtility.HtmlEncode(classes)}" type="button" data-alternar-tema aria-pressed="false" """
        + """aria-label="Tema escuro" title="Alternar tema claro ou escuro">"""
        + Marcacao("sol", 18, "theme-icon-light") + Marcacao("lua", 18, "theme-icon-dark") + "</button>";

    /// <summary>Ícone decorativo, oculto de leitores de tela; o rótulo fica no texto ou no aria-label do controle.</summary>
    public static IHtmlContent Svg(string nome, int tamanho = 18) => new HtmlString(Marcacao(nome, tamanho));

    private static string Marcacao(string nome, int tamanho, string classe = "meio-icone") =>
        $"""<svg class="{classe}" width="{tamanho}" height="{tamanho}" viewBox="0 0 24 24" fill="none" """
        + """stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" """
        + $"""aria-hidden="true" focusable="false">{Tracos[nome]}</svg>""";
}
