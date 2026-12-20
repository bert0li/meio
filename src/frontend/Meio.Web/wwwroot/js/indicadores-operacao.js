import { requisitar } from "./recursos-painel.js";

const porId = (id) => document.getElementById(id);
const plural = (quantidade, singular, plural) => `${quantidade} ${quantidade === 1 ? singular : plural}`;

/** Atualiza os contadores da visão geral da operação. */
export async function carregarIndicadoresOperacao() {
    const dados = await requisitar("/api/operacao/mei/indicadores");
    const preencher = (id, valor, detalhe) => {
        porId(id).textContent = String(valor);
        porId(id + "-detalhe").textContent = detalhe;
    };
    preencher("op-clientes", dados.clientesNaCarteira, "Empresas MEI cadastradas");
    preencher("op-solicitacoes", dados.solicitacoesEmAnalise, [
        plural(dados.solicitacoesComAjuste, "com ajuste solicitado", "com ajuste solicitado"),
        dados.diasSolicitacaoMaisAntiga == null ? null
            : dados.diasSolicitacaoMaisAntiga === 0 ? "mais antiga recebida hoje"
                : `mais antiga há ${plural(dados.diasSolicitacaoMaisAntiga, "dia", "dias")}`
    ].filter(Boolean).join(" · "));
    preencher("op-das", dados.clientesComDasVencido, plural(dados.guiasVencidas, "guia vencida", "guias vencidas"));
    preencher("op-rejeitadas", dados.clientesComNotaRejeitada,
        plural(dados.notasRejeitadas, "pedido rejeitado", "pedidos rejeitados"));
    preencher("op-chamados", dados.chamadosAguardandoEquipe,
        plural(dados.chamadosAguardandoCliente, "aguardando o cliente", "aguardando o cliente"));
    preencher("op-encaminhamentos", dados.encaminhamentosAutorizados, "Com contato autorizado pelo cliente");
    preencher("op-limite80", dados.clientesAPartirDe80PorCento, "Faturamento registrado no ano");
    preencher("op-acima-limite", dados.clientesAcimaDoLimite, "Faturamento acima do limite do ano");
    preencher("op-procuracoes", dados.procuracoesVencidasOuPerto, "Clientes com procuração a conferir");
    preencher("op-declaracao", dados.declaracaoAnualPendente, "Declaração do ano anterior sem entrega");
    preencher("op-revisao", dados.receitasEmRevisao, "Lançamentos aguardando revisão");
}
