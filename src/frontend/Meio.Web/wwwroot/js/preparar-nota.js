import { dataPainel, descrever } from "./consultas-painel.js";
import { lidar, moeda, requisitar } from "./painel.js";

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
    const dadosServico = porId("dados-servico-nota");
    const tomadores = prepararSeletor("tomadores", rota, (item) => `${item.nome} · ${item.cnpj}`);
    const servicos = prepararSeletor("servicos", rota, (item) => item.nome);
    let empresaAtual;
    let pedido;
    let tentativa;
    let finalidadeSalva;

    function alternarFinalidade() {
        const agendar = campos.finalidade.value === "agendamento";
        for (const rotulo of formulario.querySelectorAll("[data-campo-rascunho], [data-campo-agendamento]")) {
            rotulo.hidden = rotulo.hasAttribute("data-campo-rascunho") ? agendar : !agendar;
            rotulo.querySelector("input, select, textarea").disabled = rotulo.hidden;
        }
    }

    function limpar() {
        pedido = undefined;
        tentativa = undefined;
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
    campos.servicoPrestadoId.addEventListener("change", () => {
        const servico = servicos.selecionado();
        if (servico) {
            campos.descricao.value = servico.descricao ?? "";
            campos.valor.value = servico.valorPadrao ?? "";
            dadosServico.textContent = `Tributação ${servico.codigoTributacaoNacional} · Município IBGE ${servico.codigoMunicipio}`;
        }
        dadosServico.hidden = !servico;
    });

    formulario.addEventListener("submit", lidar(() => {
        const tomador = tomadores.selecionado();
        const servico = servicos.selecionado();
        const agendar = campos.finalidade.value === "agendamento";
        const valor = campos.valor.valueAsNumber;
        const descricao = campos.descricao.value.trim();
        if (!tomador || !servico || !Number.isSafeInteger(Math.round(valor * 100)) || !formulario.checkValidity()
            || (!agendar && !descricao)) {
            throw new Error("Confira o tomador, o serviço, o valor e os dados da nota.");
        }

        const dados = { tomadorId: tomador.id, servicoPrestadoId: servico.id, valor };
        if (agendar) {
            dados.diaDoMes = campos.diaDoMes.value === "ultimo" ? null : Number(campos.diaDoMes.value);
        } else {
            dados.dataPrestacao = campos.dataPrestacao.value;
            dados.descricao = descricao;
        }

        const caminho = rota(agendar ? "agendamentos-nota" : "pedidos-nota");
        const assinatura = caminho + JSON.stringify(dados);
        if (tentativa?.assinatura !== assinatura) {
            tentativa = { assinatura, id: crypto.randomUUID() };
        }

        pedido = { caminho, agendar, dados };
        pedido.dados[agendar ? "identificadorPedido" : "chaveIdempotencia"] = tentativa.id;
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
        confirmar.textContent = agendar ? "Registrar agendamento" : "Salvar rascunho";
        formulario.hidden = true;
        revisao.hidden = false;
        revisao.querySelector("h2").focus();
    }));

    corrigir.addEventListener("click", () => {
        revisao.hidden = true;
        formulario.hidden = false;
        campos.finalidade.focus();
    });

    confirmar.addEventListener("click", lidar(async () => {
        const envio = pedido;
        corrigir.disabled = true;
        try {
            await requisitar(envio.caminho, "POST", envio.dados);
            if (pedido !== envio || empresaAtual !== rota("")) {
                return;
            }

            finalidadeSalva = envio.agendar ? "conta" : "notas";
            porId("titulo-resultado-nota").textContent = envio.agendar ? "Agendamento registrado" : "Rascunho salvo";
            porId("texto-resultado-nota").textContent = envio.agendar
                ? "Consulte ou pause o agendamento em Conta. O envio automático ainda está indisponível."
                : "Consulte o rascunho em Notas. Nenhuma nota foi enviada ao emissor nacional.";
            porId("consultar-preparacao-nota").textContent = envio.agendar ? "Consultar agendamentos" : "Consultar notas";
            revisao.hidden = true;
            resultado.hidden = false;
            porId("titulo-resultado-nota").focus();
        } finally {
            corrigir.disabled = false;
        }
    }));

    porId("consultar-preparacao-nota").addEventListener("click", lidar(() => abrirAba(finalidadeSalva)));
    porId("reiniciar-preparacao-nota").addEventListener("click", lidar(async () => {
        limpar();
        await carregar();
        campos.finalidade.focus();
    }));
    for (const botao of document.querySelectorAll("[data-abrir-cadastro]")) {
        botao.addEventListener("click", lidar(() => abrirAba(botao.dataset.abrirCadastro)));
    }

    return carregar;
}
