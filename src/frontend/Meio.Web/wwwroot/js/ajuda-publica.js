import { painelDeLeitura } from "./ajuda-leitura.js";

let consulta;
for (const detalhe of document.querySelectorAll("[data-ajuda-publica]")) {
    const destino = detalhe.querySelector("[data-conteudo-ajuda]");
    detalhe.addEventListener("toggle", async () => {
        if (!detalhe.open || destino.firstElementChild) {
            return;
        }

        destino.textContent = "Carregando manual…";
        try {
            consulta ??= consultarManuais();
            const manuais = await consulta;
            const manual = manuais.find(item => item.tela === detalhe.dataset.ajudaPublica);
            if (manual) {
                destino.replaceChildren(painelDeLeitura(manual, "h2"));
            } else {
                destino.textContent = "Nenhum manual disponível para esta tela.";
            }
        } catch {
            consulta = undefined;
            destino.textContent = "A ajuda está indisponível. Feche e abra para tentar novamente.";
        }
    });
}

async function consultarManuais() {
    const resposta = await fetch("/api/ajuda/publica");
    if (!resposta.ok) {
        throw new Error("Manuais indisponíveis.");
    }

    return resposta.json();
}
