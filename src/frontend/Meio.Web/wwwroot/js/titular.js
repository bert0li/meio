import { prepararTelaNota } from "./preparar-nota.js";
import { dataPainel, descrever, prepararAreasTitular } from "./consultas-painel.js";
import { avisar, lidar, moeda, mostrarPendencias, requisitar, rotulosSituacao, tabela } from "./painel.js";

const efeitos = {
    Preparando: "O checkout está sendo preparado. Atualize a situação em instantes.",
    Pendente: "Aguardando a confirmação do pagamento.",
    Cancelado: "O checkout anterior foi cancelado.",
    Expirado: "O checkout anterior expirou."
};

const camposBooleanos = ["cnpjAtivo", "enquadradaComoMei", "empresariaIndividual", "ocupacaoPermitida",
    "atendePessoasFisicas", "participaDeOutraEmpresa"];

const configuracoes = {
    tomadores: {
        novo: "Novo tomador",
        editar: "Editar tomador",
        colunas: ["Nome", "CNPJ", "Município"],
        dados: item => [item.nome, item.cnpj, item.codigoMunicipio]
    },
    servicos: {
        novo: "Novo serviço",
        editar: "Editar serviço",
        colunas: ["Serviço", "Tributação", "Valor padrão"],
        dados: item => [item.nome, item.codigoTributacaoNacional, item.valorPadrao == null ? null : moeda.format(item.valorPadrao)]
    }
};

let empresaId;
let ativacao;
let aba = "empresa";
let areasTitular;
const paginas = { tomadores: 1, servicos: 1 };

const porId = (id) => document.getElementById(id);
const rota = (sufixo) => `/api/mei/empresas/${empresaId}/${sufixo}`;

export async function iniciarTitular(conta) {
    areasTitular = prepararAreasTitular(rota, conta);
    areasTitular["preparar-nota"] = prepararTelaNota(rota, abrirAba);
    porId("saudacao").textContent = "Olá, " + conta.nome;
    porId("link-operacao").hidden = !conta.operadorMei;
    porId("pedir-encaminhamento").addEventListener("submit", lidar(async (evento) => {
        const formulario = evento.currentTarget;
        await requisitar("/api/mei/encaminhamentos", "POST", {
            motivo: formulario.elements.motivo.value,
            autorizaContato: formulario.elements.autorizaContato.checked
        });
        formulario.reset();
        avisar("Pedido de contato registrado.");
    }));
    porId("formulario-empresa").addEventListener("submit", lidar(enviarSolicitacao));
    porId("aceitar-convite").addEventListener("click", lidar(async () => {
        await requisitar(rota("convites/" + ativacao.conviteDisponivelId + "/aceite"), "POST");
        await carregarAtivacao();
        avisar("Convite aceito. Sua empresa está ativa.");
    }));
    porId("assinar-plano").addEventListener("click", lidar(async () => {
        const novaAtivacao = await requisitar(rota("ativacao/checkout"), "POST");
        preencherAtivacao(novaAtivacao);
        const link = porId("abrir-checkout");
        if (!link.hidden) {
            location.assign(link.href);
        }
    }));
    porId("atualizar-ativacao").addEventListener("click", lidar(carregarAtivacao));
    porId("empresas").addEventListener("change", lidar(async () => {
        empresaId = porId("empresas").value;
        await carregarAtivacao();
    }));

    for (const botao of document.querySelectorAll("[data-aba]")) {
        botao.addEventListener("click", lidar(() => abrirAba(botao.dataset.aba)));
    }
    for (const tipo of Object.keys(configuracoes)) {
        document.querySelector(`[data-novo="${tipo}"]`).addEventListener("click", () => editar(tipo));
        document.querySelector(`[data-cancelar="${tipo}"]`).addEventListener("click", () => {
            porId("edicao-" + tipo).hidden = true;
        });
        porId("formulario-" + tipo).addEventListener("submit", lidar(() => salvar(tipo)));
    }

    await carregarEmpresa();
    window.setInterval(() => {
        if (!document.hidden && empresaId && ["Pendente", "Preparando"].includes(ativacao?.situacaoCheckout)) {
            void carregarAtivacao().catch(() => {});
        }
    }, 12000);
}

