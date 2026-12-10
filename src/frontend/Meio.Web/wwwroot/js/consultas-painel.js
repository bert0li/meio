import { avisar, elemento, lidar, moeda, requisitar, tabela } from "./painel.js";

const estados = {
    Rascunho: "Rascunho", NaFila: "Na fila", Autorizado: "Autorizada", Rejeitado: "Rejeitada",
    ResultadoIncerto: "Resultado em verificação", EnvioCancelado: "Envio cancelado",
    Aberto: "Aberto", EmAtendimento: "Em atendimento", AguardandoCliente: "Aguardando o cliente",
    Resolvido: "Resolvido", NotaFiscal: "Nota fiscal", FaturamentoAnterior: "Faturamento anterior",
    ReceitaExterna: "Receita externa", EmissaoNotaFiscal: "Emissão de NFS-e",
    ConsultaPagamentoDas: "Consulta de pagamento do DAS", Autorizacao: "Autorização",
    Cancelamento: "Cancelamento", Substituicao: "Substituição"
};

const formatador = new Intl.DateTimeFormat("pt-BR", { timeZone: "America/Sao_Paulo" });
export const dataPainel = (valor) => !valor ? "—" : valor.length === 10
    ? valor.split("-").reverse().join("/")
    : formatador.format(new Date(valor));

const rotulo = (valor) => estados[valor] ?? valor;
const porId = (id) => document.getElementById(id);

function elementosConsulta(chave) {
    const bloco = porId("consulta-" + chave);
    return {
        lista: bloco.querySelector("[data-lista-consulta]"),
        detalhe: bloco.querySelector("[data-detalhe-consulta]")
    };
}

export function descrever(destino, pares) {
    const itens = pares.flatMap(([chave, valor]) => [elemento("dt", chave), elemento("dd", valor ?? "—")]);
    const lista = elemento("dl", null, "dados");
    lista.append(...itens);
    destino.append(lista);
}

function botaoAcao(destino, titulo, acao) {
    const botao = elemento("button", titulo, "botao botao-contorno");
    botao.type = "button";
    botao.addEventListener("click", lidar(acao));
    destino.append(botao);
}

function listar(chave, caminho, cabecalhos, projetar, abrir) {
    const { lista, detalhe } = elementosConsulta(chave);
    let geracao = 0;
    const carregar = async (pagina = 1, manterDetalhe = false) => {
        const pedido = ++geracao;
        const url = new URL(caminho(), location.origin);
        url.searchParams.set("pagina", pagina);
        const itens = await requisitar(url.pathname + url.search);
        if (pedido !== geracao) {
            return;
        }

        if (!manterDetalhe) {
            detalhe.hidden = true;
        }
        tabela(lista, cabecalhos, itens, projetar, abrir && (async (item) => {
            const consulta = ++geracao;
            detalhe.replaceChildren();
            detalhe.hidden = false;
            await abrir(item, detalhe, (manter) => carregar(pagina, manter));
            if (consulta === geracao) {
                detalhe.scrollIntoView({ block: "nearest" });
            }
        }), "Consultar", pagina, carregar);
    };
    return carregar;
}

async function baixarDocumento(rota) {
    const resposta = await window.MeioSessao.requisitar(rota, { method: "GET" });
    if (!resposta.ok) {
        throw new Error("Arquivo indisponível para download.");
    }

    const endereco = URL.createObjectURL(await resposta.blob());
    const disposicao = resposta.headers.get("Content-Disposition") ?? "";
    const nomeCodificado = disposicao.match(/filename\*=UTF-8''([^;]+)/i)?.[1];
    const ancora = elemento("a");
    ancora.href = endereco;
    ancora.download = nomeCodificado ? decodeURIComponent(nomeCodificado) : "documento";
    ancora.click();
    setTimeout(() => URL.revokeObjectURL(endereco), 1000);
}

function conversa(base, operacao) {
    return async function exibir(item, destino, atualizar) {
        const caminho = `${base()}/${item.id}`;
        const dados = await requisitar(caminho);
        const { chamado, mensagens } = dados;
        const historico = elemento("ol", null, "meio-conversa");
        for (const mensagem of mensagens) {
            const linha = elemento("li");
            linha.append(elemento("strong", mensagem.daEquipe ? "Equipe do Meio" : "Titular"),
                elemento("time", dataPainel(mensagem.enviadaEm)), elemento("p", mensagem.texto));
            historico.append(linha);
        }
        destino.replaceChildren(elemento("h3", chamado.assunto), elemento("p", rotulo(chamado.situacao)), historico);
        if (chamado.situacao !== "Resolvido") {
            const formulario = elemento("form", null, "meio-conversa-resposta");
            const rotuloMensagem = elemento("label", "Resposta");
            const campo = elemento("textarea");
            campo.required = true;
            campo.maxLength = 2000;
            rotuloMensagem.append(campo);
            const botao = elemento("button", "Enviar resposta", "botao");
            botao.type = "submit";
            formulario.append(rotuloMensagem, botao);
            formulario.addEventListener("submit", lidar(async () => {
                await requisitar(caminho + "/mensagens", "POST", { mensagem: campo.value });
                await exibir(item, destino, atualizar);
                await atualizar(true);
                avisar("Resposta registrada.");
            }));
            destino.append(formulario);
        }
        if (operacao) {
            const formulario = elemento("form");
            const campoSituacao = elemento("label", "Situação do chamado");
            const escolha = elemento("select");
            for (const situacao of ["Aberto", "EmAtendimento", "AguardandoCliente", "Resolvido"]) {
                escolha.add(new Option(rotulo(situacao), situacao, false, situacao === chamado.situacao));
            }
            campoSituacao.append(escolha);
            const botao = elemento("button", "Registrar situação", "botao botao-contorno");
            botao.type = "submit";
            formulario.append(campoSituacao, botao);
            formulario.addEventListener("submit", lidar(async () => {
                await requisitar(caminho, "PATCH", { situacao: escolha.value });
                await atualizar();
                avisar("Situação registrada.");
            }));
            destino.append(formulario);
        }
    };
}

