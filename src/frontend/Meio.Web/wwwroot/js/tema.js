// Tema claro ou escuro. Carregado sem defer no <head> para marcar <html data-theme> antes da primeira pintura.
// Sem escolha salva, segue o sistema operacional; a escolha feita no botão vale para todas as abas do navegador.
(() => {
    "use strict";

    const chave = "meio-tema";
    const raiz = document.documentElement;
    const sistemaEscuro = matchMedia("(prefers-color-scheme: dark)");
    const corBarra = { claro: "#0A2350", escuro: "#050D19" };

    function escolhaSalva() {
        try {
            const valor = localStorage.getItem(chave);
            return valor === "claro" || valor === "escuro" ? valor : null;
        } catch {
            return null;
        }
    }

    function temaAtual() {
        return escolhaSalva() ?? (sistemaEscuro.matches ? "escuro" : "claro");
    }

    function sincronizarBotoes(tema) {
        for (const botao of document.querySelectorAll("[data-alternar-tema]")) {
            botao.setAttribute("aria-pressed", String(tema === "escuro"));
        }
    }

    function aplicar(tema) {
        const anterior = raiz.dataset.theme;
        raiz.dataset.theme = tema === "escuro" ? "dark" : "light";
        document.querySelector('meta[name="theme-color"]')?.setAttribute("content", corBarra[tema]);
        sincronizarBotoes(tema);
        if (anterior && anterior !== raiz.dataset.theme) {
            window.dispatchEvent(new CustomEvent("meio-tema", { detail: { tema } }));
        }
    }

    aplicar(temaAtual());
    document.addEventListener("DOMContentLoaded", () => sincronizarBotoes(temaAtual()));

    document.addEventListener("click", (evento) => {
        if (!evento.target.closest?.("[data-alternar-tema]")) {
            return;
        }
        const novo = raiz.dataset.theme === "dark" ? "claro" : "escuro";
        try {
            localStorage.setItem(chave, novo);
        } catch {
            // Navegação privada sem armazenamento: o tema vale só para esta página.
        }
        aplicar(novo);
    });

    sistemaEscuro.addEventListener("change", () => {
        if (!escolhaSalva()) {
            aplicar(temaAtual());
        }
    });
    window.addEventListener("storage", (evento) => {
        if (evento.key === chave || evento.key === null) {
            aplicar(temaAtual());
        }
    });
})();
