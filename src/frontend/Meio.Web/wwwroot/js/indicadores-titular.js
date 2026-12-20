import { dataPainel } from "./consultas-painel.js";
import { elemento, lidar, moeda, requisitar } from "./recursos-painel.js";

const porId = (id) => document.getElementById(id);
const percentual = new Intl.NumberFormat("pt-BR", { maximumFractionDigits: 1 });
const compacto = new Intl.NumberFormat("pt-BR", { notation: "compact", maximumFractionDigits: 1 });
const nomesMeses = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];

// As cores do gráfico vêm dos tokens de meio.css, para acompanhar o tema claro ou escuro.
function coresGrafico() {
    const estilo = getComputedStyle(document.documentElement);
    const token = (nome) => estilo.getPropertyValue(nome).trim();
    return {
        notas: token("--grafico-notas"),
        outras: token("--grafico-outras"),
        referencia: token("--grafico-texto"),
        grade: token("--grafico-grade"),
        texto: token("--grafico-texto"),
        borda: token("--grafico-borda"),
        superficie: token("--superficie"),
        linha: token("--linha-forte"),
        textoForte: token("--texto")
    };
}

const faixas = {
    BelowWarning: {
        classe: "faixa-normal",
        texto: "Dentro do limite anual. Continue acompanhando a cada nova nota."
    },
    Warning: {
        classe: "faixa-atencao",
        texto: "Atenção: o faturamento passou de 80% do limite anual. Planeje as próximas notas com a folga indicada."
    },
    AboveLimit: {
        classe: "faixa-excesso",
        texto: "O faturamento passou do limite anual. Fale com a equipe contábil."
    },
    AboveExcessThreshold: {
        classe: "faixa-critica",
        texto: "O faturamento passou do limite anual em mais de 20%. Fale com a equipe contábil."
    }
};

const situacoesDas = {
    AwaitingOfficialGuide: ["Aguardando a guia oficial", "status-blue"],
    Open: ["Em aberto", "status-yellow"],
    DueToday: ["Vence hoje", "status-yellow"],
    PastDueWithoutConfirmation: ["Vencido sem pagamento confirmado", "status-red"],
    PaymentConfirmed: ["Pagamento confirmado", "status-green"]
};

const situacoesAgenda = {
    Paused: "Pausado",
    AuthorizationRequired: "Falta a procuração para emissão",
    AccountAccessRequired: "Acesso da conta pendente",
    Scheduled: "Programado",
    LateExecutionRequiresReview: "Envio atrasado, requer revisão",
    ServiceDateRequiresReview: "Data da prestação requer revisão",
    ReadyForReview: "Pronto para revisão"
};

let graficoAtual;
let rotaAtual;
let mesesAtividade = 12;
let observadorTamanho;
let ultimoGrafico;

window.addEventListener("meio-tema", () => {
    if (graficoAtual && ultimoGrafico) {
        graficoAtual.setOption(opcoesGrafico(...ultimoGrafico), true);
    }
});

/** Preenche os indicadores do titular a partir do resumo do painel. */
export async function carregarIndicadoresTitular(rota, resumo) {
    rotaAtual = rota;
    porId("indicadores-titular").hidden = false;
    mesesAtividade = resumo.projecao?.mesesAtividade ?? 12;
    preencherFaturamento(resumo);
    prepararSeletorAno(resumo.ano);
    const [indicadores] = await Promise.all([
        requisitar(rota("painel/indicadores")),
        carregarGrafico(resumo.ano)
    ]);
    preencherIndicadores(indicadores);
}

