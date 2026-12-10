# Meio — JWT Bearer sem Auth0

> Plano histórico. O fluxo aprovado posteriormente segue o CadastroUnico-1, com emissão direta de JWT, refresh token e armazenamento local. [Guia atual](autenticacao-meio-operacao.md)

Simplificar a autenticação do Meio retirando o Auth0 do desenvolvimento, do piloto e da produção. A API continuará usando JWT Bearer para validar tokens de acesso.

## Escopo

- Substituir a emissão e a renovação de tokens do Auth0, incluindo a configuração local, os testes e a documentação de operação.
- Preservar as permissões por empresa, o logout em todos os dispositivos e a revogação na próxima requisição. A possibilidade de reentrada por uma sessão do Auth0 precisará ser revista com o novo fluxo. [Plano anterior](planejamento-autenticacao-jwt.md)

## Decisões do piloto

O MFA fica adiado para depois do piloto, tanto para clientes quanto para operadores. O primeiro acesso usará um fator de autenticação. A remoção do MFA não altera as permissões por empresa nem o encerramento de sessões já aprovados.

**Acesso pelo navegador.** O piloto usa o login do Meio no navegador e no Swagger. O cookie seguro identifica a sessão web e a proteção CSRF continua nas escritas. A camada do servidor usa o JWT para as chamadas protegidas. O piloto fica sem clientes Bearer diretos.

**Cadastro pelo cliente.** O próprio cliente cria sua conta, confirma o e-mail e aceita os termos. A criação da conta permite iniciar o cadastro. O acesso à empresa continua sujeito ao vínculo e às condições de convite ou assinatura. A equipe do Meio concede permissões de operador explicitamente. [Regras de negócio](regras-de-negocio.md)

## Visão proposta

- O Meio passa a operar um emissor compatível com OAuth/OpenID Connect. A API confia no emissor configurado, valida o JWT e usa o banco do Meio para autorizar a conta, a sessão e o vínculo. A proposta reaproveita o cookie seguro com CSRF no navegador. [Microsoft — JWT Bearer](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0)
- O login usa e-mail e senha com contas gerenciadas no Meio. O Identity protege as senhas e fornece os mecanismos de confirmação de e-mail, recuperação e bloqueio por tentativas. Vincular a identidade ao `Usuario.Id` local para preservar a autorização existente.
- **Proposta de implementação.** Integrar ASP.NET Core Identity para contas e OpenIddict para emissão dos tokens, usando a mesma implantação do Meio. Usar Authorization Code com PKCE, limitar o cliente ao fluxo web e validar a compatibilidade da persistência com o MySQL do projeto. [Integração com ASP.NET Core](https://documentation.openiddict.com/integrations/aspnet-core) · [PKCE](https://documentation.openiddict.com/configuration/proof-key-for-code-exchange)
- **Saída e novo acesso.** Revogar as sessões web e impedir sua renovação na próxima requisição. Como o Auth0 deixa de existir no fluxo, a proposta é solicitar novo login com e-mail e senha depois que o usuário escolher **Sair de todos os dispositivos**.

## Sequência de implementação

| Etapa | Entrega | Critério de aceite |
| --- | --- | --- |
| 1. Validar a persistência | Integrar Identity e OpenIddict usando EF Core e o provider Oracle. Adicionar as tabelas necessárias por migração, preservando os identificadores de domínio e vínculos. | A migração funciona em MySQL vazio e já atualizado. O emissor local gera um JWT com emissor e audiência esperados e a API recusa tokens inválidos. |
| 2. Cadastro e recuperação | Criar as telas de cadastro, confirmação, login, recuperação de senha e aceite dos termos. Usar SMTP configurável e caixa de e-mail de teste no Mac. Aplicar limites de requisições e tentativas por conta e respostas genéricas para cadastro e recuperação. | O cliente cria a própria conta. A API protege dados fiscais até a confirmação, o aceite e o vínculo exigido. A redefinição usa token de prazo limitado e encerra sessões anteriores. |
| 3. Sessão e autorização | Usar Authorization Code com PKCE no cliente web. Validar assinatura, emissor, audiência, expiração e sessão no servidor. Preservar renovação controlada, cookie seguro, CSRF e permissões por conta, empresa e operador. | Navegador e Swagger usam a sessão do Meio. Sair em um dispositivo revoga os outros. Conta bloqueada, vínculo revogado e retirada de papel valem na próxima requisição, mesmo com JWT ainda válido. |
| 4. Transição | Confirmar que o ambiente contém somente contas de teste, criar novas credenciais locais e retirar o Auth0 dos fluxos, configurações, testes e guias ativos. Se aparecer conta real, preparar vínculo com prova de titularidade antes do corte. Usar chaves e segredos próprios em produção. | O Mac e um ambiente Linux de homologação sobem sem configurações do Auth0. Testes cobrem cadastro, recuperação, sessão, isolamento e Swagger. Tokens e sessões antigos são recusados. |

Os testes da primeira etapa confirmarão a compatibilidade dos novos mapeamentos com o provider Oracle MySQL. A configuração do envio de e-mail e das chaves de produção será homologada antes do piloto.

Consulte a [configuração no Mac e na VPS](autenticacao-meio-operacao.md).
