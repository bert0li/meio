# Meio — Swagger UI e OpenAPI

Inicie a API com o perfil **Meio Desenvolvimento** e abra [o Swagger UI](https://localhost:5080/swagger). A raiz HTTPS local abre a página pública do Meio. O contrato JSON está em [OpenAPI v1](https://localhost:5080/openapi/v1.json).

Para preparar o login, siga o [roteiro de autenticação do Meio](autenticacao-meio-operacao.md).

## Testar operações localmente

As simulações ficam disponíveis sem login no perfil de desenvolvimento. Quando o MySQL e os termos estiverem configurados, use **Entrar no Meio** e mantenha o Swagger aberto no mesmo navegador. O Swagger envia o JWT da sessão local no cabeçalho `Authorization`. Para usar outro JWT de teste, informe-o no botão **Authorize**. As regras de acesso por empresa e operação continuam sendo aplicadas pela API. Use dados fictícios ou banco de testes ao experimentar operações de escrita.

## HTTPS no Mac

O navegador confia no certificado de desenvolvimento instalado no Mac. Se a barra de endereço indicar que a conexão não é segura, verifique a confiança e, se necessário, autorize o certificado no Keychain.

```sh
dotnet dev-certs https --check --trust
dotnet dev-certs https --trust
```

Use o endereço com `localhost` e reabra a página após a confirmação. [Microsoft — certificado HTTPS de desenvolvimento](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-dev-certs)

## Controles da documentação

- A página, os arquivos estáticos e o documento OpenAPI exigem `Development`, HTTPS, host de loopback e uma conexão recebida pelo loopback. Os endpoints da documentação ficam indisponíveis na VPS em produção.
- A página serve scripts e estilos do próprio Meio. O validador remoto, a troca de configuração pela URL e a persistência de autorização no Swagger ficam desativados. As chamadas de teste são limitadas à origem da própria página.
- O ASP.NET Core gera o OpenAPI. Os arquivos do Swagger UI vêm do pacote oficial `swagger-ui-dist@5.36.0`, com licença e avisos em `src/backend/Meio.Api/Documentacao/Recursos/`. Para atualizar, obtenha a distribuição oficial, revise a versão e repita os testes da interface e do acesso local. [Configuração oficial do Swagger UI](https://swagger.io/docs/open-source-tools/swagger-ui/usage/configuration/)
