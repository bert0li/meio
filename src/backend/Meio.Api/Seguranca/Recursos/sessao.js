"use strict";

window.MeioSessao = (() => {
    const chaveSessao = "meio.sessao";
    const chaveAtividade = "meio.sessao.ultimaAtividade";
    const margemRenovacao = 15_000;
    let renovacaoEmCurso;

    function limpar() {
        localStorage.removeItem(chaveSessao);
        localStorage.removeItem(chaveAtividade);
        window.dispatchEvent(new Event("meio-sessao-encerrada"));
    }

    function ler() {
        try {
            const sessao = JSON.parse(localStorage.getItem(chaveSessao));
            if (sessao && typeof sessao.token === "string" && typeof sessao.refreshToken === "string"
                && Number.isFinite(Date.parse(sessao.tokenExpiraEm))
                && Number.isFinite(Date.parse(sessao.sessaoExpiraEm))
                && Number.isInteger(sessao.minutosInatividade) && sessao.minutosInatividade > 0) {
                return sessao;
            }
        } catch {
            limpar();
        }
        return null;
    }

    function ativa() {
        const sessao = ler();
        const agora = Date.now();
        const ultimaAtividade = Number(localStorage.getItem(chaveAtividade));
        if (sessao && Date.parse(sessao.sessaoExpiraEm) > agora
            && ultimaAtividade + sessao.minutosInatividade * 60_000 > agora) {
            return sessao;
        }
        if (sessao) {
            limpar();
        }
        return null;
    }

    function registrarAtividade(evento) {
        if (!evento.isTrusted || !ativa()) {
            return;
        }
        const agora = Date.now();
        if (agora - Number(localStorage.getItem(chaveAtividade)) >= 1000) {
            localStorage.setItem(chaveAtividade, String(agora));
        }
    }

    function postarJson(rota, dados) {
        return fetch(rota, {
            method: "POST",
            credentials: "omit",
            cache: "no-store",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(dados)
        });
    }

    async function entrar(dados) {
        const resposta = await postarJson("/api/acesso/entrar", dados);
        if (resposta.ok) {
            const sessao = await resposta.json();
            localStorage.setItem(chaveAtividade, String(Date.now()));
            localStorage.setItem(chaveSessao, JSON.stringify(sessao));
        }
        return resposta;
    }

    function calcularPrazoRenovacao(cabecalho, agora) {
        const valor = cabecalho?.trim() ?? "";
        if (/^\d+$/.test(valor)) {
            const prazo = agora + Number(valor) * 1000;
            return Number.isSafeInteger(prazo) && prazo > agora ? prazo : 0;
        }

        const dataHttp = /^[A-Z][a-z]{2}, \d{2} [A-Z][a-z]{2} \d{4} \d{2}:\d{2}:\d{2} GMT$/;
        const prazo = dataHttp.test(valor) ? Date.parse(valor) : 0;
        return prazo > agora ? prazo : 0;
    }

    function erroLimiteRenovacao(prazo, agora) {
        if (prazo <= agora) {
            return new Error("Muitas tentativas. Aguarde antes de renovar a sessão.");
        }

        const segundos = Math.ceil((prazo - agora) / 1000);
        const espera = segundos === 1 ? "1 segundo" : `${segundos} segundos`;
        return new Error(`Muitas tentativas. Aguarde ${espera} antes de renovar a sessão.`);
    }

    async function renovar(tokenAnterior) {
        const sessao = ativa();
        if (!sessao) {
            return null;
        }
        if (tokenAnterior !== sessao.token) {
            return sessao.token;
        }
        const agora = Date.now();
        if (Number.isSafeInteger(sessao.renovacaoBloqueadaAte) && sessao.renovacaoBloqueadaAte > agora) {
            throw erroLimiteRenovacao(sessao.renovacaoBloqueadaAte, agora);
        }

        const resposta = await postarJson("/api/acesso/renovar", { refreshToken: sessao.refreshToken });
        if (resposta.ok) {
            const renovada = await resposta.json();
            const atual = ativa();
            if (atual?.refreshToken === sessao.refreshToken) {
                localStorage.setItem(chaveSessao, JSON.stringify(renovada));
                return renovada.token;
            }
            return atual?.token ?? null;
        }
        if (resposta.status === 401) {
            const atual = ativa();
            if (atual?.refreshToken === sessao.refreshToken) {
                limpar();
                return null;
            }
            return atual?.token ?? null;
        }

        if (resposta.status === 429) {
            const atual = ativa();
            if (atual?.refreshToken !== sessao.refreshToken) {
                return atual?.token ?? null;
            }

            const recebidoEm = Date.now();
            const prazo = calcularPrazoRenovacao(resposta.headers.get("Retry-After"), recebidoEm);
            if (prazo > recebidoEm) {
                const prazoAnterior = Number.isSafeInteger(atual.renovacaoBloqueadaAte)
                    ? atual.renovacaoBloqueadaAte
                    : 0;
                atual.renovacaoBloqueadaAte = Math.max(prazo, prazoAnterior);
                localStorage.setItem(chaveSessao, JSON.stringify(atual));
                throw erroLimiteRenovacao(atual.renovacaoBloqueadaAte, recebidoEm);
            }

            throw erroLimiteRenovacao(prazo, recebidoEm);
        }

        throw new Error("A renovação está indisponível. Tente novamente.");
    }

    function renovarUmaVez(tokenAnterior) {
        renovacaoEmCurso ??= (navigator.locks
            ? navigator.locks.request(chaveSessao, () => renovar(tokenAnterior))
            : renovar(tokenAnterior)).finally(() => {
            renovacaoEmCurso = undefined;
        });
        return renovacaoEmCurso;
    }

    async function tokenAtual() {
        const sessao = ativa();
        if (!sessao) {
            return null;
        }
        return Date.parse(sessao.tokenExpiraEm) - Date.now() > margemRenovacao
            ? sessao.token
            : renovarUmaVez(sessao.token);
    }

    async function requisitar(rota, opcoes) {
        const destino = new URL(rota, location.origin);
        if (destino.origin !== location.origin || !destino.pathname.startsWith("/api/")) {
            throw new Error("A sessão só pode ser usada na API do Meio.");
        }

        const cabecalhos = new Headers(opcoes?.headers);
        const enviar = (token) => {
            if (token) {
                cabecalhos.set("Authorization", "Bearer " + token);
            }
            return fetch(destino, { ...opcoes, headers: cabecalhos, credentials: "omit", cache: "no-store" });
        };
        const token = await tokenAtual();
        const resposta = await enviar(token);
        if (resposta.status !== 401 || !token) {
            return resposta;
        }

        const renovado = await renovarUmaVez(token);
        return renovado ? enviar(renovado) : resposta;
    }

    for (const evento of ["pointerdown", "keydown", "wheel"]) {
        window.addEventListener(evento, registrarAtividade, { passive: true, capture: true });
    }
    window.setInterval(ativa, 15_000);
    window.addEventListener("focus", ativa);
    document.addEventListener("visibilitychange", () => {
        if (!document.hidden) {
            ativa();
        }
    });
    window.addEventListener("storage", (evento) => {
        if (evento.key === chaveSessao && !evento.newValue || evento.key === null) {
            window.dispatchEvent(new Event("meio-sessao-encerrada"));
        }
    });

    return Object.freeze({ entrar, requisitar, tokenAtual, limpar });
})();
