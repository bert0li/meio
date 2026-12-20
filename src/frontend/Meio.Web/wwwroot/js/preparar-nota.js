import { agruparAcoes, criarJanela } from "./janelas-painel.js";
import { dataPainel, descrever } from "./consultas-painel.js";
import { lidar, moeda, requisitar } from "./recursos-painel.js";

const porId = (id) => document.getElementById(id);
const tamanhoPagina = 20;
const dataBrasil = new Intl.DateTimeFormat("sv-SE", { timeZone: "America/Sao_Paulo" });

function prepararSeletor(cadastro, rota, obterRotulo) {
    const bloco = document.querySelector(`[data-cadastro-nota="${cadastro}"]`);
    const campoBusca = bloco.querySelector("[data-busca-cadastro]");
    const campo = bloco.querySelector("select");
    const estado = bloco.querySelector("[data-aviso-cadastro]");
    const paginacao = bloco.querySelector("[data-paginacao-cadastro]");
    const anterior = bloco.querySelector("[data-pagina-anterior]");
    const proxima = bloco.querySelector("[data-proxima-pagina]");
    let selecao;
    let paginaAtual = 1;
    let buscaAtual = "";
    let sequencia = 0;
    let opcoes = [];

    campo.addEventListener("change", () => {
        selecao = opcoes.find((item) => item.id === campo.value);
    });

    async function consultar(pagina = 1) {
        const busca = pagina === 1 ? campoBusca.value.trim() : buscaAtual;
        const parametros = new URLSearchParams({ busca, pagina });
        const consulta = ++sequencia;
        const destino = rota("");
        const encontrados = await requisitar(`${destino}preparacao-nota/${cadastro}?${parametros}`);
        if (consulta !== sequencia || destino !== rota("")) {
            return;
        }

        paginaAtual = pagina;
        buscaAtual = busca;
        opcoes = encontrados;
        if (selecao && !encontrados.some((item) => item.id === selecao.id)) {
            opcoes = [selecao, ...encontrados];
        }
        campo.replaceChildren(new Option("Selecione", ""), ...opcoes.map((item) =>
            new Option(obterRotulo(item), item.id)));
        campo.value = selecao?.id ?? "";
        estado.textContent = encontrados.length ? "" : "Nenhum resultado para esta busca.";
        estado.hidden = encontrados.length > 0;
        paginacao.hidden = pagina === 1 && encontrados.length < tamanhoPagina;
        anterior.disabled = pagina === 1;
        proxima.disabled = encontrados.length < tamanhoPagina;
        bloco.querySelector("[data-pagina-atual]").textContent = `Página ${pagina}`;
    }

    const buscar = lidar(() => consultar());
    bloco.querySelector("[data-buscar-cadastro]").addEventListener("click", buscar);
    campoBusca.addEventListener("keydown", (evento) => {
        if (evento.key === "Enter" && !evento.isComposing) {
            void buscar(evento);
        }
    });
    anterior.addEventListener("click", lidar(() => consultar(paginaAtual - 1)));
    proxima.addEventListener("click", lidar(() => consultar(paginaAtual + 1)));

    return {
        consultar,
        selecionado: () => selecao,
        selecionar(item) {
            selecao = item;
        },
        limpar() {
            sequencia++;
            selecao = undefined;
            campoBusca.value = "";
            campo.replaceChildren(new Option("Selecione", ""));
            estado.hidden = true;
            paginacao.hidden = true;
        }
    };
}

