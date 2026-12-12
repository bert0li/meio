"use strict";

const sessaoMeio = window.MeioSessao;
const formularioEntrada = document.querySelector("#formulario-entrada");
const aviso = document.querySelector("#aviso");
const entrada = document.querySelector("#entrada");
const painelConta = document.querySelector("#conta");
const formularioTermos = document.querySelector("#formulario-termos");
const atalhoPainel = document.querySelector("#atalho-painel");
const botaoSair = document.querySelector("#sair");

function exibirEntrada() {
    painelConta.hidden = true;
    entrada.hidden = false;
    document.querySelector("#nome").textContent = "";
}

async function exibirConta() {
    try {
        const resposta = await sessaoMeio.requisitar("/api/acesso/conta");
        if (!resposta.ok) {
            if (resposta.status === 401) {
                exibirEntrada();
                return;
            }
            throw new Error("Não foi possível consultar sua conta. Tente novamente.");
        }

        const conta = await resposta.json();
        document.querySelector("#nome").textContent = conta.nome;
        if (formularioTermos) {
            formularioTermos.hidden = conta.termosVigentes;
        }

        document.querySelector("#abrir-painel").href = conta.operadorMei ? "/operacao" : "/painel";
        atalhoPainel.hidden = !conta.termosVigentes;
        entrada.hidden = true;
        painelConta.hidden = false;
    } catch (erro) {
        aviso.textContent = erro.message;
    }
}

formularioEntrada.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    aviso.textContent = "";
    const botao = formularioEntrada.querySelector("button");
    botao.disabled = true;
    try {
        const dados = Object.fromEntries(new FormData(formularioEntrada));
        const resposta = await sessaoMeio.entrar(dados);
        if (resposta.ok) {
            formularioEntrada.reset();
            await exibirConta();
        } else {
            aviso.textContent = resposta.status === 429
                ? "Muitas tentativas. Aguarde e tente novamente."
                : "Não foi possível entrar. Confira seu e-mail, sua senha e a confirmação da conta.";
        }
    } catch {
        aviso.textContent = "Não foi possível iniciar a sessão. Tente novamente.";
    } finally {
        botao.disabled = false;
    }
});

formularioTermos?.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    aviso.textContent = "";
    try {
        const resposta = await sessaoMeio.requisitar("/api/acesso/termos", {
            method: "POST",
            body: new URLSearchParams(new FormData(formularioTermos))
        });
        if (!resposta.ok) {
            throw new Error("Não foi possível registrar o aceite. Tente novamente.");
        }
        await exibirConta();
    } catch (erro) {
        aviso.textContent = erro.message;
    }
});

const formularioSenha = document.querySelector("#formulario-senha");
formularioSenha.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    aviso.textContent = "";
    const botao = formularioSenha.querySelector("button");
    botao.disabled = true;
    try {
        const resposta = await sessaoMeio.requisitar("/api/acesso/alterar-senha", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(Object.fromEntries(new FormData(formularioSenha)))
        });
        if (!resposta.ok) {
            throw new Error("Não foi possível alterar a senha. Confira a senha atual e os critérios da nova senha.");
        }
        formularioSenha.reset();
        sessaoMeio.limpar();
        aviso.textContent = "Senha alterada. Entre novamente.";
    } catch (erro) {
        aviso.textContent = erro.message;
    } finally {
        botao.disabled = false;
    }
});

botaoSair.addEventListener("click", async () => {
    botaoSair.disabled = true;
    aviso.textContent = "";
    try {
        const resposta = await sessaoMeio.requisitar("/api/acesso/sair", { method: "POST" });
        if (!resposta.ok && resposta.status !== 401) {
            throw new Error("Não foi possível encerrar todas as sessões. Tente novamente.");
        }
        sessaoMeio.limpar();
    } catch (erro) {
        aviso.textContent = erro.message;
    } finally {
        botaoSair.disabled = false;
    }
});

window.addEventListener("meio-sessao-encerrada", exibirEntrada);
// O painel grava aqui o motivo da saída (senha alterada ou sessões encerradas) antes de voltar ao acesso.
const avisoPainel = sessionStorage.getItem("meio-aviso-acesso");
if (avisoPainel) {
    sessionStorage.removeItem("meio-aviso-acesso");
    aviso.textContent = avisoPainel;
}
void exibirConta();
