import { iniciarBuscaTelas } from "./busca-telas.js";
import { iniciarTitular } from "./titular.js";
import { iniciarOperacao } from "./operacao.js";

iniciarBuscaTelas();

const aviso = document.querySelector("#aviso-painel");
const botaoMenu = document.querySelector("#alternar-menu");

botaoMenu.addEventListener("click", () => {
    const aberto = document.querySelector("#menu").classList.toggle("aberto");
    botaoMenu.setAttribute("aria-expanded", String(aberto));
});

window.addEventListener("meio-sessao-encerrada", () => location.replace("/acesso"));

export async function requisitar(rota, metodo = "GET", dados) {
    const resposta = await window.MeioSessao.requisitar(rota, {
        method: metodo,
        ...(dados === undefined ? {} : {
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(dados)
        })
    });

    if (resposta.status === 401) {
        location.replace("/acesso");
        throw new Error("Entre para continuar.");
    }
    if (resposta.status === 204) {
        return null;
    }

    const corpo = await resposta.json().catch(() => null);
    if (!resposta.ok) {
        const erros = Object.values(corpo?.errors ?? {}).flat();
        if (resposta.status === 403 && document.querySelector(".meio-estrutura").dataset.papel === "titular"
            && rota.startsWith("/api/mei/solicitacao")) {
            location.replace("/acesso");
        }
        throw new Error(erros.join(" ") || corpo?.detail || (resposta.status === 403
            ? "Sua conta não tem permissão para esta operação."
            : "Não foi possível concluir a operação."));
    }
    return corpo;
}

export function avisar(mensagem, erro = false) {
    aviso.textContent = mensagem;
    aviso.hidden = !mensagem;
    aviso.classList.toggle("erro", erro);
}

export function lidar(acao) {
    return async (evento) => {
        evento?.preventDefault();
        const botao = evento?.submitter ?? (evento?.currentTarget?.tagName === "BUTTON" ? evento.currentTarget : null);
        if (botao) {
            botao.disabled = true;
        }
        avisar("");
        try {
            await acao(evento);
        } catch (erro) {
            avisar(erro.message, true);
        } finally {
            if (botao) {
                botao.disabled = false;
            }
        }
    };
}

export function elemento(tag, texto, classe) {
    const item = document.createElement(tag);
    if (texto !== undefined) {
        item.textContent = texto;
    }
    if (classe) {
        item.className = classe;
    }
    return item;
}

export function tabela(destino, titulos, itens, formatar, abrir, legenda, pagina, carregar, tamanho = 20) {
    destino.replaceChildren();
    if (itens.length === 0) {
        destino.append(elemento("p", "Nenhum registro nesta página.", "meio-vazio"));
    } else {
        const quadro = elemento("div", undefined, "meio-grade-tabela");
        const grade = elemento("table", undefined, "table meio-tabela");
        const cabecalho = grade.createTHead().insertRow();
        for (const titulo of abrir ? [...titulos, "Ações"] : titulos) {
            const coluna = elemento("th", titulo);
            coluna.scope = "col";
            cabecalho.append(coluna);
        }
        const corpo = grade.createTBody();
        for (const item of itens) {
            const linha = corpo.insertRow();
            for (const valor of formatar(item)) {
                linha.insertCell().textContent = valor ?? "—";
            }
            if (abrir) {
                const botao = elemento("button", legenda, "botao botao-contorno");
                botao.type = "button";
                botao.addEventListener("click", lidar(() => abrir(item)));
                linha.insertCell().append(botao);
            }
        }
        quadro.append(grade);
        destino.append(quadro);
    }

    if (pagina > 1 || itens.length === tamanho) {
        const acoes = elemento("div", undefined, "meio-paginacao");
        const anterior = elemento("button", "Anterior", "botao botao-contorno");
        const proxima = elemento("button", "Próxima", "botao botao-contorno");
        anterior.type = proxima.type = "button";
        anterior.disabled = pagina === 1;
        proxima.disabled = itens.length < tamanho;
        anterior.addEventListener("click", lidar(() => carregar(pagina - 1)));
        proxima.addEventListener("click", lidar(() => carregar(pagina + 1)));
        acoes.append(anterior, elemento("span", `Página ${pagina}`), proxima);
        destino.append(acoes);
    }
}

export const rotulosSituacao = {
    EmAnalise: "Em análise",
    AjusteSolicitado: "Ajuste solicitado",
    Aprovada: "Aprovada",
    Recusada: "Recusada"
};

const rotulosPendencias = {
    ActiveCnpjRequired: "CNPJ ativo obrigatório",
    MeiEnrollmentRequired: "Enquadramento MEI obrigatório",
    IndividualEntrepreneurRequired: "Natureza de empresário individual obrigatória",
    OccupationRequiresReview: "Ocupação requer revisão",
    BusinessCustomersOnly: "Apenas tomadores com CNPJ no recorte inicial",
    ParticipationInAnotherCompany: "Participação em outra empresa",
    MultipleEstablishments: "Mais de um estabelecimento",
    ProjectedLimitExceeded: "Faturamento projetado fora do limite",
    EmployeesRequireReview: "Quantidade de empregados requer revisão",
    FiscalYearNotConfigured: "Ano fiscal sem parâmetros configurados"
};

export function mostrarPendencias(lista, triagem) {
    lista.replaceChildren(...(triagem?.pendencias ?? []).map(pendencia =>
        elemento("li", rotulosPendencias[pendencia] ?? pendencia)));
    lista.hidden = lista.children.length === 0;
}

export const moeda = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });

void lidar(async () => {
    const conta = await requisitar("/api/acesso/conta");
    document.querySelector("#conta-menu").textContent = conta.nome;
    if (document.querySelector(".meio-estrutura").dataset.papel === "operacao") {
        await iniciarOperacao();
    } else {
        await iniciarTitular(conta);
    }
})();
