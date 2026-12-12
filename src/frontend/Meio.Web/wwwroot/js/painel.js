import { iniciarBuscaTelas } from "./busca-telas.js";
import { iniciarMenu } from "./menu-painel.js";
import { iniciarOperacao } from "./operacao.js";
import { iniciarPerfil } from "./perfil-usuario.js";
import { lidar, requisitar } from "./recursos-painel.js";
import { iniciarTitular } from "./titular.js";

const painel = document.querySelector(".meio-estrutura");
const situacao = document.querySelector("#situacao-painel");

window.addEventListener("meio-sessao-encerrada", () => location.replace("/acesso"));

void lidar(async () => {
    const conta = await requisitar("/api/acesso/conta");
    if (!conta.termosVigentes) {
        location.replace("/acesso");
        return;
    }

    if ((painel.dataset.papel === "operacao") !== conta.operadorMei) {
        location.replace(conta.operadorMei ? "/operacao" : "/painel");
        return;
    }

    iniciarPerfil(conta);
    situacao.hidden = true;
    painel.hidden = false;
    iniciarMenu(painel);
    iniciarBuscaTelas();
    if (conta.operadorMei) {
        await iniciarOperacao();
    } else {
        await iniciarTitular(conta);
    }
})();
