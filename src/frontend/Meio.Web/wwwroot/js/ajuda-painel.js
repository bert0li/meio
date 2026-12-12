import { criarAjudaExpansivel, painelDeLeitura } from "./ajuda-leitura.js";
import { criarJanela } from "./janelas-painel.js";
import { normalizarBusca } from "./normalizar-busca.js";
import { elemento, requisitar } from "./recursos-painel.js";

export function iniciarAjudaPainel(obterRota) {
    const botaoAjuda = document.querySelector("#ajuda-da-tela");
    const indice = document.querySelector("#indice-ajuda");
    const entrada = document.querySelector("#pesquisar-ajuda");
    const resultados = document.querySelector("#resultados-ajuda");
    const estado = document.querySelector("#estado-ajuda");
    const leitura = document.querySelector("#leitura-central-ajuda");
    const conteudoCentral = document.querySelector("#conteudo-central-ajuda");
    const destinoContextual = elemento("div");
    const janelaAjuda = criarJanela("Ajuda desta tela", destinoContextual);
    let manuais = [];
    let voltarPara;
    let consultaCentral = 0;

    botaoAjuda.addEventListener("click", () => {
        const tela = telaAtual();
        janelaAjuda.abrir({ disparador: botaoAjuda });
        void mostrarAjuda(destinoContextual, tela);
    });
    document.addEventListener("meio-janela-aberta", evento => {
        const conteudo = evento.target.querySelector("[data-conteudo-janela]");
        if (!conteudo?.querySelector("form")) {
            return;
        }

        const anterior = conteudo.querySelector(":scope > .ajuda-expansivel");
        anterior?.remove();
        const destino = elemento("div");
        const detalhes = criarAjudaExpansivel(destino);
        // Janelas que não pertencem à tela aberta, como Minha conta, informam o próprio manual.
        const tela = conteudo.querySelector("[data-tela-ajuda]")?.dataset.telaAjuda ?? telaAtual();
        conteudo.prepend(detalhes);
        detalhes.addEventListener("toggle", () => {
            if (detalhes.open) {
                void mostrarAjuda(destino, tela);
            }
        });
    });
    entrada.addEventListener("input", renderizarIndice);
    document.querySelector("#voltar-aos-manuais").addEventListener("click", () => {
        leitura.hidden = true;
        indice.hidden = false;
        conteudoCentral.replaceChildren();
        (voltarPara?.isConnected ? voltarPara : entrada).focus();
    });

    async function mostrarAjuda(destino, tela) {
        const rota = obterRota();
        destino.textContent = "Carregando manual…";
        try {
            const dados = await requisitar(rota);
            if (rota !== obterRota() || (destino === destinoContextual && tela !== telaAtual())) {
                return;
            }

            const guias = dados.filter(manual => manual.tela === tela);
            destino.replaceChildren(...guias.map(manual => painelDeLeitura(manual)));
            if (!guias.length) {
                destino.textContent = "Nenhum manual disponível para esta tela.";
            }
        } catch (erro) {
            destino.textContent = erro.message;
        }
    }

    function renderizarIndice() {
        const termos = normalizarBusca(entrada.value).trim().split(/\s+/).filter(Boolean);
        const encontrados = manuais.filter(manual => {
            const texto = normalizarBusca([
                manual.tela, manual.tema, manual.titulo, manual.objetivo, ...manual.passos
            ].join(" "));
            return termos.every(termo => texto.includes(termo));
        });
        const grupos = new Map();
        for (const manual of encontrados) {
            if (!grupos.has(manual.tema)) {
                grupos.set(manual.tema, []);
            }
            grupos.get(manual.tema).push(manual);
        }

        resultados.replaceChildren();
        for (const [tema, guias] of grupos) {
            const grupo = elemento("section", undefined, "grupo-ajuda");
            grupo.append(elemento("h2", tema));
            const grade = elemento("ul", undefined, "grade-ajuda");
            for (const manual of guias) {
                const cartao = elemento("li", undefined, "card meio-cartao cartao-ajuda");
                const abrir = elemento("button", manual.titulo, "botao botao-contorno");
                abrir.type = "button";
                abrir.addEventListener("click", () => mostrarNaCentral(manual, abrir));
                cartao.append(abrir, elemento("p", manual.objetivo));
                if (manual.teste) {
                    cartao.append(elemento("p", "Somente para teste", "aviso"));
                }
                grade.append(cartao);
            }
            grupo.append(grade);
            resultados.append(grupo);
        }
        estado.textContent = encontrados.length
            ? `${encontrados.length} ${encontrados.length === 1 ? "manual encontrado" : "manuais encontrados"}.`
            : "Nenhum manual encontrado.";
    }

    function mostrarNaCentral(manual, disparador) {
        voltarPara = disparador;
        conteudoCentral.replaceChildren(painelDeLeitura(manual, "h2"));
        indice.hidden = true;
        leitura.hidden = false;
        const titulo = conteudoCentral.querySelector("h2");
        titulo.tabIndex = -1;
        titulo.focus();
    }

    return async () => {
        const rodada = ++consultaCentral;
        const rota = obterRota();
        leitura.hidden = true;
        indice.hidden = false;
        conteudoCentral.replaceChildren();
        resultados.replaceChildren();
        manuais = [];
        estado.textContent = "Carregando manuais…";
        const dados = await requisitar(rota);
        if (rodada === consultaCentral && rota === obterRota() && telaAtual() === "ajuda") {
            manuais = dados;
            renderizarIndice();
        }
    };
}

function telaAtual() {
    const link = document.querySelector('#navegacao-painel [aria-current="page"]');
    return link?.dataset.aba || link?.dataset.operacao;
}