const chamados = (base, operacao) => listar("chamados", base, ["Assunto", "Abertura", "Situação"],
    item => [item.assunto, dataPainel(item.abertoEm), rotulo(item.situacao)], conversa(base, operacao));

export function prepararAreasTitular(rota, conta) {
    const carregarNotas = listar("notas", () => {
        const situacao = porId("filtro-notas").value;
        return rota("painel/notas" + (situacao ? `?situacao=${encodeURIComponent(situacao)}` : ""));
    }, ["Prestação", "Tomador", "Número", "Valor", "Situação"],
    item => [dataPainel(item.prestacao), item.tomador, item.numero, moeda.format(item.valor), rotulo(item.situacao)],
    async (item, destino) => {
        descrever(destino, [["Número", item.numero], ["Tomador", item.tomador], ["Descrição", item.descricao],
            ["Valor", moeda.format(item.valor)], ["Prestação", dataPainel(item.prestacao)],
            ["Solicitação", dataPainel(item.solicitadoEm)], ["Chave de acesso", item.chaveAcesso]]);
        for (const [tipo, id] of [["PDF", item.documentoPdfId], ["XML", item.documentoXmlId]]) {
            if (id) {
                botaoAcao(destino, "Baixar " + tipo, () => baixarDocumento(rota(`documentos/${id}/arquivo`)));
            }
        }
        const eventos = await requisitar(rota(`painel/notas/${item.id}/eventos`));
        destino.append(elemento("h3", "Histórico"), elemento("p", eventos.length ? "" : "Nenhum evento registrado."));
        for (const evento of eventos) {
            destino.append(elemento("p", `${dataPainel(evento.registradoEm)} · ${rotulo(evento.tipo)}${evento.motivo ? " · " + evento.motivo : ""}`));
        }
    });
    const carregarAvisos = listar("avisos", () => rota(`painel/avisos?resolvidos=${porId("filtro-avisos").value === "resolvidos"}`),
        ["Data", "Aviso"], item => [dataPainel(item.geradoEm), item.mensagem]);
    porId("filtro-notas").addEventListener("change", lidar(() => carregarNotas()));
    porId("filtro-avisos").addEventListener("change", lidar(() => carregarAvisos()));
    descrever(porId("resumo-conta"), [["Nome", conta.nome], ["E-mail", conta.email]]);
    const carregarChamados = chamados(() => rota("chamados"), false);
    porId("abrir-chamado").addEventListener("submit", lidar(async (evento) => {
        const formulario = evento.currentTarget;
        await requisitar(rota("chamados"), "POST", Object.fromEntries(new FormData(formulario)));
        formulario.reset();
        await carregarChamados();
        avisar("Chamado aberto.");
    }));

    const assinaturas = listar("assinaturas", () => rota("assinaturas"), ["Criação", "Ativação", "Cancelamento"],
        item => [dataPainel(item.criadaEm), dataPainel(item.ativadaEm), dataPainel(item.canceladaEm)]);
    const cobrancas = listar("cobrancas", () => rota("cobrancas"), ["Vencimento", "Valor", "Situação"],
        item => [dataPainel(item.vencimento), moeda.format(item.valor), rotulo(item.situacaoPagamento)]);
    const agendamentos = listar("agendamentos-nota", () => rota("agendamentos-nota"), ["Dia", "Valor", "Situação"],
        item => [item.diaDoMes ?? "Último dia", moeda.format(item.valor), item.pausadoEm ? "Pausado" : "Programado"],
        (item, destino, atualizar) => {
            descrever(destino, [["Dia", item.diaDoMes ?? "Último dia"], ["Valor", moeda.format(item.valor)],
                ["Situação", item.pausadoEm ? "Pausado" : "Programado"]]);
            botaoAcao(destino, item.pausadoEm ? "Retomar" : "Pausar", async () => {
                await requisitar(rota(`agendamentos-nota/${item.id}/pausa`), "PATCH", { pausar: !item.pausadoEm });
                await atualizar();
                avisar("Agendamento atualizado.");
            });
        });

    return {
        procuracoes: listar("procuracoes", () => rota("procuracoes"), ["Finalidade", "Confirmada", "Validade", "Revogada"],
            item => [rotulo(item.finalidade), dataPainel(item.confirmadaEm), dataPainel(item.validaAte), dataPainel(item.revogadaEm)]),
        notas: carregarNotas,
        receitas: listar("receitas", () => rota("receitas"), ["Início", "Fim", "Origem", "Valor"],
            item => [dataPainel(item.inicioPeriodo), dataPainel(item.fimPeriodo), rotulo(item.origem), moeda.format(item.valor)]),
        documentos: listar("documentos", () => rota("documentos"), ["Documento", "Guardado em"],
            item => [item.nomeArquivo, dataPainel(item.guardadoEm)],
            (item, destino) => {
                descrever(destino, [["Nome", item.nomeArquivo], ["Tipo", item.tipoConteudo],
                    ["Guardado em", dataPainel(item.guardadoEm)]]);
                botaoAcao(destino, "Baixar arquivo", () => baixarDocumento(rota(`documentos/${item.id}/arquivo`)));
            }),
        avisos: carregarAvisos,
        "declaracoes-anuais": listar("declaracoes-anuais", () => rota("declaracoes-anuais"),
            ["Ano", "Faturamento", "Teve empregado", "Entregue em"], item => [
                item.anoReferencia, moeda.format(item.faturamentoDeclarado), item.teveEmpregado ? "Sim" : "Não",
                dataPainel(item.transmitidaEm)
            ]),
        conta: () => Promise.all([agendamentos(), assinaturas(), cobrancas()]),
        chamados: carregarChamados
    };
}