async function carregarEmpresa() {
    const pedido = await requisitar("/api/mei/solicitacao");
    const empresas = await requisitar("/api/mei/empresas");
    porId("orientacao-cnpj").hidden = Boolean(empresas.length);
    empresaId = pedido?.empresaId ?? empresas[0]?.id;
    if (empresaId) {
        porId("titulo-situacao").textContent = empresas.find(item => item.id === empresaId)?.razaoSocial ?? "Empresa aprovada";
        porId("texto-situacao").textContent = "Cadastro aprovado.";
        porId("pedido-empresa").hidden = true;
        if (empresas.length > 1) {
            porId("empresas").replaceChildren(...empresas.map(item => new Option(item.razaoSocial, item.id)));
            porId("empresas").value = empresaId;
            porId("escolha-empresa").hidden = false;
        }
        await carregarAtivacao();
        return;
    }

    porId("titulo-situacao").textContent = pedido ? rotulosSituacao[pedido.situacao] : "Cadastro da empresa";
    porId("texto-situacao").textContent = pedido?.motivo ?? (pedido
        ? "Acompanhe aqui a análise da sua empresa."
        : "Envie os dados da sua empresa para iniciar a análise.");
    mostrarPendencias(porId("pendencias-titular"), pedido?.triagem);
    porId("pedido-empresa").hidden = Boolean(pedido && pedido.situacao !== "AjusteSolicitado");

    if (pedido?.situacao === "AjusteSolicitado") {
        const formulario = porId("formulario-empresa");
        for (const [nome, valor] of Object.entries(pedido.dados)) {
            const campo = formulario.elements[nome];
            if (campo?.type === "checkbox") {
                campo.checked = valor;
            } else if (campo) {
                campo.value = valor ?? "";
            }
        }
    }
}

async function enviarSolicitacao() {
    const formulario = porId("formulario-empresa");
    const dados = Object.fromEntries(new FormData(formulario));
    for (const campo of camposBooleanos) {
        dados[campo] = formulario.elements[campo].checked;
    }
    for (const campo of ["estabelecimentos", "empregados", "faturamentoProjetado"]) {
        dados[campo] = Number(dados[campo]);
    }
    await requisitar("/api/mei/solicitacao", "POST", dados);
    await carregarEmpresa();
    avisar("Solicitação enviada para análise.");
}

async function carregarAtivacao() {
    preencherAtivacao(await requisitar(rota("ativacao")));
    porId("resumo-empresa").hidden = !ativacao.ativo;
    if (ativacao.ativo) {
        await carregarResumoEmpresa();
    }
}

async function carregarResumoEmpresa() {
    const resumo = await requisitar(rota("painel/resumo"));
    const dados = porId("dados-resumo-empresa");
    dados.replaceChildren();
    descrever(dados, [
        [`Receitas registradas em ${resumo.ano}`, moeda.format(resumo.receitaRegistrada)],
        ["Limite de referência", resumo.limite == null ? "Ano sem parâmetro configurado" : moeda.format(resumo.limite)],
        ["Avisos pendentes", resumo.avisosPendentes],
        ["Serviços cadastrados", resumo.servicos],
        ["Procurações válidas registradas", resumo.procuracoesValidas]
    ]);
    tabela(porId("ultimas-notas-empresa"), ["Número", "Tomador", "Prestação", "Valor"], resumo.ultimasNotas,
        (nota) => [nota.numero, nota.tomador, dataPainel(nota.prestacao), moeda.format(nota.valor)],
        null, "", 1, null, Infinity);
}

