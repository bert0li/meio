import { prepararJanelaFormulario } from "./janelas-painel.js";
import { botaoAcao, dataPainel, descrever, listar } from "./consultas-painel.js";
import { avisar, confirmarAcao, elemento, lerAnexo, lidar, moeda, requisitar } from "./recursos-painel.js";

const porId = (id) => document.getElementById(id);
const origens = {
    NotaFiscal: "Nota fiscal", FaturamentoAnterior: "Faturamento anterior", ReceitaExterna: "Receita sem nota"
};
const tiposCliente = { PessoaFisica: "Pessoa física", PessoaJuridica: "Empresa" };
const situacoesDeclaracao = { NoPrazo: "No prazo", EmAtraso: "Em atraso", Entregue: "Entregue" };
const hoje = () => new Intl.DateTimeFormat("sv-SE", { timeZone: "America/Sao_Paulo" }).format(new Date());

function periodo(item) {
    return item.inicioPeriodo === item.fimPeriodo
        ? dataPainel(item.inicioPeriodo)
        : `${dataPainel(item.inicioPeriodo)} a ${dataPainel(item.fimPeriodo)}`;
}

function situacaoReceita(item) {
    return item.estornado ? "Estornada (nota cancelada)" : item.revisaoPendente ? "Em revisão pela equipe" : "Registrada";
}

function clonar(modelo) {
    return porId(modelo).content.firstElementChild.cloneNode(true);
}

/** Tela Receitas: total do ano no topo, lista da data mais recente para a mais antiga e lançamentos manuais. */
export function prepararReceitas(rota) {
    const carregarTotal = async () => {
        const { ano, total } = await requisitar(rota("receitas/total"));
        porId("total-receitas-ano").textContent = `${moeda.format(total)} em ${ano}`;
    };

    const carregarLista = listar("receitas", () => rota("receitas"), ["Data", "Origem", "Descrição", "Valor", "Situação"],
        item => [periodo(item), origens[item.origem] ?? item.origem,
            item.descricao ?? (item.numeroNota ? `Nota ${item.numeroNota}` : "—"), moeda.format(item.valor),
            situacaoReceita(item)],
        (item, destino, atualizar) => {
            descrever(destino, [["Origem", origens[item.origem] ?? item.origem], ["Período", periodo(item)],
                ["Valor", moeda.format(item.valor)], ["Descrição", item.descricao],
                ["Tipo de cliente", tiposCliente[item.tipoCliente]],
                ...(item.origem === "NotaFiscal" ? [["Número da nota", item.numeroNota],
                    ["Emissão da nota", dataPainel(item.dataEmissaoNota)],
                    ["Prestação do serviço", dataPainel(item.dataPrestacao)]] : []),
                ["Situação", situacaoReceita(item)]]);
            if (!item.editavel) {
                return;
            }
            botaoAcao(destino, "Editar", () => abrirFormulario(item, async () => {
                await atualizar();
                await carregarTotal();
            }));
            botaoAcao(destino, "Excluir", () => confirmarAcao("Excluir lançamento",
                "O lançamento sai do faturamento do ano. A exclusão fica registrada no histórico.", "Excluir",
                () => requisitar(rota(`receitas/${item.id}`), "DELETE"), async () => {
                    await atualizar();
                    await carregarTotal();
                    avisar("Lançamento excluído.");
                }));
        });

    const carregar = () => Promise.all([carregarTotal(), carregarLista()]);

    function abrirFormulario(item, concluir, origem = item?.origem, disparador = null) {
        const semNota = origem === "ReceitaExterna";
        const formulario = clonar(semNota ? "modelo-receita-sem-nota" : "modelo-faturamento-anterior");
        const campos = formulario.elements;
        const mesUnico = item && item.inicioPeriodo.slice(0, 7) === item.fimPeriodo.slice(0, 7)
            && item.inicioPeriodo.endsWith("-01");
        if (semNota) {
            campos.data.max = hoje();
            campos.data.value = item?.inicioPeriodo ?? "";
            campos.descricao.value = item?.descricao ?? "";
            campos.tipoCliente.value = item?.tipoCliente ?? "PessoaJuridica";
        } else {
            campos.mes.max = hoje().slice(0, 7);
            const alternar = () => {
                const unico = campos.semDivisao.checked;
                formulario.querySelector("[data-periodo]").hidden = !unico;
                campos.mes.closest("label").hidden = unico;
                campos.mes.required = !unico;
                campos.inicio.required = campos.fim.required = unico;
            };
            campos.semDivisao.addEventListener("change", alternar);
            if (item) {
                campos.semDivisao.checked = !mesUnico;
                campos.mes.value = item.inicioPeriodo.slice(0, 7);
                campos.inicio.value = item.inicioPeriodo;
                campos.fim.value = item.fimPeriodo;
            }
            alternar();
        }
        campos.valor.value = item?.valor ?? "";

        const titulo = (item ? "Editar " : "") + (semNota ? "receita sem nota" : "faturamento anterior");
        const janela = prepararJanelaFormulario(titulo.charAt(0).toUpperCase() + titulo.slice(1), formulario, null,
            { temporaria: true });
        formulario.addEventListener("submit", lidar(async () => {
            const dados = { origem, valor: Number(campos.valor.value) };
            if (semNota) {
                Object.assign(dados, { inicioPeriodo: campos.data.value, fimPeriodo: campos.data.value,
                    descricao: campos.descricao.value.trim(), tipoCliente: campos.tipoCliente.value });
            } else if (campos.semDivisao.checked) {
                Object.assign(dados, { inicioPeriodo: campos.inicio.value, fimPeriodo: campos.fim.value });
            } else {
                const [ano, mes] = campos.mes.value.split("-").map(Number);
                const ultimo = new Date(Date.UTC(ano, mes, 0)).toISOString().slice(0, 10);
                Object.assign(dados, { inicioPeriodo: `${campos.mes.value}-01`,
                    fimPeriodo: ultimo > hoje() ? hoje() : ultimo });
            }
            await requisitar(item ? rota(`receitas/${item.id}`) : rota("receitas"), item ? "PUT" : "POST", dados);
            janela.fechar();
            await concluir();
            avisar(item ? "Lançamento atualizado." : "Lançamento registrado.");
        }));
        janela.abrir({ disparador, foco: formulario.querySelector("input:not([type=checkbox])") });
    }

    for (const [botao, origem] of [["nova-receita-sem-nota", "ReceitaExterna"],
        ["novo-faturamento-anterior", "FaturamentoAnterior"]]) {
        porId(botao).addEventListener("click", () => abrirFormulario(null, carregar, origem, porId(botao)));
    }

    return { carregar, abrirFaturamentoAnterior: () => porId("novo-faturamento-anterior").click() };
}