function preencherFaturamento(resumo) {
    porId("rotulo-faturado").textContent = `Faturado em ${resumo.ano}`;
    porId("valor-faturado").textContent = moeda.format(resumo.receitaRegistrada);
    porId("detalhe-faturado").textContent = resumo.percentual == null
        ? "Ano sem limite configurado"
        : `${percentual.format(resumo.percentual)}% do limite de ${moeda.format(resumo.limite)}`;

    const projecao = resumo.projecao;
    porId("valor-projecao").textContent = projecao ? moeda.format(projecao.faturamentoProjetado) : "—";
    porId("detalhe-projecao").textContent = projecao
        ? `Estimativa pela média dos meses (${projecao.mesesDecorridos} `
            + `${projecao.mesesDecorridos === 1 ? "mês" : "meses"}) · `
            + `${percentual.format(projecao.percentualProjetado)}% do limite`
        : "Sem parâmetros para projetar";
    porId("valor-folga").textContent = projecao ? moeda.format(projecao.folgaAteLimite) : "—";
    porId("detalhe-folga").textContent = !projecao ? ""
        : "Estimativa pela média dos meses · " + detalheFolga(projecao);

    const barra = porId("barra-limite");
    const medidor = porId("medidor-limite");
    const faixa = faixas[resumo.faixa] ?? faixas.BelowWarning;
    const valor = Math.min(resumo.percentual ?? 0, 120);
    barra.style.width = `${(valor / 120) * 100}%`;
    medidor.className = `progress-thin meio-medidor-barra ${faixa.classe}`;
    medidor.setAttribute("aria-valuenow", String(Math.round(valor)));
    medidor.setAttribute("aria-valuetext", resumo.percentual == null
        ? "Sem limite configurado"
        : `${percentual.format(resumo.percentual)}% do limite anual`);
    porId("texto-limite").textContent = resumo.limite == null
        ? "Não há limite configurado para este ano nas regras do Meio."
        : resumo.mensagemExcesso ?? faixa.texto;
    const encaminhar = porId("encaminhar-excesso");
    encaminhar.hidden = !resumo.mensagemExcesso;
    encaminhar.onclick = () => porId("abrir-encaminhamento")?.click();
    porId("texto-limite").className = `meio-texto-limite ${faixa.classe}`;
    const cobertura = porId("cobertura-limite");
    cobertura.textContent = resumo.coberturaCompleta ? "Dados completos do ano" : "Dados parciais do ano";
    cobertura.className = `status ${resumo.coberturaCompleta ? "status-green" : "status-yellow"}`;
    const informar = porId("informar-faturamento-anterior");
    informar.hidden = resumo.coberturaCompleta;
    informar.onclick = () => {
        document.querySelector('[data-aba="receitas"]')?.click();
        porId("novo-faturamento-anterior")?.click();
    };
    cobertura.title = resumo.coberturaCompleta
        ? "O faturamento registrado cobre o ano desde janeiro ou desde a abertura."
        : "Falta informar o faturamento anterior ao uso do Meio. O total mostra só o que está registrado.";
}

function detalheFolga(projecao) {
    if (projecao.mesesRestantes === 0) {
        return "Ano encerrado";
    }
    const partes = [projecao.mesesRestantes === 1
        ? "Disponível até o fim deste mês"
        : `${moeda.format(projecao.folgaMensalAteLimite)} por mês até dezembro`];
    if (projecao.folgaAteAviso > 0) {
        partes.push(`${moeda.format(projecao.folgaAteAviso)} até 80%`);
    }
    return partes.join(" · ");
}

function prepararSeletorAno(anoAtual) {
    const seletor = porId("ano-faturamento");
    if (seletor.options.length === 0) {
        for (const ano of [anoAtual, anoAtual - 1]) {
            seletor.append(new Option(String(ano), String(ano)));
        }
        seletor.addEventListener("change", lidar(() => carregarGrafico(Number(seletor.value))));
    }
    seletor.value = String(anoAtual);
}

async function carregarGrafico(ano) {
    const [serie, echarts] = await Promise.all([
        requisitar(rotaAtual(`painel/faturamento-mensal?ano=${ano}`)),
        import("../lib/echarts/echarts-meio.min.js")
    ]);
    const alvo = porId("grafico-faturamento");
    const notas = serie.meses.map((item) => item.notas);
    const outras = serie.meses.map((item) => item.outrasReceitas);
    const total = notas.reduce((soma, valor, indice) => soma + valor + outras[indice], 0);
    const referencia = serie.limite == null ? null : serie.limite / mesesAtividade;
    alvo.setAttribute("aria-label", `Faturamento mensal de ${ano}: total de ${moeda.format(total)}`
        + (referencia == null ? "" : `, limite mensal médio de ${moeda.format(referencia)}`));

    graficoAtual ??= echarts.init(alvo, null, { renderer: "canvas" });
    ultimoGrafico = [notas, outras, referencia];
    graficoAtual.setOption(opcoesGrafico(notas, outras, referencia), true);
    observadorTamanho ??= new ResizeObserver(() => graficoAtual?.resize());
    observadorTamanho.observe(alvo);

    porId("nota-grafico").textContent = [
        "Notas pela data de emissão; nota emitida em mês posterior ao do serviço conta na data do serviço. "
            + "Notas emitidas até 2026, pela data do serviço.",
        referencia == null ? "" : `Linha tracejada: limite mensal médio (${moeda.format(referencia)}).`,
        serie.semMesDefinido > 0
            ? `${moeda.format(serie.semMesDefinido)} informados por período, sem mês definido, entram só no total.`
            : ""
    ].filter(Boolean).join(" ");
    preencherTabela(serie);
}