function preencherAtivacao(dados) {
    ativacao = dados;
    porId("ativacao").hidden = false;
    porId("texto-ativacao").textContent = dados.ativo ? "Acesso ativo. Você já pode organizar seus tomadores e serviços."
        : efeitos[dados.situacaoCheckout] ?? (dados.checkoutDisponivel
            ? "Aceite um convite disponível ou contrate o plano mensal."
            : "Aceite um convite disponível. A assinatura está indisponível neste ambiente.");
    for (const item of document.querySelectorAll("[data-ativo]")) {
        item.hidden = !dados.ativo;
    }
    const emCurso = ["Pendente", "Preparando"].includes(dados.situacaoCheckout);
    porId("aceitar-convite").hidden = dados.ativo || !dados.conviteDisponivelId || emCurso;
    porId("assinar-plano").hidden = dados.ativo || !dados.checkoutDisponivel || emCurso;
    porId("assinar-plano").textContent = `Escolher plano · ${moeda.format(dados.valorMensal)}/mês`;
    porId("abrir-checkout").hidden = true;
    const link = dados.enderecoCheckout && new URL(dados.enderecoCheckout);
    if (link?.protocol === "https:" && ["asaas.com", "www.asaas.com", "sandbox.asaas.com"].includes(link.hostname)) {
        porId("abrir-checkout").href = link.href;
        porId("abrir-checkout").hidden = dados.ativo;
    }
    porId("atualizar-ativacao").hidden = dados.ativo;
}

async function abrirAba(nome) {
    if (nome !== "empresa" && !ativacao?.ativo) {
        return;
    }
    aba = nome;
    for (const secao of document.querySelectorAll("[data-pagina]")) {
        secao.hidden = secao.dataset.pagina !== nome;
    }
    for (const botao of document.querySelectorAll("[data-aba]")) {
        const atual = botao.dataset.aba === nome;
        botao.classList.toggle("active", atual);
        if (atual) {
            botao.setAttribute("aria-current", "page");
            porId("titulo-painel").textContent = botao.textContent;
        } else {
            botao.removeAttribute("aria-current");
        }
    }
    if (Object.hasOwn(configuracoes, nome)) {
        await listar(nome, 1);
    } else if (areasTitular[nome]) {
        await areasTitular[nome]();
    }
}

async function listar(tipo, pagina) {
    const itens = await requisitar(rota(`${tipo}?pagina=${pagina}`));
    if (tipo !== aba) {
        return;
    }
    paginas[tipo] = pagina;
    const config = configuracoes[tipo];
    tabela(porId("lista-" + tipo), config.colunas, itens, config.dados,
        async (item) => editar(tipo, await requisitar(rota(`${tipo}/${item.id}`))),
        "Consultar ou editar", pagina, nova => listar(tipo, nova));
}

function editar(tipo, item) {
    const formulario = porId("formulario-" + tipo);
    formulario.reset();
    formulario.dataset.id = item?.id ?? "";
    if (tipo === "tomadores") {
        formulario.elements.cnpj.readOnly = Boolean(item);
    }
    for (const [nome, valor] of Object.entries(item ?? {})) {
        const campo = formulario.elements[nome];
        if (campo) {
            campo.value = valor ?? "";
        }
    }
    porId("titulo-" + tipo).textContent = item ? configuracoes[tipo].editar : configuracoes[tipo].novo;
    const secao = porId("edicao-" + tipo);
    secao.hidden = false;
    secao.scrollIntoView({ block: "nearest" });
    formulario.querySelector("input:not([readonly])").focus();
}

async function salvar(tipo) {
    const formulario = porId("formulario-" + tipo);
    const dados = Object.fromEntries(new FormData(formulario));
    const id = formulario.dataset.id;
    if (tipo === "tomadores") {
        dados.codigoMunicipio = dados.codigoMunicipio.trim() || null;
        if (id) {
            delete dados.cnpj;
        }
    } else {
        dados.valorPadrao = dados.valorPadrao === "" ? null : Number(dados.valorPadrao);
    }

    await requisitar(rota(id ? `${tipo}/${id}` : tipo), id ? "PATCH" : "POST", dados);
    porId("edicao-" + tipo).hidden = true;
    await listar(tipo, id ? paginas[tipo] : 1);
    avisar("Cadastro salvo.");
}
