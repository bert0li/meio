import { prepararJanelaFormulario } from "./janelas-painel.js";
import { prepararDeclaracaoAnual, prepararReceitas } from "./receitas-titular.js";
import {
    avisar, cnpjFormatado, confirmarAcao, elemento, lidar, moeda, numeroCurto, requisitar, tabela
} from "./recursos-painel.js";

const estados = {
    Rascunho: "Rascunho", NaFila: "Na fila", Autorizado: "Autorizada", Rejeitado: "Rejeitada",
    ResultadoIncerto: "Resultado em verificação", EnvioCancelado: "Envio cancelado",
    RevisarPrestacao: "Revisar prestação", AguardandoAutorizacao: "Aguardando autorização",
    Aberto: "Aberto", EmAtendimento: "Em atendimento", AguardandoCliente: "Aguardando o cliente",
    Resolvido: "Resolvido", NotaFiscal: "Nota fiscal", FaturamentoAnterior: "Faturamento anterior",
    ReceitaExterna: "Receita externa", EmissaoNotaFiscal: "Emissão de NFS-e",
    ConsultaPagamentoDas: "Consulta de pagamento do DAS", Autorizacao: "Autorização",
    Cancelamento: "Cancelamento", Substituicao: "Substituição", Cancelado: "Cancelada",
    Informativo: "Informativo", Atencao: "Atenção", Critico: "Crítico"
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

export function botaoAcao(destino, titulo, acao) {
    const botao = elemento("button", titulo, "botao botao-contorno");
    botao.type = "button";
    botao.addEventListener("click", lidar(acao));
    destino.append(botao);
}

export function listar(chave, caminho, cabecalhos, projetar, abrir) {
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
        tabela(lista, cabecalhos, itens, projetar, abrir && (async (item, disparador) => {
            const consulta = ++geracao;
            detalhe.replaceChildren();
            detalhe.hidden = false;
            await abrir(item, detalhe, (manter) => carregar(pagina, manter), disparador);
            if (consulta === geracao) {
                detalhe.scrollIntoView({ block: "nearest" });
            }
        }), "Consultar", pagina, carregar);
    };
    return carregar;
}

export async function baixarDocumento(rota) {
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
            const abrirResposta = elemento("button", "Responder", "botao");
            abrirResposta.type = "button";
            destino.append(abrirResposta);
            abrirResposta.addEventListener("click", () => {
                const janela = prepararJanelaFormulario("Responder ao chamado", formulario, null, { temporaria: true });
                janela.abrir({ foco: campo });
            });
            formulario.addEventListener("submit", lidar(async () => {
                await requisitar(caminho + "/mensagens", "POST", { mensagem: campo.value });
                formulario.closest("dialog").close();
                await exibir(item, destino, atualizar);
                await atualizar(true);
                avisar("Resposta registrada.");
            }));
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
            botaoAcao(destino, "Alterar situação", () => {
                const janela = prepararJanelaFormulario("Alterar situação do chamado", formulario, null,
                    { temporaria: true });
                janela.abrir({ foco: escolha });
            });
            formulario.addEventListener("submit", lidar(async () => {
                await requisitar(caminho, "PATCH", { situacao: escolha.value });
                formulario.closest("dialog").close();
                await atualizar();
                avisar("Situação registrada.");
            }));
        }
    };
}

const chamados = (base, operacao) => listar("chamados", base, ["Assunto", "Abertura", "Situação"],
    item => [item.assunto, dataPainel(item.abertoEm), rotulo(item.situacao)], conversa(base, operacao));

