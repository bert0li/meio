import { prepararDasTrial } from "./das-trial.js";
import { baixarDocumento, dataPainel, descrever } from "./consultas-painel.js";
import { criarJanela } from "./janelas-painel.js";
import { avisar, confirmarAcao, elemento, lidar, moeda, requisitar, tabela } from "./recursos-painel.js";

const rotulos = {
    AwaitingOfficialGuide: "Em preparação",
    Open: "A vencer",
    DueToday: "Vence hoje",
    PastDueWithoutConfirmation: "Vencido sem confirmação",
    PaymentConfirmed: "Pago · teste"
};

const rotulosVerificacao = {
    NaoLocalizado: "Pagamento ainda não localizado.",
    Confirmado: "Pagamento confirmado no simulador."
};

const mesFormatado = new Intl.DateTimeFormat("pt-BR", { month: "long", year: "numeric", timeZone: "UTC" });
const instanteFormatado = new Intl.DateTimeFormat("pt-BR", {
    dateStyle: "short", timeStyle: "short", timeZone: "America/Sao_Paulo"
});

const nomeMes = mes => mesFormatado.format(new Date(mes + "T00:00:00Z"));
const ferramentasDeTeste = document.querySelector('[data-pagina="das"]')?.dataset.ferramentasTeste === "true";

