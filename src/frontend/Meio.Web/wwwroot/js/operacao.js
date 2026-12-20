import { prepararJanelaFormulario } from "./janelas-painel.js";
import { iniciarAjudaPainel } from "./ajuda-painel.js";
import { prepararAreasOperacao } from "./consultas-painel.js";
import { carregarIndicadoresOperacao } from "./indicadores-operacao.js";
import {
    avisar, cnpjFormatado, confirmarAcao, elemento, lerAnexo, lidar, moeda, mostrarPendencias, requisitar,
    rotulosSituacao, tabela
} from "./recursos-painel.js";

const porId = (id) => document.getElementById(id);
const rota = "/api/operacao/mei/solicitacoes";
let selecionada;
let paginaAtual = 1;
let areaAtual = "visao-geral";

export async function iniciarOperacao() {
    const areas = prepararAreasOperacao(atualizarPermissoes);
    areas.ajuda = iniciarAjudaPainel(() => "/api/ajuda/operacao");
    await atualizarPermissoes();
    for (const botao of document.querySelectorAll("[data-operacao]")) {
        botao.addEventListener("click", lidar(async () => {
            areaAtual = botao.dataset.operacao;
            porId("titulo-painel").textContent =
                (botao.querySelector(".meio-rotulo-menu") ?? botao).textContent.trim();
            for (const item of document.querySelectorAll("[data-operacao]")) {
                item.classList.toggle("active", item === botao);
                if (item === botao) {
                    item.setAttribute("aria-current", "page");
                } else {
                    item.removeAttribute("aria-current");
                }
            }
            for (const secao of document.querySelectorAll("[data-area-operacao]")) {
                secao.hidden = secao.dataset.areaOperacao !== areaAtual;
            }
            porId("fila-operacao").hidden = areaAtual !== "solicitacoes";
            porId("detalhe-operacao").hidden = true;
            if (areaAtual === "solicitacoes") {
                await listar(paginaAtual);
            } else if (areaAtual === "visao-geral") {
                await carregarIndicadoresOperacao();
            } else {
                await areas[areaAtual]();
            }
        }));
    }
    porId("filtro-situacao").addEventListener("change", lidar(() => listar(1)));
    porId("voltar-fila").addEventListener("click", lidar(() => listar(paginaAtual)));
    const formulario = porId("formulario-decisao");
    const janelaDecisao = prepararJanelaFormulario("Analisar solicitação", formulario, porId("abrir-decisao"));
    formulario.elements.situacao.addEventListener("change", mostrarCampos);
    formulario.addEventListener("submit", lidar(async () => {
        const decisao = {
            situacao: formulario.elements.situacao.value,
            motivo: formulario.elements.motivo.value || null,
            referenciaVerificacao: formulario.elements.referenciaVerificacao.value || null
        };
        if (decisao.situacao === "Aprovada") {
            decisao.comprovanteInscricaoCnpj = await lerAnexo(formulario.elements.comprovanteInscricaoCnpj);
            decisao.consultaOptante = await lerAnexo(formulario.elements.consultaOptante);
        }
        const resultado = await requisitar(`${rota}/${selecionada.id}`, "PATCH", decisao);
        exibir(resultado);
        janelaDecisao.fechar();
        avisar("Decisão registrada.");
    }));
    porId("emitir-convite").addEventListener("click", () => {
        confirmarAcao("Emitir convite gratuito", "O convite ficará disponível no painel do titular.", "Emitir convite",
            () => requisitar(`/api/operacao/mei/empresas/${selecionada.empresaId}/convites`, "POST", {}), () => {
                porId("convite-operacao").hidden = true;
                avisar("Convite emitido. O titular já pode aceitá-lo no painel.");
            });
    });
    for (const indicador of document.querySelectorAll("[data-ir]")) {
        indicador.addEventListener("click", () => {
            if (indicador.dataset.alerta) {
                porId("filtro-alertas").value = indicador.dataset.alerta;
            }
            document.querySelector(`[data-operacao="${indicador.dataset.ir}"]`)?.click();
        });
    }
    await carregarIndicadoresOperacao();
}

async function atualizarPermissoes() {
    const { administracao } = await requisitar("/api/operacao/mei/permissoes-painel");
    for (const botao of document.querySelectorAll("[data-operacao][data-administracao]")) {
        botao.hidden = !administracao;
        if (!administracao && botao.dataset.operacao === areaAtual) {
            document.querySelector('[data-operacao="visao-geral"]').click();
        }
    }
    return administracao;
}

async function listar(pagina) {
    const filtro = porId("filtro-situacao").value;
    const parametros = new URLSearchParams({ pagina });
    if (filtro) {
        parametros.set("situacao", filtro);
    }
    const itens = await requisitar(rota + "?" + parametros);
    if (areaAtual !== "solicitacoes") {
        return;
    }
    paginaAtual = pagina;
    porId("fila-operacao").hidden = false;
    porId("detalhe-operacao").hidden = true;
    tabela(porId("lista-solicitacoes"), ["Empresa", "CNPJ", "Situação"], itens,
        item => [item.razaoSocial, cnpjFormatado(item.cnpj), rotulosSituacao[item.situacao]], exibir, "Abrir", pagina, listar, 25);
}

