import { elemento } from "./recursos-painel.js";

export function painelDeLeitura(manual, nivel = "h3") {
    const artigo = elemento("article", undefined, "manual-ajuda");
    artigo.append(elemento(nivel, manual.titulo));
    if (manual.teste) {
        artigo.append(elemento("p", "Somente para teste", "aviso"));
    }

    const passos = elemento("ol");
    passos.append(...manual.passos.map(passo => elemento("li", passo)));
    artigo.append(
        elemento("p", manual.objetivo),
        passos,
        paragrafoComRotulo("Exemplo", manual.exemplo),
        paragrafoComRotulo("O que deve acontecer", manual.resultado)
    );
    if (manual.duvida) {
        const duvida = elemento("details");
        duvida.append(elemento("summary", "Se precisar de mais ajuda"), elemento("p", manual.duvida));
        artigo.append(duvida);
    }

    return artigo;
}

function paragrafoComRotulo(rotulo, texto) {
    const paragrafo = elemento("p");
    paragrafo.append(elemento("strong", rotulo + ". "), texto);
    return paragrafo;
}

export function criarAjudaExpansivel(conteudo) {
    const detalhes = elemento("details", undefined, "ajuda-expansivel");
    detalhes.append(elemento("summary", "Ajuda desta tela"), conteudo);
    return detalhes;
}