export function prepararDasSimulado(rota) {
    const limparTrial = prepararDasTrial(rota);
    const ano = document.querySelector("#das-ano");
    const destaque = document.querySelector("#das-competencia-destaque");
    const lista = document.querySelector("#lista-das");
    const detalhe = elemento("div");
    const janela = criarJanela("Competência do DAS", detalhe);
    let historico;
    let geracao = 0;

    async function carregar(anoSelecionado) {
        const consulta = ++geracao;
        limparTrial?.();
        const caminho = rota("das-simulado");
        const atual = await requisitar(caminho);
        const anoDestaque = atual.competenciaEmDestaque.slice(0, 4);
        const anoValido = anoSelecionado >= atual.primeiroAno && anoSelecionado <= atual.ultimoAno;
        const escolhido = anoValido && anoSelecionado !== anoDestaque
            ? await requisitar(caminho + "?ano=" + anoSelecionado)
            : atual;
        if (consulta !== geracao || caminho !== rota("das-simulado")) {
            return;
        }

        historico = { atual, escolhido, ano: anoValido ? anoSelecionado : anoDestaque, caminho };
        renderizar();
    }

    function renderizar() {
        const { atual, escolhido } = historico;
        const anos = Array.from({ length: atual.ultimoAno - atual.primeiroAno + 1 }, (_, indice) => {
            const valor = String(atual.ultimoAno - indice);
            return new Option(valor, valor);
        });
        ano.replaceChildren(...anos);
        ano.value = historico.ano;
        destaque.replaceChildren();
        const competencia = atual.competencias.find(item => item.mesReferencia === atual.competenciaEmDestaque);
        if (competencia) {
            const guia = competencia.guias[0];
            descrever(destaque, [
                ["Competência", nomeMes(competencia.mesReferencia)],
                ["Situação", rotulos[competencia.situacao]],
                ["Valor", guia && moeda.format(guia.valor)],
                ["Vencimento", guia && dataPainel(guia.vencimento)]
            ]);
            botao(destaque, "Consultar competência", evento => abrir(competencia, evento.currentTarget));
            destaque.lastElementChild.dataset.registroPainel = competencia.mesReferencia;
        } else {
            destaque.textContent = "Ainda não há competência concluída desde a abertura da empresa.";
        }

        const linhas = escolhido.competencias.map(item => ({ ...item, id: item.mesReferencia }));
        tabela(lista, ["Competência", "Situação", "Valor"], linhas, item => [
            nomeMes(item.mesReferencia),
            rotulos[item.situacao],
            item.guias[0] && moeda.format(item.guias[0].valor)
        ], abrir, "Consultar", 1, null, Infinity);
    }

    function abrir(competencia, disparador) {
        janela.definirTitulo("DAS de " + nomeMes(competencia.mesReferencia));
        mostrarCompetencia(competencia);
        janela.abrir({ disparador });
    }

    function mostrarCompetencia(competencia) {
        const guia = competencia.guias[0];
        const pago = competencia.situacao === "PaymentConfirmed";
        const caminho = historico.caminho + "/" + competencia.mesReferencia;
        detalhe.replaceChildren();
        descrever(detalhe, [
            ["Situação", rotulos[competencia.situacao]],
            ["Guia de teste", guia && "SIM-" + guia.id.replaceAll("-", "")],
            ["Geração", guia && (guia.geradaAutomaticamente ? "Automática" : "Manual")],
            ["Valor da guia", guia && moeda.format(guia.valor)],
            ["Vencimento", guia && dataPainel(guia.vencimento)],
            ["Limite para pagar a guia", guia && dataPainel(guia.limiteAcolhimento)],
            ["Pagamento", competencia.dataPagamento && dataPainel(competencia.dataPagamento)],
            ["Última verificação", competencia.ultimaVerificacaoEm
                && instanteFormatado.format(new Date(competencia.ultimaVerificacaoEm))]
        ]);
        if (rotulosVerificacao[competencia.verificacao]) {
            detalhe.append(elemento("p", rotulosVerificacao[competencia.verificacao]));
        }

        const acoes = elemento("div", undefined, "meio-janela-acoes");
        detalhe.append(acoes);
        if (guia) {
            botao(acoes, "Baixar guia de teste", () => baixarDocumento(arquivo(guia)));
            if (!pago) {
                botao(acoes, "Já paguei", () => executar(caminho + "/verificacoes-pagamento", undefined,
                    resposta => rotulosVerificacao[resposta.verificacao]));
            }

            if (ferramentasDeTeste && !pago && !competencia.pagamentoSimuladoNoBanco) {
                botao(acoes, "Conciliar exemplo do PAGTOWEB", () => confirmarAcao(
                    "Conciliar exemplo do PAGTOWEB",
                    "O Meio vai consultar um pagamento fictício para esta guia e confirmar a competência de teste.",
                    "Conciliar pagamento de teste",
                    () => executar(caminho + "/guias/" + guia.id + "/conciliacao-pagtoweb"),
                    () => concluir("Pagamento confirmado pelo exemplo do PAGTOWEB.")));
            }
        }

        if (!pago && (!guia || guia.limiteAcolhimento < competencia.hoje)) {
            const rotulo = guia ? "Gerar guia atualizada" : "Gerar guia de teste";
            botao(acoes, rotulo, () => confirmarAcao(rotulo, guia
                ? "A simulação vai gerar outra versão com encargos fictícios. A guia anterior ficará no histórico."
                : "A simulação vai gerar um PDF de teste, sem validade fiscal.",
            rotulo, () => executar(caminho + "/guias", { guiaAnteriorId: guia?.id ?? null }),
            () => concluir(guia ? "Guia de teste atualizada." : "Guia de teste gerada.")), true);
        }

        if (ferramentasDeTeste && guia && !pago && !competencia.pagamentoSimuladoNoBanco
            && guia.limiteAcolhimento >= competencia.hoje) {
            botao(acoes, "Simular pagamento no banco", () => confirmarAcao("Simular pagamento no banco",
                "O banco fictício vai registrar o pagamento. Use Já paguei para consultar o resultado no Meio.",
                "Registrar pagamento de teste", () => executar(caminho + "/banco/" + guia.id),
                () => concluir("Pagamento registrado no banco simulado. Use Já paguei para verificar.")));
        }

        if (competencia.guias.length > 1) {
            const anteriores = elemento("div");
            detalhe.append(elemento("h3", "Guias anteriores"), anteriores);
            tabela(anteriores, ["Valor", "Limite para pagar"], competencia.guias.slice(1), item => [
                moeda.format(item.valor),
                dataPainel(item.limiteAcolhimento)
            ], item => baixarDocumento(arquivo(item)), "Baixar", 1, null, Infinity);
        }
    }

    function arquivo(guia) {
        return historico.caminho + "/guias/" + guia.id + "/arquivo";
    }

    async function executar(caminho, dados, mensagem) {
        const consulta = historico;
        const competencia = await requisitar(caminho, "POST", dados);
        if (consulta !== historico) {
            return;
        }

        for (const periodo of new Set([historico.atual, historico.escolhido])) {
            const indice = periodo.competencias.findIndex(item => item.mesReferencia === competencia.mesReferencia);
            if (indice >= 0) {
                periodo.competencias[indice] = competencia;
            }
        }

        renderizar();
        mostrarCompetencia(competencia);
        if (mensagem) {
            concluir(mensagem(competencia));
        }
    }

    function concluir(mensagem) {
        detalhe.closest("dialog").querySelector("[data-fechar-janela]").focus();
        avisar(mensagem);
    }

    ano.addEventListener("change", lidar(() => carregar(ano.value)));
    return () => carregar(historico?.caminho === rota("das-simulado") ? historico.ano : undefined);
}

function botao(destino, rotulo, acao, primario = false) {
    const controle = elemento("button", rotulo, primario ? "botao" : "botao botao-contorno");
    controle.type = "button";
    controle.addEventListener("click", lidar(acao));
    destino.append(controle);
}