export function prepararAreasTitular(rota, conta, editarAgendamento) {
    const modoSimulado = porId("formulario-preparar-nota").dataset.nfseSimulada === "true";
    const carregarNotas = listar("notas", () => {
        const situacao = porId("filtro-notas").value;
        return rota("painel/notas" + (situacao ? `?situacao=${encodeURIComponent(situacao)}` : ""));
    }, ["Emissão", "Prestação", "Tomador", "Número", "Valor", "Situação"],
    item => [dataPainel(item.emitidaEm), dataPainel(item.prestacao), item.tomador, numeroCurto(item.numero),
        moeda.format(item.valor), rotulo(item.situacao) + (item.simulada ? " · teste" : "")],
    async (item, destino, atualizar) => {
        descrever(destino, [["Número", item.numero], ["Tomador", item.tomador], ["Descrição", item.descricao],
            ["Valor", moeda.format(item.valor)], ["Emissão", dataPainel(item.emitidaEm)],
            ["Prestação", dataPainel(item.prestacao)], ["Solicitação", dataPainel(item.solicitadoEm)],
            [item.simulada ? "Identificador de teste" : "Chave de acesso", item.chaveAcesso],
            ...(item.motivoRejeicao ? [["Motivo da rejeição", item.motivoRejeicao]] : []),
            ...(item.canceladaEm ? [["Cancelada em", dataPainel(item.canceladaEm)],
                ["Motivo do cancelamento", item.motivoCancelamento]] : [])]);
        if (item.simulada) {
            destino.append(elemento("p", "Emissão simulada, sem validade fiscal."));
        }
        if (modoSimulado) {
            acoesNotaSimulada(item, destino, atualizar, rota);
        }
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
        ["Data", "Importância", "Aviso"], item => [dataPainel(item.geradoEm), rotulo(item.gravidade), item.mensagem],
        (item, destino) => {
            descrever(destino, [["Data", dataPainel(item.geradoEm)], ["Importância", rotulo(item.gravidade)],
                ["Aviso", item.mensagem]]);
            const aba = item.atalho && document.querySelector(`[data-aba="${item.atalho}"]`);
            if (aba) {
                botaoAcao(destino, "Abrir tela relacionada", () => aba.click());
            }
        });
    const receitas = prepararReceitas(rota);
    porId("filtro-notas").addEventListener("change", lidar(() => carregarNotas()));
    porId("filtro-avisos").addEventListener("change", lidar(() => carregarAvisos()));
    descrever(porId("resumo-conta"), [["Nome", conta.nome], ["E-mail", conta.email]]);
    const carregarChamados = chamados(() => rota("chamados"), false);
    const formularioChamado = porId("abrir-chamado");
    const janelaChamado = prepararJanelaFormulario("Abrir chamado", formularioChamado, porId("novo-chamado"));
    formularioChamado.addEventListener("submit", lidar(async (evento) => {
        const formulario = evento.currentTarget;
        await requisitar(rota("chamados"), "POST", Object.fromEntries(new FormData(formulario)));
        formulario.reset();
        janelaChamado.fechar();
        await carregarChamados();
        avisar("Chamado aberto.");
    }));

    const assinaturas = listar("assinaturas", () => rota("assinaturas"), ["Criação", "Ativação", "Cancelamento"],
        item => [dataPainel(item.criadaEm), dataPainel(item.ativadaEm), dataPainel(item.canceladaEm)]);
    const cobrancas = listar("cobrancas", () => rota("cobrancas"), ["Vencimento", "Valor", "Situação"],
        item => [dataPainel(item.vencimento), moeda.format(item.valor), rotulo(item.situacaoPagamento)]);
    const estadoAgenda = item => item.pausadoEm ? "Pausado"
        : item.reautorizacaoPendente ? "Aguardando autorização" : "Programado";
    const agendamentos = listar("agendamentos-nota", () => rota("agendamentos-nota"), ["Dia", "Valor", "Situação"],
        item => [item.diaDoMes ?? "Último dia", moeda.format(item.valor),
            estadoAgenda(item) + (item.inicioSimulacao ? " · teste" : "")],
        (item, destino, atualizar) => {
            descrever(destino, [["Dia do envio", item.diaDoMes ?? "Último dia"], ["Valor", moeda.format(item.valor)],
                ["Situação", estadoAgenda(item)],
                ...(item.regraPrestacao ? [["Regra da prestação", item.regraPrestacao === "DiaFixo"
                    ? `Dia ${item.diaPrestacao}` : item.regraPrestacao === "UltimoDia"
                        ? "Último dia do mês" : "Dia programado para envio"]] : [])]);
            if (modoSimulado) {
                const caminho = rota(`nfse-simulada/agendamentos/${item.id}`);
                botaoAcao(destino, item.inicioSimulacao ? "Editar agendamento" : "Configurar simulação",
                    evento => editarAgendamento(item, evento.currentTarget, () => atualizar(true)));
                if (item.reautorizacaoPendente) {
                    botaoAcao(destino, "Autorizar próximos envios", () => {
                        confirmarAcao("Autorizar próximos envios",
                            "A autorização vale para futuras ocorrências. Cada nota retida exige confirmação.",
                            "Autorizar", () => requisitar(caminho + "/autorizar", "POST", { revisao: item.revisao }),
                            async () => {
                                await atualizar();
                                avisar("Próximos envios autorizados. Notas retidas precisam de confirmação própria.");
                            });
                    });
                }
                if (item.inicioSimulacao && !item.pausadoEm) {
                    botaoAcao(destino, "Simular ocorrência", async () => {
                        const resultado = await requisitar(caminho + "/simular", "POST");
                        avisar(`Ocorrência simulada · ${rotulo(resultado.situacao)}. Consulte em Notas.`);
                    });
                }
            }
            const acao = item.pausadoEm ? "Retomar" : "Pausar";
            botaoAcao(destino, acao, () => {
                confirmarAcao(`${acao} agendamento`, "A mudança vale apenas para este agendamento.", acao,
                    () => requisitar(rota(`agendamentos-nota/${item.id}/pausa`), "PATCH", { pausar: !item.pausadoEm }),
                    async () => {
                        await atualizar();
                        avisar("Agendamento atualizado.");
                    });
            });
        });

    return {
        procuracoes: listar("procuracoes", () => rota("procuracoes"), ["Finalidade", "Confirmada", "Validade", "Revogada"],
            item => [rotulo(item.finalidade), dataPainel(item.confirmadaEm), dataPainel(item.validaAte), dataPainel(item.revogadaEm)]),
        notas: carregarNotas,
        receitas: receitas.carregar,
        documentos: listar("documentos", () => rota("documentos"), ["Documento", "Guardado em"],
            item => [item.nomeArquivo, dataPainel(item.guardadoEm)],
            (item, destino) => {
                descrever(destino, [["Nome", item.nomeArquivo], ["Tipo", item.tipoConteudo],
                    ["Guardado em", dataPainel(item.guardadoEm)]]);
                botaoAcao(destino, "Baixar arquivo", () => baixarDocumento(rota(`documentos/${item.id}/arquivo`)));
            }),
        avisos: carregarAvisos,
        "declaracoes-anuais": prepararDeclaracaoAnual(rota, baixarDocumento),
        conta: () => Promise.all([agendamentos(), assinaturas(), cobrancas()]),
        chamados: carregarChamados
    };
}

export function prepararAreasOperacao(atualizarPermissoes) {
    const prefixo = "/api/operacao/mei/";
    const buscar = porId("buscar-clientes");
    let busca = "";
    const carregarClientes = listar("clientes", () => prefixo + `clientes?busca=${encodeURIComponent(busca)}`,
        ["Empresa", "CNPJ", "Titular", "E-mail"],
        item => [item.razaoSocial, cnpjFormatado(item.cnpj), item.titular, item.email],
        (item, destino) => exibirFicha(prefixo, item.id, destino));
    buscar.addEventListener("submit", lidar(async () => {
        busca = buscar.elements.busca.value.trim();
        await carregarClientes();
    }));
    const abrirFicha = (item, destino) => exibirFicha(prefixo, item.empresaId, destino);
    const alertas = listar("alertas", () => prefixo + `carteira-alertas?tipo=${porId("filtro-alertas").value}`,
        ["Empresa", "CNPJ", "Situação"], item => [item.empresa, cnpjFormatado(item.cnpj), item.detalhe], abrirFicha);
    porId("filtro-alertas").addEventListener("change", lidar(() => alertas()));
    const revisao = listar("receitas-revisao", () => prefixo + "receitas-revisao",
        ["Empresa", "CNPJ", "Tomador", "Prestação", "Emissão", "Valor"],
        item => [item.empresa, cnpjFormatado(item.cnpj), item.tomador, dataPainel(item.dataPrestacao),
            dataPainel(item.dataEmissaoNota), moeda.format(item.valor)],
        (item, destino, atualizar) => {
            descrever(destino, [["Empresa", item.empresa], ["CNPJ", cnpjFormatado(item.cnpj)],
                ["Tomador", item.tomador], ["Prestação do serviço", dataPainel(item.dataPrestacao)],
                ["Emissão da nota", dataPainel(item.dataEmissaoNota)],
                ["Mês em que conta no faturamento", dataPainel(item.dataReceita)], ["Valor", moeda.format(item.valor)]]);
            botaoAcao(destino, "Concluir revisão", () => confirmarAcao("Concluir revisão",
                "A revisão fica registrada e o aviso do cliente é encerrado.", "Concluir",
                () => requisitar(prefixo + `clientes/${item.empresaId}/receitas/${item.id}/revisao`, "POST"),
                async () => {
                    await atualizar();
                    avisar("Revisão registrada.");
                }));
        });
    const entreAnos = listar("receitas-entre-anos", () => prefixo + "receitas-entre-anos",
        ["Empresa", "CNPJ", "Origem", "Período", "Valor"],
        item => [item.empresa, cnpjFormatado(item.cnpj), rotulo(item.origem),
            `${dataPainel(item.inicioPeriodo)} a ${dataPainel(item.fimPeriodo)}`, moeda.format(item.valor)]);
    return {
        clientes: carregarClientes,
        alertas,
        "receitas-revisao": () => Promise.all([revisao(), entreAnos()]),
        "das-atrasado": listar("das-atrasado", () => prefixo + "das-atrasado",
            ["Empresa", "CNPJ", "Competência", "Vencimento", "Dias de atraso", "Valor"],
            item => [item.empresa, cnpjFormatado(item.cnpj), competenciaPorExtenso(item.competencia),
                dataPainel(item.vencimento), item.diasAtraso, moeda.format(item.valor)]),
        "notas-rejeitadas": listar("notas-rejeitadas", () => prefixo + "notas-rejeitadas",
            ["Empresa", "CNPJ", "Tomador", "Prestação", "Valor", "Motivo"],
            item => [item.empresa, cnpjFormatado(item.cnpj), item.tomador, dataPainel(item.prestacao),
                moeda.format(item.valor), item.motivo]),
        chamados: chamados(() => prefixo + "chamados", true),
        encaminhamentos: listar("encaminhamentos", () => prefixo + "encaminhamentos",
            ["Nome", "Contato", "Motivo", "Registrado", "Consentimento"],
            item => [item.nome, item.email, item.motivo, dataPainel(item.registradoEm), item.autorizado ? "Sim" : "Não"]),
        usuarios: prepararOperadores(prefixo + "usuarios-internos", atualizarPermissoes),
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

function prepararOperadores(rota, atualizarPermissoes) {
    function exibirFormulario(operador, atualizar, disparador) {
        const formulario = porId("modelo-formulario-operador").content.firstElementChild.cloneNode(true);
        const caminho = operador ? `${rota}/${operador.id}` : rota;
        formulario.elements.nome.value = operador?.nome ?? "";
        formulario.elements.email.value = operador?.email ?? "";
        formulario.elements.email.readOnly = Boolean(operador);
        formulario.elements.ehAdm.checked = Boolean(operador?.ehAdm);
        formulario.querySelector("[type=submit]").textContent = operador ? "Salvar alterações" : "Enviar link de ativação";
        const janela = prepararJanelaFormulario(operador ? "Editar operador" : "Cadastrar operador",
            formulario, null, { temporaria: true });

        async function atualizarLista() {
            if (!operador || await atualizarPermissoes()) {
                await atualizar();
            }
        }

        formulario.addEventListener("submit", lidar(async () => {
            const dados = { nome: formulario.elements.nome.value, ehAdm: formulario.elements.ehAdm.checked };
            if (!operador) {
                dados.email = formulario.elements.email.value;
            }
            await requisitar(caminho, operador ? "PATCH" : "POST", dados);
            try {
                await atualizarLista();
            } finally {
                janela.fechar();
            }
            avisar(operador ? "Operador atualizado." : "Operador cadastrado. Ele pode ativar o acesso por e-mail.");
        }));
        if (operador) {
            botaoAcao(formulario.querySelector(".meio-janela-acoes"), "Inativar operador", () => {
                confirmarAcao("Inativar operador", `A inativação encerra o acesso de ${operador.nome} ao Meio.`,
                    "Confirmar inativação", () => requisitar(caminho, "DELETE"), async () => {
                        try {
                            await atualizarLista();
                        } finally {
                            janela.fechar();
                        }
                        avisar("Operador inativado.");
                    });
            });
        }
        janela.abrir({ disparador, foco: formulario.elements.nome });
    }

    const carregar = listar("usuarios", () => rota, ["Nome", "E-mail", "Administrador", "Situação"],
        item => [item.nome, item.email, item.ehAdm ? "Sim" : "Não",
            item.desativadoEm ? "Inativo" : item.emailConfirmadoEm ? "Ativo" : "Aguardando ativação"],
        (item, destino, atualizar, disparador) => {
            if (item.desativadoEm) {
                descrever(destino, [["Nome", item.nome], ["E-mail", item.email],
                    ["Inativado em", dataPainel(item.desativadoEm)]]);
                return;
            }
            destino.hidden = true;
            exibirFormulario(item, atualizar, disparador);
        });
    porId("novo-operador").addEventListener("click", () => exibirFormulario(null, carregar, porId("novo-operador")));
    return carregar;
}

function acoesNotaSimulada(item, destino, atualizar, rota) {
    const caminho = rota(`nfse-simulada/pedidos/${item.id}`);
    const retida = item.simulada && ["AguardandoAutorizacao", "RevisarPrestacao"].includes(item.situacao);
    if (retida) {
        const formulario = elemento("form");
        const rotuloData = elemento("label", "Data da prestação");
        const campo = elemento("input");
        campo.type = "date";
        campo.required = true;
        campo.value = item.prestacao;
        campo.max = new Intl.DateTimeFormat("sv-SE", { timeZone: "America/Sao_Paulo" }).format(new Date());
        rotuloData.append(campo);
        const salvar = elemento("button", "Salvar data", "botao botao-contorno");
        salvar.type = "submit";
        formulario.append(rotuloData, salvar);
        formulario.addEventListener("submit", lidar(async () => {
            await requisitar(caminho + "/prestacao", "PATCH", { dataPrestacao: campo.value });
            formulario.closest("dialog").close();
            await atualizar();
            avisar("Data salva. Abra a nota novamente para confirmar o envio simulado.");
        }));
        botaoAcao(destino, "Corrigir data da prestação", () => {
            const janela = prepararJanelaFormulario("Corrigir data da prestação", formulario, null,
                { temporaria: true });
            janela.abrir({ foco: campo });
        });
    }

    if (item.simulada && item.situacao === "Autorizado") {
        const formulario = elemento("form");
        const rotuloMotivo = elemento("label", "Motivo do cancelamento");
        const motivo = elemento("textarea");
        motivo.required = true;
        motivo.maxLength = 500;
        rotuloMotivo.append(motivo);
        const enviar = elemento("button", "Cancelar nota simulada", "botao");
        enviar.type = "submit";
        formulario.append(elemento("p", "A nota sai do faturamento do mês da emissão. O histórico continua "
            + "disponível. Esta ação vale só para a simulação."), rotuloMotivo, enviar);
        formulario.addEventListener("submit", lidar(async () => {
            await requisitar(caminho + "/cancelamento", "POST", { motivo: motivo.value.trim() });
            formulario.closest("dialog").close();
            await atualizar();
            avisar("Nota cancelada na simulação.");
        }));
        botaoAcao(destino, "Cancelar nota", () => {
            prepararJanelaFormulario("Cancelar nota", formulario, null, { temporaria: true }).abrir({ foco: motivo });
        });
    }

    if (item.situacao === "Rascunho" || item.simulada && (item.situacao === "AguardandoAutorizacao"
        || item.situacao === "RevisarPrestacao" && item.dataPrestacaoCorrigida)) {
        botaoAcao(destino, "Confirmar envio simulado", () => {
            confirmarAcao("Confirmar envio simulado", "A nota será enviada apenas no ambiente de simulação.",
                "Confirmar envio", () => requisitar(caminho + "/confirmar", "POST"), async () => {
                    await atualizar();
                    avisar("Emissão simulada solicitada.");
                });
        });
    }
}

const formatoCompetencia = new Intl.DateTimeFormat("pt-BR", { month: "long", year: "numeric", timeZone: "UTC" });

/** Competência por extenso, por exemplo "outubro de 2026". */
export const competenciaPorExtenso = (valor) => !valor ? "—"
    : formatoCompetencia.format(new Date(valor.slice(0, 7) + "-01T00:00:00Z"));

const faixas = {
    BelowWarning: "Abaixo de 80%", Warning: "Atenção (80% ou mais)", AboveLimit: "Acima do limite",
    AboveExcessThreshold: "Acima de 120% do limite"
};
const situacoesDas = {
    AwaitingOfficialGuide: "Aguardando guia oficial", Open: "Em aberto", DueToday: "Vence hoje",
    PastDueWithoutConfirmation: "Vencido sem pagamento confirmado", PaymentConfirmed: "Pago"
};

/** Ficha do cliente: faturamento, DAS, procurações, empregados, avisos e ações da operação. */
async function exibirFicha(prefixo, empresaId, destino) {
    const base = prefixo + "clientes/" + empresaId;
    const ficha = await requisitar(base);
    const faturamento = ficha.faturamento;
    destino.replaceChildren();
    descrever(destino, [["Empresa", ficha.cliente.razaoSocial], ["CNPJ", cnpjFormatado(ficha.cliente.cnpj)],
        ["Titular", ficha.cliente.titular], ["Abertura", dataPainel(ficha.cliente.dataAbertura)],
        ...(faturamento ? [[`Faturado em ${faturamento.ano}`, moeda.format(faturamento.faturado)],
            ["Limite do ano", faturamento.limite == null ? "—" : moeda.format(faturamento.limite)],
            ["Percentual do limite", faturamento.percentual == null ? "—"
                : `${faturamento.percentual.toLocaleString("pt-BR", { maximumFractionDigits: 1 })}%`],
            ["Faixa", faixas[faturamento.faixa] ?? faturamento.faixa ?? "—"]] : []),
        ["Empregados declarados", ficha.empregadosDeclarados ?? "—"],
        ["Notas autorizadas", ficha.notas], ["Avisos pendentes", ficha.avisosPendentes],
        ["Chamados", ficha.chamados],
        ...(ficha.dataBaixa ? [["Baixa do CNPJ", dataPainel(ficha.dataBaixa)]] : []),
        ...(ficha.dataSaidaMei ? [["Saída do MEI", dataPainel(ficha.dataSaidaMei)]] : [])]);

    const das = ficha.dasEmAberto ?? [];
    destino.append(elemento("h3", "DAS em aberto"));
    const quadroDas = elemento("div");
    tabela(quadroDas, ["Competência", "Vencimento", "Situação", "Valor"], das,
        item => [competenciaPorExtenso(item.competencia), dataPainel(item.vencimento), situacoesDas[item.situacao] ?? item.situacao,
            item.valor == null ? "—" : moeda.format(item.valor)], null, "", 1, null, Infinity);
    destino.append(quadroDas);

    destino.append(elemento("h3", "Procurações"));
    const quadroProcuracoes = elemento("div");
    tabela(quadroProcuracoes, ["Finalidade", "Confirmada", "Validade", "Revogada", "Referência"],
        ficha.procuracoes ?? [], item => [rotulo(item.finalidade), dataPainel(item.confirmadaEm),
            dataPainel(item.validaAte), dataPainel(item.revogadaEm), item.referencia],
        (item) => confirmarAcao("Revogar procuração",
            "A emissão automática de notas fica suspensa até o registro de uma procuração válida.", "Revogar",
            () => requisitar(`${base}/procuracoes/${item.id}/revogacao`, "POST"), async () => {
                await exibirFicha(prefixo, empresaId, destino);
                avisar("Revogação registrada.");
            }), "Revogar", 1, null, Infinity);
    for (const linha of quadroProcuracoes.querySelectorAll("tbody tr")) {
        if ((ficha.procuracoes ?? [])[linha.sectionRowIndex]?.revogadaEm) {
            linha.querySelector(".meio-coluna-acoes")?.replaceChildren();
        }
    }
    destino.append(quadroProcuracoes);
    botaoAcao(destino, "Registrar procuração", () => {
        const formulario = porId("modelo-procuracao").content.firstElementChild.cloneNode(true);
        const janela = prepararJanelaFormulario("Registrar procuração", formulario, null, { temporaria: true });
        formulario.elements.confirmadaEm.max = new Intl.DateTimeFormat("sv-SE", { timeZone: "America/Sao_Paulo" })
            .format(new Date());
        formulario.addEventListener("submit", lidar(async () => {
            const campos = formulario.elements;
            await requisitar(base + "/procuracoes", "POST", {
                finalidade: campos.finalidade.value, confirmadaEm: campos.confirmadaEm.value,
                validaAte: campos.validaAte.value || null, referencia: campos.referencia.value.trim()
            });
            janela.fechar();
            await exibirFicha(prefixo, empresaId, destino);
            avisar("Procuração registrada.");
        }));
        janela.abrir({ foco: formulario.elements.finalidade });
    });
    botaoAcao(destino, "Registrar baixa ou saída do MEI", () => {
        const formulario = porId("modelo-situacao-mei").content.firstElementChild.cloneNode(true);
        formulario.elements.dataBaixa.value = ficha.dataBaixa ?? "";
        formulario.elements.dataSaidaMei.value = ficha.dataSaidaMei ?? "";
        const janela = prepararJanelaFormulario("Baixa ou saída do MEI", formulario, null, { temporaria: true });
        formulario.addEventListener("submit", lidar(async () => {
            await requisitar(base + "/situacao-mei", "PATCH", {
                dataBaixa: formulario.elements.dataBaixa.value || null,
                dataSaidaMei: formulario.elements.dataSaidaMei.value || null
            });
            janela.fechar();
            await exibirFicha(prefixo, empresaId, destino);
            avisar("Situação registrada.");
        }));
        janela.abrir({ foco: formulario.elements.dataBaixa });
    });

    destino.append(elemento("h3", "Avisos pendentes"));
    const quadroAvisos = elemento("div");
    const encerraveis = ["tomador-unico", "transicao-2026", "declaracao-retificacao", "nota-mes-diferente",
        "contribuicao-patronal"];
    tabela(quadroAvisos, ["Data", "Importância", "Aviso"], ficha.avisos ?? [],
        item => [dataPainel(item.geradoEm), rotulo(item.gravidade), item.mensagem],
        (item) => confirmarAcao("Encerrar aviso", "O aviso sai do painel do cliente.", "Encerrar",
            () => requisitar(`${base}/avisos/${item.id}/encerramento`, "POST"), async () => {
                await exibirFicha(prefixo, empresaId, destino);
                avisar("Aviso encerrado.");
            }), "Encerrar", 1, null, Infinity);
    for (const linha of quadroAvisos.querySelectorAll("tbody tr")) {
        if (!encerraveis.includes((ficha.avisos ?? [])[linha.sectionRowIndex]?.codigo)) {
            linha.querySelector(".meio-coluna-acoes")?.replaceChildren();
        }
    }
    destino.append(quadroAvisos);
}