function opcoesGrafico(notas, outras, referencia) {
    const cores = coresGrafico();
    const serieBarra = (nome, dados, cor) => ({
        name: nome,
        type: "bar",
        stack: "faturamento",
        data: dados,
        barMaxWidth: 28,
        itemStyle: { color: cor, borderColor: cores.borda, borderWidth: 1, borderRadius: [2, 2, 0, 0] },
        emphasis: { focus: "series" }
    });
    const series = [serieBarra("Notas", notas, cores.notas), serieBarra("Outras receitas", outras, cores.outras)];
    if (referencia != null) {
        series[0].markLine = {
            silent: true,
            symbol: "none",
            lineStyle: { color: cores.referencia, type: "dashed", width: 1 },
            label: { show: false },
            data: [{ yAxis: referencia }]
        };
    }
    return {
        animation: !matchMedia("(prefers-reduced-motion: reduce)").matches,
        aria: { enabled: false },
        textStyle: { fontFamily: "Inter, sans-serif", color: cores.texto },
        grid: { left: 8, right: 8, top: 36, bottom: 4, containLabel: true },
        legend: { top: 0, left: 0, itemWidth: 12, itemHeight: 12, textStyle: { color: cores.texto } },
        tooltip: {
            // O modo richText desenha a dica no canvas e respeita a CSP sem estilos inline.
            renderMode: "richText",
            backgroundColor: cores.superficie,
            borderColor: cores.linha,
            textStyle: { color: cores.textoForte },
            trigger: "axis",
            axisPointer: { type: "shadow" },
            valueFormatter: (valor) => moeda.format(valor ?? 0)
        },
        xAxis: {
            type: "category",
            data: nomesMeses,
            axisTick: { show: false },
            axisLine: { lineStyle: { color: cores.grade } },
            axisLabel: { color: cores.texto }
        },
        yAxis: {
            type: "value",
            splitLine: { lineStyle: { color: cores.grade } },
            axisLabel: { color: cores.texto, formatter: (valor) => compacto.format(valor) }
        },
        series
    };
}

function preencherTabela(serie) {
    const destino = porId("tabela-faturamento");
    destino.replaceChildren();
    const grade = elemento("table", undefined, "table meio-tabela");
    const cabecalho = elemento("tr");
    for (const titulo of ["Mês", "Notas", "Outras receitas", "Total"]) {
        const celula = elemento("th", titulo);
        celula.scope = "col";
        cabecalho.append(celula);
    }
    const corpo = elemento("tbody");
    for (const item of serie.meses) {
        const linha = elemento("tr");
        linha.append(elemento("th", `${nomesMeses[item.mes - 1]}/${serie.ano}`), elemento("td", moeda.format(item.notas)),
            elemento("td", moeda.format(item.outrasReceitas)),
            elemento("td", moeda.format(item.notas + item.outrasReceitas)));
        corpo.append(linha);
    }
    const thead = elemento("thead");
    thead.append(cabecalho);
    grade.append(thead, corpo);
    const quadro = elemento("div", undefined, "meio-grade-tabela");
    quadro.append(grade);
    destino.append(quadro);
}

function preencherIndicadores(dados) {
    const notas = dados.notas;
    porId("valor-notas-mes").textContent = String(notas.quantidadeMes);
    porId("detalhe-notas-mes").textContent = `${moeda.format(notas.valorMes)} no mês · ${notas.quantidadeAno} no ano`;

    const conta = dados.conta;
    const faixaConta = porId("faixa-conta");
    faixaConta.hidden = !conta.aviso;
    faixaConta.textContent = conta.suspensao
        ? `A mensalidade do Meio está atrasada há ${conta.diasAtraso} dias. A emissão automática e os agendamentos `
            + "ficam suspensos até a regularização. Consulta e documentos continuam disponíveis."
        : `A mensalidade do Meio está atrasada há ${conta.diasAtraso} dias. Regularize em Conta para evitar a `
            + "suspensão da emissão automática.";

    preencherDas(dados.das);
    preencherDeclaracao(dados.declaracao);
    preencherNotas(notas, dados.proximaNota);
    preencherTomadores(dados.maioresTomadores);
}

function situacao(texto, classe) {
    return elemento("span", texto, `status ${classe}`);
}

function lista(destino, pares) {
    destino.replaceChildren();
    const dl = elemento("dl", undefined, "dados");
    for (const [chave, valor] of pares) {
        const dd = elemento("dd");
        if (valor instanceof Node) {
            dd.append(valor);
        } else {
            dd.textContent = valor ?? "—";
        }
        dl.append(elemento("dt", chave), dd);
    }
    destino.append(dl);
}

