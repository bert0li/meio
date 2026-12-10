const semAcentos = (texto) => texto.normalize("NFD").replace(/\p{Diacritic}/gu, "").toLocaleLowerCase("pt-BR");

export function iniciarBuscaTelas() {
    const dialogo = document.getElementById("busca-telas");
    const abrir = document.getElementById("abrir-busca-telas");
    const entrada = document.getElementById("consulta-busca-telas");
    const resultados = document.getElementById("resultados-busca-telas");
    const estado = document.getElementById("estado-busca-telas");
    const mac = /Mac|iPhone|iPad/.test(navigator.platform);
    document.getElementById("tecla-busca-telas").textContent = mac ? "⌘ K" : "Ctrl K";

    let opcoes = [];
    let ativa = -1;
    let focoAnterior;

    function destacar(indice) {
        ativa = indice;
        for (const [posicao, opcao] of Array.from(resultados.children).entries()) {
            opcao.setAttribute("aria-selected", String(posicao === ativa));
        }
        const selecionada = resultados.children[ativa];
        if (selecionada) {
            entrada.setAttribute("aria-activedescendant", selecionada.id);
            selecionada.scrollIntoView({ block: "nearest" });
        } else {
            entrada.removeAttribute("aria-activedescendant");
        }
    }

    function filtrar() {
        const termos = semAcentos(entrada.value).trim().split(/\s+/).filter(Boolean);
        opcoes = [...document.querySelectorAll("#navegacao-painel .nav-link, .sidebar-footer a")]
            .filter((item) => !item.closest("[hidden]") && !item.disabled)
            .filter((item) => {
                const texto = semAcentos(`${item.textContent} ${item.dataset.busca ?? ""}`);
                return termos.every((termo) => texto.includes(termo));
            });
        resultados.replaceChildren(...opcoes.map((item, indice) => {
            const linha = document.createElement("li");
            linha.id = `busca-tela-${indice}`;
            linha.dataset.indice = indice;
            linha.setAttribute("role", "option");
            linha.textContent = item.textContent.trim();
            return linha;
        }));
        estado.textContent = opcoes.length ? "" : "Nenhuma tela encontrada.";
        entrada.setAttribute("aria-expanded", String(Boolean(opcoes.length)));
        destacar(opcoes.length ? 0 : -1);
    }

    function mostrar() {
        if (dialogo.open) {
            return;
        }
        focoAnterior = document.activeElement;
        entrada.value = "";
        dialogo.showModal();
        filtrar();
        entrada.focus();
    }

    function navegar(indice) {
        const destino = opcoes[indice];
        if (destino && !destino.closest("[hidden]")) {
            dialogo.close("navegar");
            const menu = document.getElementById("menu");
            menu.classList.remove("aberto");
            document.getElementById("alternar-menu").setAttribute("aria-expanded", "false");
            destino.click();
            const titulo = document.getElementById("titulo-painel") ?? document.querySelector("#conteudo h1");
            titulo?.setAttribute("tabindex", "-1");
            titulo?.focus({ preventScroll: true });
        }
    }

    abrir.addEventListener("click", mostrar);
    entrada.addEventListener("input", filtrar);
    entrada.addEventListener("keydown", (evento) => {
        if (evento.isComposing || !opcoes.length) {
            return;
        }
        if (evento.key === "ArrowDown" || evento.key === "ArrowUp") {
            evento.preventDefault();
            const passo = evento.key === "ArrowDown" ? 1 : -1;
            destacar((ativa + passo + opcoes.length) % opcoes.length);
        } else if (evento.key === "Enter") {
            evento.preventDefault();
            navegar(ativa);
        }
    });
    resultados.addEventListener("click", (evento) => {
        const opcao = evento.target.closest("[data-indice]");
        if (opcao) {
            navegar(Number(opcao.dataset.indice));
        }
    });
    dialogo.addEventListener("close", () => {
        entrada.setAttribute("aria-expanded", "false");
        entrada.removeAttribute("aria-activedescendant");
        if (dialogo.returnValue !== "navegar") {
            focoAnterior?.focus();
        }
        dialogo.returnValue = "";
    });
    document.addEventListener("keydown", (evento) => {
        if ((evento.metaKey || evento.ctrlKey) && !evento.altKey && evento.key.toLowerCase() === "k") {
            evento.preventDefault();
            mostrar();
        }
    });
}