export function prepararAreasOperacao() {
    const prefixo = "/api/operacao/mei/";
    const buscar = porId("buscar-clientes");
    let busca = "";
    const carregarClientes = listar("clientes", () => prefixo + `clientes?busca=${encodeURIComponent(busca)}`,
        ["Empresa", "CNPJ", "Titular", "E-mail"], item => [item.razaoSocial, item.cnpj, item.titular, item.email],
        async (item, destino) => {
            const ficha = await requisitar(prefixo + "clientes/" + item.id);
            descrever(destino, [["Empresa", ficha.cliente.razaoSocial], ["CNPJ", ficha.cliente.cnpj],
                ["Titular", ficha.cliente.titular], ["Abertura", dataPainel(ficha.cliente.dataAbertura)],
                ["Notas autorizadas", ficha.notas], ["Avisos pendentes", ficha.avisosPendentes],
                ["Registros de autorização", ficha.autorizacoes], ["Chamados", ficha.chamados]]);
        });
    buscar.addEventListener("submit", lidar(async () => {
        busca = buscar.elements.busca.value.trim();
        await carregarClientes();
    }));
    return {
        clientes: carregarClientes,
        "das-atrasado": listar("das-atrasado", () => prefixo + "das-atrasado",
            ["Empresa", "CNPJ", "Competência", "Vencimento", "Valor"],
            item => [item.empresa, item.cnpj, dataPainel(item.competencia), dataPainel(item.vencimento), moeda.format(item.valor)]),
        "notas-rejeitadas": listar("notas-rejeitadas", () => prefixo + "notas-rejeitadas",
            ["Empresa", "CNPJ", "Tomador", "Prestação", "Valor"],
            item => [item.empresa, item.cnpj, item.tomador, dataPainel(item.prestacao), moeda.format(item.valor)]),
        chamados: chamados(() => prefixo + "chamados", true),
        encaminhamentos: listar("encaminhamentos", () => prefixo + "encaminhamentos",
            ["Nome", "Contato", "Motivo", "Registrado", "Consentimento"],
            item => [item.nome, item.email, item.motivo, dataPainel(item.registradoEm), item.autorizado ? "Sim" : "Não"]),
        usuarios: listar("usuarios", () => prefixo + "usuarios-internos", ["Nome", "E-mail", "Situação"],
            item => [item.nome, item.email, item.desativadoEm ? "Desativado" : "Ativo"]),
        regras: async () => {
            const regras = await requisitar(prefixo + "regras-painel");
            const { lista } = elementosConsulta("regras");
            lista.replaceChildren();
            descrever(lista, [["Revisão", regras.revisao], ["Aviso do limite", `${regras.percentualAvisoFaturamento}%`],
                ["Vencimento nominal do DAS", `Dia ${regras.diaVencimentoDas}`],
                ["Aviso da assinatura", `${regras.diasAvisoAssinatura} dias`]]);
            const anos = Object.entries(regras.anosFiscais);
            const quadro = elemento("div");
            tabela(quadro, ["Ano", "Limite anual", "Limite mensal no ano de abertura", "Máximo de empregados"], anos,
                ([ano, regra]) => [ano, moeda.format(regra.limiteAnualFaturamento),
                    moeda.format(regra.limiteMensalAnoAbertura), regra.maximoEmpregados], null, "", 1, null, Infinity);
            lista.append(quadro);
        }
    };
}
