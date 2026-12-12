let proximoId = 0;

export function criarJanela(titulo, conteudo, { tamanho = "", temporaria = false } = {}) {
    const janela = document.querySelector("#modelo-janela-painel").content.firstElementChild.cloneNode(true);
    const cabecalho = janela.querySelector("[data-titulo-janela]");
    const aviso = janela.querySelector("[data-aviso-janela]");
    const area = janela.querySelector(".meio-janela-conteudo");
    const fechar = janela.querySelector("[data-fechar-janela]");
    let origem;
    let registro;
    let lista;

    cabecalho.id = `titulo-janela-${++proximoId}`;
    janela.setAttribute("aria-labelledby", cabecalho.id);
    cabecalho.textContent = titulo;
    if (tamanho) {
        janela.classList.add(`meio-janela-${tamanho}`);
    }
    janela.querySelector("[data-conteudo-janela]").append(conteudo);
    document.body.append(janela);

    function cancelar() {
        if (!janela.hasAttribute("data-enviando")) {
            janela.close();
        }
    }

    janela.querySelector("[data-fechar-janela]").addEventListener("click", cancelar);
    janela.addEventListener("click", evento => {
        if (evento.target.closest("[data-cancelar-janela]")) {
            cancelar();
        }
    });
    janela.addEventListener("cancel", evento => {
        evento.preventDefault();
        cancelar();
    });
    janela.addEventListener("close", () => {
        const substituto = registro && lista?.querySelector(`[data-registro-painel="${CSS.escape(registro)}"]`);
        const retorno = origem?.isConnected && !origem.closest("[hidden]") ? origem : substituto;
        if (retorno && !retorno.closest("[hidden]") && retorno.getClientRects().length) {
            retorno.focus({ preventScroll: true });
        } else if (!document.querySelector("dialog[open]")) {
            const tituloPainel = document.querySelector("#conteudo h1");
            tituloPainel?.setAttribute("tabindex", "-1");
            tituloPainel?.focus({ preventScroll: true });
        }
        if (temporaria) {
            janela.remove();
        }
    });

    return {
        abrir({ disparador = document.activeElement, foco = fechar } = {}) {
            origem = disparador;
            registro = origem?.dataset.registroPainel;
            lista = origem?.closest("[data-lista-consulta], [id^='lista-']");
            aviso.hidden = true;
            janela.showModal();
            area.scrollTop = 0;
            foco.focus({ preventScroll: true });
            janela.dispatchEvent(new Event("meio-janela-aberta", { bubbles: true }));
        },
        fechar() {
            janela.close();
        },
        definirTitulo(novoTitulo) {
            cabecalho.textContent = novoTitulo;
        }
    };
}

export function agruparAcoes(formulario) {
    const acoes = document.createElement("div");
    acoes.className = "meio-janela-acoes";
    acoes.append(...formulario.querySelectorAll(":scope > button"));
    formulario.append(acoes);
    return acoes;
}

export function prepararJanelaFormulario(titulo, formulario, disparador, opcoes) {
    if (formulario.querySelector(":scope > button")) {
        agruparAcoes(formulario);
    }
    const controle = criarJanela(titulo, formulario, opcoes);
    formulario.hidden = false;
    disparador?.addEventListener("click", () => controle.abrir({
        disparador,
        foco: formulario.querySelector("input:not([type='hidden']), select, textarea")
    }));
    return controle;
}
