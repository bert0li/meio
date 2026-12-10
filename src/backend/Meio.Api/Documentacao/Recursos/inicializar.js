window.SwaggerUIBundle({
    url: "/openapi/v1.json",
    dom_id: "#swagger-ui",
    deepLinking: true,
    docExpansion: "list",
    persistAuthorization: false,
    queryConfigEnabled: false,
    validatorUrl: null,
    supportedSubmitMethods: ["get", "post", "put", "patch", "delete"],
    showMutatedRequest: false,
    requestInterceptor: async (requisicao) => {
        const destino = new URL(requisicao.url, window.location.origin);
        if (destino.origin !== window.location.origin) {
            throw new Error("A documentação só pode executar requisições neste servidor.");
        }

        requisicao.credentials = "omit";
        const cabecalhos = requisicao.headers ??= {};
        const rotaProtegida = destino.pathname.startsWith("/api/")
            && !destino.pathname.startsWith("/api/development/rule-previews/")
            && !["/api/acesso/entrar", "/api/acesso/renovar"].includes(destino.pathname);

        if (rotaProtegida && !Object.keys(cabecalhos).some(nome => nome.toLowerCase() === "authorization")) {
            const token = await window.MeioSessao?.tokenAtual();
            if (token) {
                cabecalhos.Authorization = "Bearer " + token;
            }
        }

        return requisicao;
    }
});