function exibir(pedido) {
    selecionada = pedido;
    porId("fila-operacao").hidden = true;
    porId("detalhe-operacao").hidden = false;
    porId("nome-solicitacao").textContent = pedido.razaoSocial;
    const dados = [
        ["Titular", pedido.nomeTitular],
        ["CNPJ", cnpjFormatado(pedido.cnpj)],
        ["Nome fantasia", pedido.nomeFantasia ?? "—"],
        ["Abertura", pedido.dataAbertura.split("-").reverse().join("/")],
        ["Situação", rotulosSituacao[pedido.situacao]],
        ["Motivo", pedido.motivo ?? "—"]
    ];
    porId("dados-solicitacao").replaceChildren(...dados.flatMap(([nome, valor]) =>
        [elemento("dt", nome), elemento("dd", valor)]));
    mostrarPendencias(porId("pendencias-operador"), pedido.triagem);
    mostrarTriagem(pedido);
    const formulario = porId("formulario-decisao");
    formulario.reset();
    formulario.elements.situacao.querySelector('option[value="Aprovada"]').disabled = pedido.triagem.pendencias.length > 0;
    formulario.elements.situacao.value = pedido.triagem.pendencias.length > 0 ? "AjusteSolicitado" : "Aprovada";
    porId("abrir-decisao").hidden = pedido.situacao !== "EmAnalise";
    mostrarCampos();
    porId("convite-operacao").hidden = pedido.situacao !== "Aprovada";
}

function mostrarCampos() {
    const formulario = porId("formulario-decisao");
    const aprovar = formulario.elements.situacao.value === "Aprovada";
    porId("campo-referencia").hidden = !aprovar;
    porId("campo-motivo").hidden = aprovar;
    formulario.elements.referenciaVerificacao.required = aprovar;
    formulario.elements.motivo.required = !aprovar;
    for (const campo of formulario.querySelectorAll("[data-anexo-aprovacao]")) {
        campo.hidden = !aprovar;
        campo.querySelector("input").required = aprovar;
    }
}

const respostas = [
    ["cnpjAtivo", "CNPJ ativo"], ["enquadradaComoMei", "Enquadrada como MEI"],
    ["empresariaIndividual", "Empresário individual"], ["ocupacaoPermitida", "Ocupação permitida"],
    ["participaDeOutraEmpresa", "Participa de outra empresa"], ["startup", "Constituída como startup"],
    ["cessaoOuLocacaoMaoDeObra", "Cessão ou locação de mão de obra"],
    ["subordinacaoClienteUnico", "Subordinação a um único cliente"], ["atendePessoasFisicas", "Atende pessoa física"]
];

function mostrarTriagem(pedido) {
    const dados = pedido.dados ?? {};
    const limites = pedido.limites;
    const simNao = (valor) => valor == null ? "—" : valor ? "Sim" : "Não";
    const valorOuTraco = (valor) => valor == null ? "—" : moeda.format(valor);
    const meses = dados.faturamentoMensalAno ?? [];
    const ano = limites?.ano ?? new Date().getFullYear();
    const primeiroMes = Number(pedido.dataAbertura.slice(0, 4)) === ano ? Number(pedido.dataAbertura.slice(5, 7)) : 1;
    const nomeMes = (mes) => new Intl.DateTimeFormat("pt-BR", { month: "long", timeZone: "UTC" })
        .format(new Date(Date.UTC(ano, mes - 1, 1))).replace(/^./, letra => letra.toUpperCase());
    const pares = [
        ...respostas.map(([nome, rotulo]) => [rotulo, simNao(dados[nome])]),
        ["Estabelecimentos", dados.estabelecimentos],
        ["Empregados declarados", `${dados.empregados ?? "—"}`
            + (limites?.maximoEmpregados == null ? "" : ` (máximo de ${limites.maximoEmpregados})`)],
        ["Empregado só com piso ou salário mínimo", simNao(dados.empregadosSoPisoOuMinimo)],
        ["Faturado no ano informado", valorOuTraco(limites?.faturadoNoAno ?? dados.faturamentoProjetado)],
        ["Limite do ano", valorOuTraco(limites?.limiteAno)],
        ...meses.map((valor, indice) => [`${nomeMes(primeiroMes + indice)} de ${ano}`, moeda.format(valor)]),
        ...(limites?.anoAnterior ? [[`Receita de ${limites.anoAnterior}`, valorOuTraco(dados.receitaAnoAnterior)],
            [`Limite de ${limites.anoAnterior}`, valorOuTraco(limites.limiteAnoAnterior)]] : []),
        ...(limites?.transicaoDe2026 ? [["Transição de 2026", limites.transicaoDe2026]] : [])
    ];
    porId("triagem-operador").replaceChildren(...pares.flatMap(([nome, valor]) =>
        [elemento("dt", nome), elemento("dd", String(valor ?? "—"))]));
}