function preencherDas(das) {
    const [texto, classe] = situacoesDas[das.situacao] ?? [das.situacao, "status-blue"];
    const [ano, mes] = das.competencia.split("-");
    lista(porId("dados-das"), [
        ["Competência", `${mes}/${ano}`],
        ["Valor", das.valor == null ? "Aguardando a guia" : moeda.format(das.valor)],
        ["Vencimento", dataPainel(das.vencimento)],
        ["Situação", situacao(texto, classe)]
    ]);
    if (!das.procuracaoValida) {
        porId("dados-das").append(elemento("p",
            "Falta autorizar o Meio na Receita para consultar a guia e o pagamento. Veja Procurações.",
            "meio-alerta-cartao"));
    }
}

function preencherDeclaracao(declaracao) {
    const cartao = porId("cartao-declaracao");
    if (!declaracao) {
        cartao.classList.remove("meio-destaque");
        porId("dados-declaracao").replaceChildren(elemento("p",
            "A empresa abriu neste ano. A primeira declaração anual será a deste ano, entregue até maio do ano seguinte.",
            "meio-vazio"));
        return;
    }
    cartao.classList.toggle("meio-destaque", declaracao.emDestaque);
    const pares = [
        ["Ano de referência", String(declaracao.anoReferencia)],
        ["Prazo", dataPainel(declaracao.prazo)],
        ["Situação", declaracao.transmitida
            ? situacao("Transmitida", "status-green")
            : declaracao.diasRestantes >= 0
                ? situacao(`Pendente · ${declaracao.diasRestantes} dias para o prazo`,
                    declaracao.diasRestantes <= 30 ? "status-red" : "status-yellow")
                : situacao("Prazo encerrado sem transmissão registrada", "status-red")],
        ["Faturamento registrado no Meio", moeda.format(declaracao.faturamentoRegistrado)]
    ];
    if (declaracao.faturamentoDeclarado != null) {
        pares.push(["Faturamento declarado", moeda.format(declaracao.faturamentoDeclarado)]);
    }
    lista(porId("dados-declaracao"), pares);
    if (declaracao.faturamentoDeclarado != null
        && declaracao.faturamentoDeclarado !== declaracao.faturamentoRegistrado) {
        porId("dados-declaracao").append(elemento("p",
            "O valor declarado difere do registrado no Meio. Confira com a contabilidade se há retificação a fazer.",
            "meio-alerta-cartao"));
    }
}

function preencherNotas(notas, proxima) {
    const pares = [
        ["Autorizadas no ano", `${notas.quantidadeAno} · ${moeda.format(notas.valorAno)}`],
        ["Rejeitadas para corrigir", notas.rejeitadas > 0
            ? situacao(String(notas.rejeitadas), "status-red") : "0"],
        ["Aguardando sua ação", notas.aguardandoTitular > 0
            ? situacao(String(notas.aguardandoTitular), "status-yellow") : "0"],
        ["Próxima nota agendada", proxima
            ? `${dataPainel(proxima.data)} · ${proxima.tomador} · ${moeda.format(proxima.valor)}`
            : "Nenhum agendamento"]
    ];
    if (proxima) {
        const pendente = proxima.reautorizacaoPendente;
        pares.push(["Situação do agendamento", situacao(
            pendente ? "Aguardando nova autorização" : situacoesAgenda[proxima.situacao] ?? proxima.situacao,
            pendente || proxima.situacao !== "Scheduled" ? "status-yellow" : "status-green")]);
    }
    lista(porId("dados-notas"), pares);
}

function preencherTomadores(tomadores) {
    const destino = porId("dados-tomadores");
    destino.replaceChildren();
    if (tomadores.length === 0) {
        destino.append(elemento("p", "Ainda não há notas autorizadas neste ano.", "meio-vazio"));
        return;
    }
    const itens = elemento("ul", undefined, "meio-lista-tomadores");
    for (const tomador of tomadores) {
        const item = elemento("li");
        const topo = elemento("div", undefined, "meio-tomador-topo");
        topo.append(elemento("span", tomador.tomador, "meio-tomador-nome"),
            elemento("span", `${percentual.format(tomador.percentual)}% · ${moeda.format(tomador.valor)}`));
        const barra = elemento("div", undefined, "progress-thin");
        const preenchimento = elemento("div", undefined, "bar meio-barra-tomador");
        preenchimento.style.width = `${Math.min(100, tomador.percentual)}%`;
        barra.append(preenchimento);
        item.append(topo, barra);
        itens.append(item);
    }
    destino.append(itens, elemento("p",
        "Participação no valor das notas autorizadas no ano. Indicador de gestão, sem efeito fiscal direto.",
        "stat-subtext"));
}
