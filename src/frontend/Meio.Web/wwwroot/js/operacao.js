import { prepararJanelaFormulario } from "./janelas-painel.js";
import { iniciarAjudaPainel } from "./ajuda-painel.js";
import { prepararAreasOperacao } from "./consultas-painel.js";
import { carregarIndicadoresOperacao } from "./indicadores-operacao.js";
import { avisar, confirmarAcao, elemento, lidar, mostrarPendencias, requisitar, rotulosSituacao, tabela } from "./recursos-painel.js";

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
        const decisao = Object.fromEntries(new FormData(formulario));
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
        indicador.addEventListener("click", () =>
            document.querySelector(`[data-operacao="${indicador.dataset.ir}"]`)?.click());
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
        item => [item.razaoSocial, item.cnpj, rotulosSituacao[item.situacao]], exibir, "Abrir", pagina, listar, 25);
}

function exibir(pedido) {
    selecionada = pedido;
    porId("fila-operacao").hidden = true;
    porId("detalhe-operacao").hidden = false;
    porId("nome-solicitacao").textContent = pedido.razaoSocial;
    const dados = [
        ["Titular", pedido.nomeTitular],
        ["CNPJ", pedido.cnpj],
        ["Nome fantasia", pedido.nomeFantasia ?? "—"],
        ["Abertura", pedido.dataAbertura.split("-").reverse().join("/")],
        ["Situação", rotulosSituacao[pedido.situacao]],
        ["Motivo", pedido.motivo ?? "—"]
    ];
    porId("dados-solicitacao").replaceChildren(...dados.flatMap(([nome, valor]) =>
        [elemento("dt", nome), elemento("dd", valor)]));
    mostrarPendencias(porId("pendencias-operador"), pedido.triagem);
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
}
