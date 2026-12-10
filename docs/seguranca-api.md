# Meio — segurança da API

O navegador guarda a sessão JWT no `localStorage` e envia o token de acesso em `Authorization: Bearer`. A API consulta no MySQL se a conta e a sessão continuam ativas. Cada rota de empresa confirma o vínculo do usuário, e a política de operação verifica o papel no Meio. Os formulários de cadastro, confirmação e recuperação continuam usando proteção antifalsificação. [Operação do login](autenticacao-meio-operacao.md)

## Limites e origens

Os limites abaixo são por minuto, por IP IPv4 ou prefixo IPv6 `/64`, e por instância da API. O middleware os aplica antes da autenticação, das consultas de sessão e do processamento das operações. Ao exceder a cota, a API responde com `429`, Problem Details e `Retry-After` quando o limitador informa o tempo de espera.

| Grupo | Padrão | Chave de configuração |
| --- | ---: | --- |
| API e demais requisições | 180 | `SegurancaApi__RequisicoesApiPorMinuto` |
| Operações internas em `/api/operacao` | 60 | `SegurancaApi__RequisicoesOperacaoPorMinuto` |
| Entrada e operações de identidade | 20 | `SegurancaApi__RequisicoesLoginPorMinuto` |
| Prontidão em `/health/ready` | 60 | `SegurancaApi__RequisicoesSaudePorMinuto` |

A checagem simples `/health/live` fica fora da cota. O preflight CORS é tratado antes do limitador e termina sem executar a rota. O limite do corpo é de 256 KiB no servidor HTTP. Caso o produto passe a receber arquivos, trate o limite da rota de upload separadamente. [Microsoft — rate limiting](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0)

O CORS se aplica somente a `/api` e inicia sem origens autorizadas. Se uma integração precisar de chamadas via navegador, configure origens HTTPS exatas, sem barra final, caminho ou curinga. Exemplo em `.env.runtime`.

```dotenv
SegurancaApi__OrigensCorsPermitidas__0=https://cliente.example.com
```

A política permite `GET`, `HEAD`, `POST` e `PATCH`, com os cabeçalhos necessários ao contrato atual. Ela não habilita credenciais entre origens. O frontend com sessão deve usar a mesma origem da API, diretamente ou pelo proxy web. CORS regula o acesso do navegador e as permissões da API continuam obrigatórias. [Microsoft — CORS](https://learn.microsoft.com/en-us/aspnet/core/security/cors?view=aspnetcore-10.0)

## Configuração obrigatória na VPS

- Ajuste `AllowedHosts` para os hosts exatos do ambiente. Inclua `127.0.0.1` para o teste de prontidão do Compose. A configuração padrão aceita somente loopback.
- Configure `SegurancaApi__ProxyConfiavel` com o IP do proxy observado pela API. O ASP.NET Core aceita um salto de `X-Forwarded-For` e `X-Forwarded-Proto` apenas desse proxy. Ao configurar o proxy, sobrescreva os dois cabeçalhos com valores do próprio proxy e preserve o host público esperado.
- Termine o TLS no proxy e mantenha a porta da API no loopback da VPS. A API exige HTTPS em produção. As verificações `/health/live` e `/health/ready` aceitam HTTP para uso interno. Não encaminhe essas verificações no virtual host público se elas forem usadas apenas na VPS.
- Proteja `.env`, `.env.runtime` e o volume de chaves. A imagem usa um usuário sem privilégios e restringe as permissões do diretório de chaves em volumes novos. Verifique a propriedade e as permissões de volumes existentes sem apagar as chaves em uso.
- Valide o cadastro, a confirmação por e-mail, a recuperação, o bloqueio e o logout em homologação.

[Microsoft — proxy reverso e cabeçalhos encaminhados](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0)

## Comportamentos de segurança verificados

- Origens fora da lista e hosts desconhecidos são rejeitados pelos controles aplicáveis. Um cliente sem proxy confiável não muda a sua cota enviando `X-Forwarded-For`.
- Respostas incluem proteção contra interpretação incorreta de conteúdo e enquadramento em iframes. Respostas sensíveis usam `no-store` e o ambiente de produção usa HSTS em HTTPS.
- O Swagger e o OpenAPI continuam limitados ao HTTPS local em desenvolvimento. Entrega de e-mail, recuperação e a rota real pelo proxy precisam ser validados no ambiente de publicação.
- Em futuras réplicas, coordene limites no proxy de entrada, pois os contadores atuais vivem em cada processo. Para tráfego volumoso, aplique os limites de borda no provedor antes de encaminhar requisições à VPS.