export function prepararTelaNota(rota, abrirAba) {
    const formulario = porId("formulario-preparar-nota");
    const revisao = porId("revisao-preparar-nota");
    const resultado = porId("resultado-preparar-nota");
    const confirmar = porId("confirmar-preparacao-nota");
    const corrigir = porId("corrigir-preparacao-nota");
    const campos = formulario.elements;
    const modoSimulado = formulario.dataset.nfseSimulada === "true";
    const dadosServico = porId("dados-servico-nota");
    const tomadores = prepararSeletor("tomadores", rota, (item) => `${item.nome} · ${item.cnpj}`);
    const servicos = prepararSeletor("servicos", rota, (item) => item.nome);
    let empresaAtual;
    let pedido;
    let tentativa;
    let finalidadeSalva;
    let agendaEditada;
    let atualizarAgenda;
    const fluxo = porId("fluxo-preparar-nota");
    const janela = criarJanela("Preparar NFS-e", fluxo, { tamanho: "ampla" });
    fluxo.hidden = false;
    agruparAcoes(formulario);
    porId("abrir-preparacao-nota").addEventListener("click", lidar(async evento => {
        const disparador = evento.currentTarget;
        if (agendaEditada) {
            limpar();
        }
        janela.definirTitulo("Preparar NFS-e");
        await carregar();
        janela.abrir({ disparador });
    }));

    function alternarFinalidade() {
        const agendar = campos.finalidade.value === "agendamento";
        for (const rotulo of formulario.querySelectorAll(
            "[data-campo-rascunho], [data-campo-agendamento], [data-regra-prestacao], [data-dia-prestacao]")) {
            const exibir = rotulo.hasAttribute("data-campo-rascunho") ? !agendar
                : rotulo.hasAttribute("data-dia-prestacao") ? agendar && campos.regraPrestacao.value === "DiaFixo"
                    : agendar;
            rotulo.hidden = !exibir;
            rotulo.querySelector("input, select, textarea").disabled = !exibir;
        }
    }

    function limpar() {
        pedido = undefined;
        tentativa = undefined;
        agendaEditada = undefined;
        atualizarAgenda = undefined;
        campos.finalidade.disabled = false;
        formulario.reset();
        campos.dataPrestacao.max = dataBrasil.format(new Date());
        campos.dataPrestacao.value = campos.dataPrestacao.max;
        dadosServico.hidden = true;
        formulario.hidden = false;
        revisao.hidden = true;
        resultado.hidden = true;
        tomadores.limpar();
        servicos.limpar();
        alternarFinalidade();
    }

    async function carregar() {
        if (empresaAtual !== rota("")) {
            empresaAtual = rota("");
            limpar();
        }
        await Promise.all([tomadores.consultar(), servicos.consultar()]);
    }

    campos.finalidade.addEventListener("change", alternarFinalidade);
    campos.regraPrestacao?.addEventListener("change", alternarFinalidade);
    campos.servicoPrestadoId.addEventListener("change", () => {
        const servico = servicos.selecionado();
        if (servico) {
            campos.descricao.value = servico.descricao ?? "";
            campos.valor.value = servico.valorPadrao ?? "";
            dadosServico.textContent = `Tributação ${servico.codigoTributacaoNacional} · Município IBGE ${servico.codigoMunicipio}`;
        }
        dadosServico.hidden = !servico;
    });

    formulario.addEventListener("submit", lidar(async () => {
        const tomador = tomadores.selecionado();
        const servico = servicos.selecionado();
        const agendar = campos.finalidade.value === "agendamento";
        const emitir = campos.finalidade.value === "emitir";
        const valor = campos.valor.valueAsNumber;
        const descricao = campos.descricao.value.trim();
        if (!tomador || !servico || !Number.isSafeInteger(Math.round(valor * 100)) || !formulario.checkValidity()
            || (!agendar && !descricao)) {
            throw new Error("Confira o tomador, o serviço, o valor e os dados da nota.");
        }

        const dados = { tomadorId: tomador.id, servicoPrestadoId: servico.id, valor };
        if (agendar) {
            dados.diaDoMes = campos.diaDoMes.value === "ultimo" ? null : Number(campos.diaDoMes.value);
            if (modoSimulado) {
                dados.regraPrestacao = campos.regraPrestacao.value;
                dados.diaPrestacao = dados.regraPrestacao === "DiaFixo" ? campos.diaPrestacao.valueAsNumber : null;
            }
            if (agendaEditada) {
                dados.revisao = agendaEditada.revisao;
            }
        } else {
            dados.dataPrestacao = campos.dataPrestacao.value;
            dados.descricao = descricao;
        }

        const caminho = rota(agendar ? "agendamentos-nota" : "pedidos-nota");
        const assinatura = caminho + JSON.stringify(dados);
        if (tentativa?.assinatura !== assinatura) {
            tentativa = { assinatura, id: crypto.randomUUID() };
        }

        pedido = { caminho, agendar, emitir, dados, metodo: "POST" };
        if (agendar && modoSimulado) {
            pedido.caminho = rota(`nfse-simulada/agendamentos/${agendaEditada?.id ?? tentativa.id}`);
            pedido.metodo = agendaEditada ? "PATCH" : "POST";
        } else {
            pedido.dados[agendar ? "identificadorPedido" : "chaveIdempotencia"] = tentativa.id;
        }
        const resumo = porId("dados-revisao-nota");
        resumo.replaceChildren();
        descrever(resumo, [
            ["Tomador", `${tomador.nome} · ${tomador.cnpj}`],
            ["Serviço", servico.nome],
            ["Tributação nacional", servico.codigoTributacaoNacional],
            ["Município (IBGE)", servico.codigoMunicipio],
            ["Valor", moeda.format(valor)],
            ...(agendar
                ? [["Recorrência", dados.diaDoMes == null ? "Último dia do mês" : `Dia ${dados.diaDoMes} de cada mês`]]
                : [["Data da prestação", dataPainel(dados.dataPrestacao)], ["Descrição", descricao]])
        ]);
        if (agendar && modoSimulado) {
            const regra = dados.regraPrestacao === "DiaFixo" ? `Dia ${dados.diaPrestacao}`
                : dados.regraPrestacao === "UltimoDia" ? "Último dia do mês" : "Dia programado para envio";
            descrever(resumo, [["Regra da data da prestação", regra]]);
        }
        if (!agendar) {
            await mostrarEfeitoNaNota(resumo, dados);
        }
        confirmar.textContent = agendar
            ? (agendaEditada ? "Salvar alterações" : modoSimulado ? "Autorizar agendamento simulado" : "Registrar agendamento")
            : emitir ? "Confirmar emissão simulada" : "Salvar rascunho";
        formulario.hidden = true;
        revisao.hidden = false;
        revisao.querySelector("h3").focus();
    }));

    corrigir.addEventListener("click", () => {
        revisao.hidden = true;
        formulario.hidden = false;
        campos.finalidade.focus();
    });

    async function mostrarEfeitoNaNota(resumo, dados) {
        const hoje = dataBrasil.format(new Date());
        if (dados.dataPrestacao.slice(0, 7) < hoje.slice(0, 7)) {
            const opcao = document.createElement("label");
            opcao.className = "meio-opcao";
            const marcar = document.createElement("input");
            marcar.type = "checkbox";
            marcar.dataset.confirmaMesAnterior = "";
            const texto = document.createElement("span");
            texto.textContent = "Esta nota é de um serviço de mês anterior e conta no faturamento daquele mês.";
            opcao.append(marcar, texto);
            resumo.append(opcao);
        }
        const situacao = await requisitar(rota("painel/resumo")).catch(() => null);
        if (situacao?.limite && Number(dados.dataPrestacao.slice(0, 4)) === situacao.ano) {
            const total = situacao.receitaRegistrada + dados.valor;
            const percentual = (total / situacao.limite * 100).toLocaleString("pt-BR", { maximumFractionDigits: 1 });
            const efeito = document.createElement("p");
            efeito.textContent = `Com esta nota, o faturamento do ano vai a ${moeda.format(total)}, `
                + `ou ${percentual}% do limite.`;
            resumo.append(efeito);
        }
    }

    confirmar.addEventListener("click", lidar(async () => {
        const envio = pedido;
        const mesAnterior = porId("dados-revisao-nota").querySelector("[data-confirma-mes-anterior]");
        if (mesAnterior && !mesAnterior.checked) {
            throw new Error("Confirme que a nota é de um serviço de mês anterior para continuar.");
        }
        if (mesAnterior) {
            envio.dados.confirmaMesAnterior = true;
        }
        corrigir.disabled = true;
        try {
            const salvo = await requisitar(envio.caminho, envio.metodo, envio.dados);
            if (pedido !== envio || empresaAtual !== rota("")) {
                return;
            }
            if (envio.emitir) {
                await requisitar(rota(`nfse-simulada/pedidos/${salvo.id}/confirmar`), "POST");
                if (pedido !== envio || empresaAtual !== rota("")) {
                    return;
                }
            }

            finalidadeSalva = envio.agendar ? "conta" : "notas";
            porId("titulo-resultado-nota").textContent = envio.agendar
                ? (agendaEditada ? "Alterações registradas" : "Agendamento registrado")
                : envio.emitir ? "Emissão simulada solicitada" : "Rascunho salvo";
            porId("texto-resultado-nota").textContent = envio.agendar
                ? (modoSimulado ? "Acompanhe o agendamento, as autorizações e o teste de envio em Conta."
                    : "Consulte ou pause o agendamento em Conta. O envio automático ainda está indisponível.")
                : envio.emitir ? "Acompanhe a nota em Notas. A emissão é apenas de teste."
                    : "Consulte o rascunho em Notas.";
            porId("consultar-preparacao-nota").textContent = envio.agendar ? "Consultar agendamentos" : "Consultar notas";
            revisao.hidden = true;
            resultado.hidden = false;
            porId("titulo-resultado-nota").focus();
            await atualizarAgenda?.();
        } finally {
            corrigir.disabled = false;
        }
    }));

    porId("consultar-preparacao-nota").addEventListener("click", lidar(() => {
        janela.fechar();
        return abrirAba(finalidadeSalva);
    }));
    porId("reiniciar-preparacao-nota").addEventListener("click", lidar(async () => {
        limpar();
        janela.definirTitulo("Preparar NFS-e");
        await carregar();
        campos.finalidade.focus();
    }));
    for (const botao of document.querySelectorAll("[data-abrir-cadastro]")) {
        botao.addEventListener("click", lidar(() => {
            janela.fechar();
            return abrirAba(botao.dataset.abrirCadastro);
        }));
    }

    async function editarAgendamento(item, disparador, atualizar) {
        await carregar();
        limpar();
        const [tomador, servico] = await Promise.all([
            requisitar(rota(`tomadores/${item.tomadorId}`)),
            requisitar(rota(`servicos/${item.servicoPrestadoId}`))
        ]);
        agendaEditada = item;
        atualizarAgenda = atualizar;
        campos.finalidade.value = "agendamento";
        campos.finalidade.disabled = true;
        campos.valor.value = item.valor;
        campos.diaDoMes.value = item.diaDoMes ?? "ultimo";
        campos.regraPrestacao.value = item.regraPrestacao ?? "DiaDoEnvio";
        campos.diaPrestacao.value = item.diaPrestacao ?? "";
        tomadores.selecionar(tomador);
        servicos.selecionar(servico);
        alternarFinalidade();
        await carregar();
        janela.definirTitulo("Editar agendamento");
        janela.abrir({ disparador, foco: campos.valor });
    }

    return { editarAgendamento };
}
