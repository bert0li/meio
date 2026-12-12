export function iniciarMenu(painel) {
    const menu = document.querySelector("#menu");
    const navegacao = document.querySelector("#navegacao-painel");
    const alternar = document.querySelector("#alternar-menu");
    const fechar = document.querySelector("#fechar-menu-movel");
    const fundo = document.querySelector("#fundo-menu");
    const corpo = painel.querySelector(".meio-corpo");
    const menuSobreposto = matchMedia("(max-width: 820px), (max-width: 960px) and (max-height: 500px)");
    const chave = "meio-menu-recolhido";
    let recolhido = sessionStorage.getItem(chave) === "sim";

    function aplicar(aberto = false) {
        const movel = menuSobreposto.matches;
        const sobreposto = movel && aberto;
        painel.classList.toggle("meio-menu-recolhido", !movel && recolhido);
        menu.classList.toggle("aberto", sobreposto);
        fundo.hidden = !sobreposto;
        corpo.inert = sobreposto;
        alternar.setAttribute("aria-expanded", String(movel ? sobreposto : !recolhido));
        alternar.setAttribute("aria-label", movel || recolhido ? "Abrir menu" : "Recolher menu");
    }

    function fecharMovel() {
        if (menu.classList.contains("aberto")) {
            aplicar();
            alternar.focus();
        }
    }

    alternar.addEventListener("click", () => {
        if (menuSobreposto.matches) {
            aplicar(true);
            fechar.focus();
            return;
        }
        recolhido = !recolhido;
        sessionStorage.setItem(chave, recolhido ? "sim" : "nao");
        aplicar();
    });
    fechar.addEventListener("click", fecharMovel);
    fundo.addEventListener("click", fecharMovel);
    menuSobreposto.addEventListener("change", () => aplicar());
    menu.addEventListener("keydown", evento => {
        if (evento.key === "Escape") {
            fecharMovel();
        }
    });
    menu.addEventListener("click", evento => {
        const grupo = evento.target.closest("summary");
        if (grupo && painel.classList.contains("meio-menu-recolhido")) {
            evento.preventDefault();
            recolhido = false;
            sessionStorage.setItem(chave, "nao");
            aplicar();
            grupo.parentElement.open = true;
        }
        if (evento.target.closest("[data-aba], [data-operacao], [data-abrir-perfil]")) {
            fecharMovel();
        }
    });

    function atualizarGrupos() {
        for (const grupo of navegacao.querySelectorAll("[data-grupo-menu]")) {
            const ocultar = !grupo.querySelector("button:not([hidden])");
            if (grupo.hidden !== ocultar) {
                grupo.hidden = ocultar;
            }
        }
    }

    new MutationObserver(atualizarGrupos).observe(navegacao, { subtree: true, attributeFilter: ["hidden"] });
    // A busca seleciona itens que podem estar dentro de submenus fechados.
    navegacao.addEventListener("click", evento => {
        const grupo = evento.target.closest("button")?.closest("[data-grupo-menu]");
        if (grupo) {
            grupo.open = true;
        }
    });
    atualizarGrupos();
    aplicar();
}