/** Tela Declaração anual: uma linha por ano e registro da entrega feita fora do Meio. */
export function prepararDeclaracaoAnual(rota, baixarDocumento) {
    return listar("declaracoes-anuais", () => rota("declaracoes-anuais/situacao"),
        ["Ano", "Receita total", "Teve empregado", "Prazo", "Situação"],
        item => [item.anoReferencia, moeda.format(item.receitaTotal),
            item.teveEmpregado == null ? "—" : item.teveEmpregado ? "Sim" : "Não", dataPainel(item.prazo),
            situacoesDeclaracao[item.situacao] ?? item.situacao],
        (item, destino, atualizar) => {
            descrever(destino, [["Ano", item.anoReferencia], ["Receita total", moeda.format(item.receitaTotal)],
                ["Prazo", dataPainel(item.prazo)], ["Situação", situacoesDeclaracao[item.situacao]],
                ["Entregue em", dataPainel(item.entregueEm)],
                ...(item.fimPeriodoMei ? [["Fim do período como MEI", dataPainel(item.fimPeriodoMei)]] : [])]);
            if (item.orientacao) {
                destino.append(elemento("p", item.orientacao));
            }
            if (item.reciboId) {
                botaoAcao(destino, "Baixar recibo", () => baixarDocumento(rota(`documentos/${item.reciboId}/arquivo`)));
            }
            if (item.situacao === "Entregue") {
                return;
            }
            botaoAcao(destino, "Registrar entrega feita fora do Meio", () => {
                const formulario = clonar("modelo-entrega-declaracao");
                const campos = formulario.elements;
                campos.anoReferencia.value = item.anoReferencia;
                campos.dataEntrega.max = hoje();
                campos.teveEmpregado.value = String(item.teveEmpregado ?? false);
                const janela = prepararJanelaFormulario(`Registrar entrega da declaração de ${item.anoReferencia}`,
                    formulario, null, { temporaria: true });
                formulario.addEventListener("submit", lidar(async () => {
                    const recibo = await lerAnexo(campos.recibo);
                    await requisitar(rota("declaracoes-anuais/entrega"), "POST", {
                        anoReferencia: item.anoReferencia, dataEntrega: campos.dataEntrega.value,
                        teveEmpregado: campos.teveEmpregado.value === "true", recibo
                    });
                    janela.fechar();
                    await atualizar();
                    avisar("Entrega registrada.");
                }));
                janela.abrir({ foco: campos.dataEntrega });
            });
        });
}
