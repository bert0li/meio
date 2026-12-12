import { agruparAcoes, criarJanela, prepararJanelaFormulario } from "./janelas-painel.js";
import { iniciarAjudaPainel } from "./ajuda-painel.js";
import { prepararDasSimulado } from "./das-simulado.js";
import { prepararTelaNota } from "./preparar-nota.js";
import { dataPainel, descrever, prepararAreasTitular } from "./consultas-painel.js";
import { avisar, confirmarAcao, lidar, moeda, mostrarPendencias, requisitar, rotulosSituacao, tabela } from "./recursos-painel.js";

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
const janelasCadastro = {};
const paginas = { tomadores: 1, servicos: 1 };

const porId = (id) => document.getElementById(id);
const rota = (sufixo) => `/api/mei/empresas/${empresaId}/${sufixo}`;

export async function iniciarTitular(conta) {
    const abrirCentralAjuda = iniciarAjudaPainel(() => empresaId
        ? "/api/ajuda/empresas/" + empresaId
        : "/api/ajuda/titular");
    const telaNota = prepararTelaNota(rota, abrirAba);
    areasTitular = prepararAreasTitular(rota, conta, telaNota.editarAgendamento);
    areasTitular.ajuda = abrirCentralAjuda;
    if (porId("abrir-das")) {
        areasTitular.das = prepararDasSimulado(rota);
        porId("abrir-das").addEventListener("click", lidar(() => abrirAba("das")));
    }
    porId("saudacao").textContent = "Olá, " + conta.nome;
    const encaminhamento = porId("pedir-encaminhamento");
    const janelaContato = prepararJanelaFormulario("Solicitar contato contábil", encaminhamento,
        porId("abrir-encaminhamento"));
    encaminhamento.addEventListener("submit", lidar(async (evento) => {
        const formulario = evento.currentTarget;
        await requisitar("/api/mei/encaminhamentos", "POST", {
            motivo: formulario.elements.motivo.value,
            autorizaContato: formulario.elements.autorizaContato.checked
        });
        formulario.reset();
        janelaContato.fechar();
        avisar("Pedido de contato registrado.");
    }));
    prepararSolicitacaoEmpresa();
    porId("aceitar-convite").addEventListener("click", () => {
        confirmarAcao("Aceitar convite gratuito", "O aceite ativa o acesso desta empresa ao Meio.", "Aceitar convite",
            () => requisitar(rota("convites/" + ativacao.conviteDisponivelId + "/aceite"), "POST"), async () => {
                await carregarAtivacao();
                avisar("Convite aceito. Sua empresa está ativa.");
            });
    });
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
        const formulario = porId("formulario-" + tipo);
        janelasCadastro[tipo] = prepararJanelaFormulario(configuracoes[tipo].novo, formulario);
        document.querySelector(`[data-novo="${tipo}"]`).addEventListener("click", () => editar(tipo));
        formulario.addEventListener("submit", lidar(() => salvar(tipo)));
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

    porId("abrir-pedido-empresa").textContent = pedido?.situacao === "AjusteSolicitado"
        ? "Corrigir solicitação" : "Solicitar cadastro";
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

function prepararSolicitacaoEmpresa() {
    const formulario = porId("formulario-empresa");
    const revisao = porId("revisao-empresa");
    const abrir = porId("abrir-pedido-empresa");
    const conteudo = document.createElement("div");
    conteudo.append(formulario, revisao);
    agruparAcoes(formulario);
    const janela = criarJanela("Solicitar cadastro da empresa", conteudo, { tamanho: "ampla" });

    function exibirFormulario() {
        formulario.hidden = false;
        revisao.hidden = true;
    }

    abrir.addEventListener("click", () => {
        exibirFormulario();
        janela.definirTitulo(abrir.textContent);
        janela.abrir({ foco: formulario.elements.cnpj });
    });
    porId("corrigir-pedido-empresa").addEventListener("click", () => {
        exibirFormulario();
        formulario.elements.cnpj.focus();
    });

    function dadosEmpresa() {
        const dados = Object.fromEntries(Array.from(formulario.elements)
            .filter(campo => campo.name && campo.type !== "hidden")
            .map(campo => [campo.name, campo.value]));
        for (const campo of camposBooleanos) {
            dados[campo] = formulario.elements[campo].checked;
        }
        for (const campo of ["estabelecimentos", "empregados", "faturamentoProjetado"]) {
            dados[campo] = Number(dados[campo]);
        }
        return dados;
    }

    formulario.addEventListener("submit", lidar(() => {
        const dados = dadosEmpresa();
        const lista = porId("dados-revisao-empresa");
        lista.replaceChildren();
        descrever(lista, Object.entries(dados).map(([nome, valor]) => {
            const rotulo = formulario.elements[nome].labels?.[0]?.textContent.trim() ?? nome;
            const exibicao = typeof valor === "boolean" ? (valor ? "Sim" : "Não") : valor;
            return [rotulo, exibicao === "" ? null : exibicao];
        }));
        formulario.hidden = true;
        revisao.hidden = false;
        revisao.querySelector("h3").focus();
    }));
    porId("confirmar-pedido-empresa").addEventListener("click", lidar(async () => {
        await requisitar("/api/mei/solicitacao", "POST", dadosEmpresa());
        janela.fechar();
        await carregarEmpresa();
        avisar("Solicitação enviada para análise.");
    }));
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
    if (nome !== "empresa" && nome !== "ajuda" && !ativacao?.ativo) {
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
            porId("titulo-painel").textContent = botao.querySelector(".meio-rotulo-menu")?.textContent ?? botao.textContent;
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
        async (item, disparador) => editar(tipo, await requisitar(rota(`${tipo}/${item.id}`)), disparador),
        "Consultar ou editar", pagina, nova => listar(tipo, nova));
}

function editar(tipo, item, disparador) {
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
    const janela = janelasCadastro[tipo];
    janela.definirTitulo(item ? configuracoes[tipo].editar : configuracoes[tipo].novo);
    janela.abrir({ disparador, foco: formulario.querySelector("input:not([readonly])") });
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
    try {
        await listar(tipo, paginas[tipo]);
    } finally {
        janelasCadastro[tipo].fechar();
    }
    avisar("Cadastro salvo.");
}
