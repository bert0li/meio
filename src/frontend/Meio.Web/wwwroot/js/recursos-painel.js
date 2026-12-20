import { criarJanela } from "./janelas-painel.js";

const painel = document.querySelector(".meio-estrutura");
const situacao = document.querySelector("#situacao-painel");
const aviso = document.querySelector("#aviso-painel");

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
        throw new Error(erros.join(" ") || corpo?.detail || (resposta.status === 403
            ? "Sua conta não tem permissão para esta operação."
            : "Não foi possível concluir a operação."));
    }
    return corpo;
}

export function avisar(mensagem, erro = false) {
    const avisoNaJanela = Array.from(document.querySelectorAll("dialog[open] [data-aviso-janela]")).at(-1);
    const destino = avisoNaJanela ?? (painel.hidden ? situacao : aviso);
    if (painel.hidden && !mensagem) {
        return;
    }

    destino.textContent = mensagem;
    destino.hidden = !mensagem;
    destino.classList.toggle("erro", erro);
    if (erro && avisoNaJanela) {
        avisoNaJanela.scrollIntoView({ block: "nearest" });
    }
}

export function lidar(acao) {
    return async (evento) => {
        evento?.preventDefault();
        const botao = evento?.submitter ?? (evento?.currentTarget?.tagName === "BUTTON" ? evento.currentTarget : null);
        const janela = evento?.currentTarget?.closest("dialog");
        if (janela?.hasAttribute("data-enviando")) {
            return;
        }
        janela?.setAttribute("data-enviando", "");
        if (botao) {
            botao.disabled = true;
        }
        avisar("");
        try {
            await acao(evento);
        } catch (erro) {
            avisar(erro.message, true);
        } finally {
            janela?.removeAttribute("data-enviando");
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

export function confirmarAcao(titulo, mensagem, rotulo, executar, concluir) {
    const conteudo = elemento("div");
    const acoes = elemento("div", undefined, "meio-janela-acoes");
    const confirmar = elemento("button", rotulo, "botao");
    const cancelar = elemento("button", "Cancelar", "botao botao-contorno");
    confirmar.type = cancelar.type = "button";
    cancelar.setAttribute("data-cancelar-janela", "");
    acoes.append(confirmar, cancelar);
    conteudo.append(elemento("p", mensagem), acoes);
    const janela = criarJanela(titulo, conteudo, { tamanho: "compacta", temporaria: true });
    confirmar.addEventListener("click", lidar(async () => {
        await executar();
        janela.fechar();
        await concluir?.();
    }));
    janela.abrir({ foco: cancelar });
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
            if (titulo === "Ações" && abrir) {
                coluna.classList.add("meio-coluna-acoes");
            }
            cabecalho.append(coluna);
        }
        const corpo = grade.createTBody();
        for (const item of itens) {
            const linha = corpo.insertRow();
            formatar(item).forEach((valor, indice) => {
                const celula = linha.insertCell();
                celula.textContent = valor ?? "—";
                celula.dataset.rotulo = titulos[indice] ?? "";
            });
            if (abrir) {
                const botao = elemento("button", legenda, "botao botao-contorno");
                botao.type = "button";
                botao.addEventListener("click", lidar(() => abrir(item, botao)));
                if (item.id) {
                    botao.dataset.registroPainel = item.id;
                }
                const acoes = linha.insertCell();
                acoes.classList.add("meio-coluna-acoes");
                acoes.append(botao);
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
    FiscalYearNotConfigured: "Ano fiscal sem parâmetros configurados",
    IncorporatedAsStartup: "Empresa constituída como startup",
    LaborSupplyService: "Cessão ou locação de mão de obra",
    SingleClientSubordination: "Trabalho com subordinação a um único cliente",
    EmployeePayRequiresReview: "Remuneração de empregado acima do piso ou do salário mínimo",
    PreviousYearRevenueRequiresReview: "Receita do ano anterior requer revisão"
};

export function mostrarPendencias(lista, triagem) {
    lista.replaceChildren(...(triagem?.pendencias ?? []).map(pendencia =>
        elemento("li", rotulosPendencias[pendencia] ?? pendencia)));
    lista.hidden = lista.children.length === 0;
}

export const moeda = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });

/** CNPJ com pontuação: 00.000.000/0000-00. */
export const cnpjFormatado = (valor) => {
    const digitos = String(valor ?? "").replace(/\D/g, "");
    return digitos.length === 14
        ? digitos.replace(/^(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})$/, "$1.$2.$3/$4-$5")
        : valor;
};

/** Lê o arquivo escolhido no campo e devolve o anexo no formato esperado pela API. */
export function lerAnexo(campo) {
    const arquivo = campo.files?.[0];
    if (!arquivo) {
        return Promise.resolve(null);
    }

    return new Promise((resolver, rejeitar) => {
        const leitor = new FileReader();
        leitor.onload = () => resolver({
            nome: arquivo.name,
            tipo: arquivo.type || "application/octet-stream",
            conteudoBase64: String(leitor.result).split(",")[1] ?? ""
        });
        leitor.onerror = () => rejeitar(new Error("Não foi possível ler o arquivo escolhido."));
        leitor.readAsDataURL(arquivo);
    });
}

/** Número da nota abreviado para listas: oito primeiros caracteres. */
export const numeroCurto = (numero) => !numero ? numero : numero.length > 8 ? numero.slice(0, 8) + "…" : numero;
