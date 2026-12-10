# Meio — autenticação e autorização com JWT Bearer

Documento histórico. O plano vigente está em [Meio — JWT Bearer sem Auth0](avaliacao-jwt-sem-auth0.md).

Planejar como a API do Meio validará tokens JWT Bearer e aplicará permissões por usuário, empresa e operação. O acesso deve funcionar com o frontend web responsivo previsto para desktop e celular.

## Escopo

- Definir a emissão e a validação dos tokens JWT e a transição do login atual.
- Definir como a API identifica o usuário e verifica a autorização nas rotas de conta, empresa e operação.
- Planejar renovação, encerramento da sessão e armazenamento de credenciais para o fluxo web.
- Detalhar as etapas de implementação e os testes de aceitação após as decisões de desenho.

## Situação atual

- A API usa `AddBearerToken` e emite um token opaco no login local, com validade de 30 minutos. [Configuração da API](../src/backend/Meio.Api/Program.cs) · [Rotas de acesso](../src/backend/Meio.Api/Seguranca/RotasAcesso.cs)
- As rotas MEI exigem autenticação e usam um filtro de empresa. As rotas de operação têm uma política própria. [Rotas MEI](../src/backend/Meio.Api/Rotas/Mei/RotasMei.cs)
- O frontend previsto usa sessão web com cookie seguro e proteção contra requisições forjadas nas ações de escrita. A relação entre essa sessão e o JWT da API faz parte do desenho. [Planejamento do frontend](planejamento-frontend-web.md)

## Decisões confirmadas

**Emissão dos tokens.** O Auth0 será o provedor gerenciado no piloto. A API do Meio validará os JWTs de acesso e continuará responsável pelas permissões sobre empresas e operações.

**Contas atuais.** Os cadastros existentes são de teste. O plano prevê começar com novas identidades no provedor, sem migração de senhas nem vinculação de contas antigas. O tratamento dos dados de teste existentes fica para a transição de cada ambiente.

**MFA.** Clientes e operadores deverão usar autenticação multifator no piloto. O fluxo de recuperação também precisa ser testado antes da entrada de clientes.

**Logout em todos os dispositivos.** O botão **Sair** encerrará todas as sessões do usuário no Meio, incluindo as abertas em outros navegadores. No teste de aceite, entrar no celular e no notebook, sair no celular e confirmar que a próxima requisição no notebook perdeu o acesso.

**Reentrada por sessão existente.** Ao selecionar **Entrar** novamente, o usuário poderá aproveitar uma sessão ainda válida no Auth0. O Meio abre uma sessão nova. As sessões encerradas continuam revogadas. Se o Auth0 exigir um novo login, aplica-se a política de MFA.

**Revogação na próxima requisição.** Depois que a alteração for gravada, a API aplica o bloqueio da conta, a remoção de vínculo e a retirada da permissão de operador na próxima requisição aplicável, mesmo com um JWT válido.

## Desenho

~~~mermaid
flowchart LR
    N["Navegador no celular ou desktop"] <-->|Login e MFA| A["Auth0"]
    N -->|Cookie de sessão e proteção CSRF| W["Camada web do Meio"]
    A -->|Retorno OIDC e emissão do JWT| W
    W -->|JWT Bearer e sessão no mesmo processo| P["API ASP.NET Core"]
    P -->|Sessão, usuário, vínculo e permissão| D[("MySQL")]
    W -->|Sessão web e credenciais protegidas| D
    P -.->|Metadados OIDC e chaves públicas| A
~~~

