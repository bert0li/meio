import { criarJanela } from "./janelas-painel.js";
import { lidar, requisitar } from "./recursos-painel.js";

const conectivos = new Set(["da", "das", "de", "des", "di", "do", "dos", "du", "e"]);
export const chaveAvisoAcesso = "meio-aviso-acesso";

export function obterIniciais(nome, reserva = "") {
    const palavras = String(nome ?? "").trim().split(/\s+/)
        .filter(palavra => !conectivos.has(palavra.toLocaleLowerCase("pt-BR")))
        .map(palavra => palavra.match(/[\p{L}\p{N}]/u)?.[0])
        .filter(Boolean);
    if (!palavras.length) {
        const letra = String(reserva ?? "").match(/[\p{L}\p{N}]/u)?.[0];
        return letra ? letra.toLocaleUpperCase("pt-BR") : "?";
    }
    const iniciais = palavras.length > 1 ? palavras[0] + palavras.at(-1) : palavras[0];
    return iniciais.toLocaleUpperCase("pt-BR");
}

function encerrarSessaoLocal(mensagem) {
    sessionStorage.setItem(chaveAvisoAcesso, mensagem);
    window.MeioSessao.limpar();
}

export function iniciarPerfil(conta) {
    const iniciais = obterIniciais(conta.nome, conta.email);
    const papel = conta.operadorMei ? "Operação do Meio" : "Titular";
    const rotulo = `Minha conta: ${conta.nome}`;
    const conteudo = document.querySelector("#modelo-perfil-usuario").content.firstElementChild.cloneNode(true);
    const formulario = conteudo.querySelector("[data-formulario-senha]");
    const botaoSessoes = conteudo.querySelector("[data-encerrar-sessoes]");
    const areaAssinatura = conteudo.querySelector("[data-perfil-assinatura]");
    const alternarMenu = document.querySelector("#alternar-menu");
    const menuConta = document.querySelector("#navegacao-painel [data-aba='conta']");

    conteudo.querySelector("[data-nome-perfil]").textContent = conta.nome;
    conteudo.querySelector("[data-email-perfil]").textContent = conta.email;
    conteudo.querySelector("[data-papel-perfil]").textContent = papel;
    formulario.elements.usuario.value = conta.email;
    const dados = conteudo.querySelector("[data-dados-perfil]");
    for (const [chave, valor] of [["Nome", conta.nome], ["E-mail", conta.email], ["Perfil de acesso", papel],
        ["Termos de uso", conta.versaoTermos ? `Versão ${conta.versaoTermos} aceita` : "Aceite pendente"]]) {
        const termo = document.createElement("dt");
        const descricao = document.createElement("dd");
        termo.textContent = chave;
        descricao.textContent = valor;
        dados.append(termo, descricao);
    }
    for (const avatar of [document.querySelector("#conta-menu [data-iniciais-conta]"),
        conteudo.querySelector("[data-iniciais-conta]")]) {
        avatar.textContent = iniciais;
    }
    const botaoTopo = document.querySelector("#conta-menu");
    botaoTopo.setAttribute("aria-label", rotulo);
    botaoTopo.title = rotulo;

    const janela = criarJanela("Minha conta", conteudo, { tamanho: "ampla" });

    document.addEventListener("click", evento => {
        const botao = evento.target.closest("[data-abrir-perfil]");
        if (!botao) {
            return;
        }
        // O menu móvel fecha antes e devolve o foco ao botão do menu; a janela deve voltar para ele.
        const disparador = botao.closest("#menu") && document.activeElement === alternarMenu ? alternarMenu : botao;
        formulario.reset();
        formulario.elements.usuario.value = conta.email;
        areaAssinatura.hidden = conta.operadorMei || !menuConta || menuConta.hidden;
        janela.abrir({ disparador });
    });

    formulario.addEventListener("submit", lidar(async () => {
        await requisitar("/api/acesso/alterar-senha", "POST", {
            senhaAtual: formulario.elements.senhaAtual.value,
            novaSenha: formulario.elements.novaSenha.value
        });
        encerrarSessaoLocal("Senha alterada. Entre novamente com a nova senha.");
    }));

    botaoSessoes.addEventListener("click", lidar(async () => {
        await requisitar("/api/acesso/sair", "POST");
        encerrarSessaoLocal("Sessões encerradas em todos os dispositivos.");
    }));

    conteudo.querySelector("[data-abrir-area-conta]").addEventListener("click", () => {
        // O evento close chega depois de fechar() e devolve o foco ao avatar; o título da área vem em seguida.
        conteudo.closest("dialog").addEventListener("close", () => {
            menuConta?.click();
            const titulo = document.querySelector("#titulo-painel");
            titulo?.setAttribute("tabindex", "-1");
            titulo?.focus({ preventScroll: true });
        }, { once: true });
        janela.fechar();
    });
}
