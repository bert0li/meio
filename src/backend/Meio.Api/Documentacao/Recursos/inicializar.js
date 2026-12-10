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

        requisicao.credentials = "same-origin";
        const metodo = (requisicao.method || "GET").toUpperCase();
        const escritaProtegida = !["GET", "HEAD", "OPTIONS"].includes(metodo)
            && destino.pathname.startsWith("/api/")
            && !destino.pathname.startsWith("/api/development/rule-previews/");

        if (escritaProtegida) {
            const resposta = await fetch("/api/acesso/csrf", { credentials: "same-origin", cache: "no-store" });
            if (!resposta.ok) {
                throw new Error("Entre no Meio antes de executar esta operação.");
            }

            const { token } = await resposta.json();
            requisicao.headers["X-CSRF-TOKEN"] = token;
        }

        return requisicao;
    }
});