- **Login web.** Usar OpenID Connect com Authorization Code e PKCE. Manter a sessão do navegador em cookie seguro e proteger as requisições de escrita contra CSRF. No piloto, a camada web entrega o JWT de acesso ao middleware Bearer no mesmo processo.
- **Validação na API.** Usar `Microsoft.AspNetCore.Authentication.JwtBearer` da linha 10 e `AddJwtBearer`. Configurar emissor e audiência distintos por ambiente e validar RS256, assinatura, expiração e identidade do cliente web esperado. Buscar as chaves públicas pelos metadados OIDC confiáveis. A API aceita o token de acesso destinado ao Meio. O token de identidade é usado na camada web. [Microsoft — autenticação JWT Bearer](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0) · [Auth0 — token de acesso e token de identidade](https://support.auth0.com/center/s/article/Access-token-vs-ID-token)
- **Conta e permissões.** Relacionar a identidade do provedor, identificada por `iss` e `sub`, ao `Usuario.Id` local. O Meio continua registrando o aceite dos termos e consultando os vínculos de empresa no banco.

## Configuração proposta do Auth0

- Registrar uma aplicação web e uma API com audiência própria em cada ambiente. Configurar o Universal Login, URLs de retorno e saída de cada ambiente e assinatura assimétrica. A VPS permanece como destino de implantação da API. [Auth0 — autorização da API ASP.NET Core](https://developer.auth0.com/resources/code-samples/api/aspnet-core/basic-authorization)
- Usar o Auth0 para autenticação e recuperação de conta. A ativação da conta e a permissão de operador ficam no Meio. O primeiro acesso precisa contemplar e-mail verificado e aceite dos termos.
- Configurar e conferir a política de MFA para todas as contas. Avaliar aplicativo autenticador e opções de recuperação. Confirmar fatores, recuperação e preço no plano contratado. A tabela do Auth0 lista fatores Pro a partir do Essentials. [Preços](https://auth0.com/pricing) · [Política de MFA](https://support.auth0.com/center/s/article/How-can-I-automatically-turn-on-and-turn-off-MFA-in-the-tenant)

## Proposta para a sessão web

- Manter o JWT de acesso e o token de renovação no servidor web. O navegador recebe apenas o identificador da sessão em cookie `HttpOnly` e `Secure`. Propor JWT de acesso de 10 minutos, sessão web de até 8 horas e encerramento após 30 minutos sem atividade. Usar rotação de tokens de renovação e serializar a renovação por sessão para lidar com abas simultâneas. [Auth0 — gestão de sessões e tokens](https://support.auth0.com/center/s/article/Refresh-token-and-session-management)
- Persistir as sessões no Meio e revogar as sessões do usuário em uma transação. Em cada chamada protegida, validar o JWT e conferir se a sessão está ativa e se o token apresentado corresponde à sessão. O proxy público expõe a camada web em HTTPS. Na implantação inicial, o middleware valida o token do servidor associado ao cookie apresentado. Uma integração futura por Bearer direto depende de um cliente e de uma política próprios. Uma renovação em andamento deve reler a revogação antes de salvar ou usar o token recebido.
- Após a revogação local, apagar o cookie do navegador atual e revogar no provedor as credenciais de renovação conhecidas. Tratar falhas do provedor sem reabrir sessões locais. Preservar a sessão de identidade do Auth0 para uma eventual reentrada, iniciada pela ação **Entrar**. Uma sessão revogada leva à tela de saída, onde o usuário pode escolher entrar novamente. [Auth0 — sessão e tokens após logout](https://support.auth0.com/center/s/article/Invalidate-the-API-token-after-user-logout)
- A reentrada segue o fluxo OIDC normal e cria uma sessão local nova após a validação. O retorno de um fluxo iniciado antes da saída deve ser recusado se a revogação já tiver sido registrada. Testar a reentrada com a sessão do Auth0 ativa e expirada.

## Autorização

- Consultar o estado da conta, o vínculo com a empresa e a permissão de operador a cada requisição aplicável. Um bloqueio deve impedir a abertura de novas sessões enquanto a conta estiver desativada. A revogação de um vínculo afeta apenas a empresa correspondente. O filtro de empresa já checa vínculo ativo e responde com `404` para evitar revelar o cadastro de outra empresa. [Filtro de empresa](../src/backend/Meio.Api/Middleware/FiltroEmpresaMei.cs) · [Repositório de cadastro](../src/backend/Meio.Infrastructure/Repositorios/RepositorioCadastro.cs)

## Sequência de implementação

| Etapa | Entrega | Critério de aceite |
| --- | --- | --- |
| **1. Ambiente de homologação** | Preparar o Auth0 com aplicação web, API, callbacks, audiência e MFA. Usar configuração isolada da produção. | Cliente e operador concluem login com MFA. E-mail verificado e recuperação são testados. A API recebe JWT de acesso com emissor e audiência esperados. |
| **2. Identidade e políticas da API** | Em `Meio.Api`, configurar `AddJwtBearer`, autorização por padrão e políticas de conta, empresa e operação. Em `Domain`, `Application` e `Infrastructure`, mapear a identidade externa ao GUID existente, preservar os termos e consultar as permissões no MySQL. Criar migração com restrição única em emissor e identificador externo. Provisionar operadores explicitamente por identidade local auditada, substituindo a regra por lista de e-mails. | JWT inválido, expirado, de outro ambiente ou token de identidade recebe `401`. Usuário autenticado sem papel exigido recebe `403`. Empresa fora do vínculo recebe `404`. Um e-mail igual nunca concede acesso à identidade, ao papel ou à empresa de outra conta. |
| **3. Sessão e primeiro acesso** | Integrar o retorno OIDC a uma camada web servidora com sessão persistida. Gravar somente identificador de sessão no cookie, proteger credenciais no servidor, controlar renovação concorrente e registrar o aceite dos termos do Meio. Manter `GET /api/acesso/conta` e as rotas MEI para os clientes autorizados. | A autenticação funciona em navegador desktop e celular. Duas abas renovam a mesma sessão sem conflito. A primeira sessão sem aceite permite concluir o cadastro e bloqueia o acesso aos dados fiscais até o aceite. Escrita via browser sem proteção CSRF falha. |
| **4. Revogação e reentrada** | Implementar logout por `POST`, revogação transacional de todas as sessões, verificação no banco por requisição e auditoria de saída, bloqueio e mudanças de permissão. Proteger o vínculo entre o token e a sessão. | Sair no celular bloqueia o notebook na próxima chamada. JWT da sessão encerrada falha mesmo com expiração futura. Reentrada explícita com sessão Auth0 válida cria nova sessão. Renovação iniciada durante logout não restaura acesso. Remover vínculo, bloquear conta e retirar papel têm efeito na próxima requisição. |
| **5. Corte e operação** | Desativar o esquema opaco e retirar do fluxo ativo as rotas de cadastro com senha, entrada local e confirmação local. Revisar OpenAPI, exemplos HTTP, deploy e runbook. Conferir que produção falha de forma segura caso configuração ou dependências críticas estejam ausentes. | O banco é migrado e a aplicação é testada no Mac e em homologação Linux. Tokens antigos são recusados. O deploy tem procedimento de retorno à versão anterior com banco compatível e sem aceitar simultaneamente o token antigo e o novo na mesma versão. |

## Verificação e limites de operação

- Rodar testes de integração com a configuração real do middleware JWT e chaves de teste. Cobrir assinatura, emissor, audiência, expiração, troca de chaves e associação entre usuário, sessão e token. Usar MySQL nos testes de revogação e isolamento entre duas empresas.
- Fazer um roteiro com Auth0 em homologação. Testar cadastro, MFA, recuperação, duas sessões, reentrada e indisponibilidade do provedor durante renovação. Conferir que, quando o banco não puder confirmar a conta, a sessão ou a permissão, a operação protegida falha de forma segura.
- Manter segredos, tokens, cookies e cabeçalhos de autorização fora dos logs. Usar User Secrets no Mac e configuração protegida na VPS. Registrar eventos de acesso com identificadores internos e correlação. Proteger e guardar as chaves usadas para credenciais de sessão de acordo com a estratégia de recuperação.
- Usar como ponto de partida configurável JWT de 10 minutos, sessão de até 8 horas e encerramento após 30 minutos de inatividade. Confirmar os limites e a interação com a sessão do Auth0 em homologação. A revogação no Meio independe desses prazos.
- Confirmar plano, fatores de MFA, recuperação, região e condições de tratamento de dados do Auth0 antes de contratar e habilitar clientes reais. A transição parte de contas de teste e não inclui migração de senhas.

A configuração e o roteiro de validação da implementação estão no [guia de operação da autenticação](autenticacao-auth0-operacao.md).
