import { dataPainel, descrever } from "./consultas-painel.js";
import { elemento, moeda, requisitar } from "./recursos-painel.js";

export function prepararDasTrial(rota) {
    const painel = document.querySelector("#das-trial");
    if (!painel) {
        return;
    }

    const botoes = Array.from(painel.querySelectorAll("[data-das-trial]"));
    const situacao = painel.querySelector("#situacao-das-trial");
    const resultado = painel.querySelector("#resultado-das-trial");
    let consulta = 0;

    for (const botao of botoes) {
        botao.addEventListener("click", async () => {
            const rodada = ++consulta;
            const caminho = rota("das-trial/" + botao.dataset.dasTrial);
            const pagamentos = botao.dataset.dasTrial === "pagamentos/consulta";
            resultado.replaceChildren();
            situacao.textContent = "Consultando o Trial do Serpro…";
            botoes.forEach(item => { item.disabled = true; });
            try {
                const itens = await requisitar(caminho, "POST");
                if (rodada !== consulta || caminho !== rota("das-trial/" + botao.dataset.dasTrial)) {
                    return;
                }

                situacao.textContent = pagamentos
                    ? `Consulta de pagamentos concluída. Registros fictícios: ${itens.length}.`
                    : `${botao.dataset.dasTrial === "guias" ? "Geração" : "Atualização"} concluída no Trial. Guias fictícias: ${itens.length}.`;
                for (const item of itens) {
                    if (pagamentos) {
                        descrever(resultado, [
                            ["Documento", item.numero],
                            ["Tipo", item.tipo],
                            ["Arrecadação", item.dataArrecadacao && dataPainel(item.dataArrecadacao.slice(0, 10))],
                            ["Valor", item.valor == null ? null : moeda.format(item.valor)]
                        ]);
                    } else {
                        mostrarGuia(resultado, item);
                    }
                }
            } catch (erro) {
                if (rodada === consulta && caminho === rota("das-trial/" + botao.dataset.dasTrial)) {
                    situacao.textContent = erro.message;
                }
            } finally {
                if (rodada === consulta) {
                    botoes.forEach(item => { item.disabled = false; });
                }
            }
        });
    }

    return () => {
        consulta++;
        situacao.textContent = "";
        resultado.replaceChildren();
        botoes.forEach(item => { item.disabled = false; });
    };
}

function mostrarGuia(destino, guia) {
    descrever(destino, [
        ["Número informado pelo Trial", guia.numero],
        ["Competência retornada", guia.competencia],
        ["Vencimento retornado", dataSerpro(guia.vencimento)],
        ["Limite de acolhimento retornado", dataSerpro(guia.limiteAcolhimento)]
    ]);
    const baixar = elemento("button", "Baixar PDF fictício do Trial", "botao botao-contorno");
    baixar.type = "button";
    baixar.addEventListener("click", () => {
        const bytes = Uint8Array.from(atob(guia.pdfBase64), caractere => caractere.charCodeAt(0));
        const endereco = URL.createObjectURL(new Blob([bytes], { type: "application/pdf" }));
        const link = elemento("a");
        link.href = endereco;
        link.download = "das-trial-sem-validade-fiscal.pdf";
        link.click();
        setTimeout(() => URL.revokeObjectURL(endereco), 1000);
    });
    destino.append(baixar);
}

function dataSerpro(data) {
    return /^\d{8}$/.test(data ?? "")
        ? dataPainel(`${data.slice(0, 4)}-${data.slice(4, 6)}-${data.slice(6)}`)
        : data;
}
