# Meio — operação do acesso com Auth0

O Auth0 autentica clientes e operadores. O Meio registra o aceite dos termos e consulta o estado da conta, da sessão e das permissões nas requisições protegidas. O botão **Sair** revoga todas as sessões do Meio. Um novo clique em **Entrar** pode reutilizar a sessão de identidade que o Auth0 ainda considerar válida.

A camada web do piloto e a API compartilham o processo ASP.NET Core. O navegador usa cookie e a camada web entrega o JWT guardado no servidor diretamente ao middleware Bearer, dentro do processo. As rotas web recusam credenciais Bearer fornecidas pelo navegador. Elas exigem o cookie da sessão e, em operações de escrita, um token CSRF. Essa configuração atende ao navegador no desktop e no celular. Uma integração externa direta com a API exigirá seu próprio tipo de cliente e política de acesso.

## Preparar o Auth0

1. Separe os tenants de homologação e produção. Crie uma **Regular Web Application** confidencial. Use **Universal Login**, **Authorization Code** com PKCE e **Refresh Token**. Mantenha o segredo da aplicação no servidor.
2. Registre uma API customizada por ambiente. Use RS256, habilite **Allow Offline Access** e configure o token de acesso para 600 segundos. Use a audiência da API como um identificador URI distinto do identificador do cliente web.
3. Na aplicação web, registre a URL exata de callback, por exemplo `https://homologacao.example.test/signin-oidc`. No Mac, use `https://localhost:5080/signin-oidc`. Escolha **Rotating Refresh Tokens** e configure os limites absolutos e de inatividade. Deixe **Refresh Token Revocation Deletes Grant** desativado para que a limpeza de um token antigo preserve uma sessão criada depois da saída.
4. Exija MFA para clientes e operadores. Habilite e teste um fator e um procedimento de recuperação aprovados. Valide o e-mail dos usuários e a disponibilidade de MFA no plano contratado antes de abrir o piloto.
5. Confira a região, os limites do plano e as condições de tratamento de dados pessoais antes de usar um tenant com contas reais.

[Auth0 — validação de JWT no ASP.NET Core](https://developer.auth0.com/resources/code-samples/api/aspnet-core/basic-authorization) · [Rotação de refresh tokens](https://auth0.com/docs/secure/tokens/refresh-tokens/configure-refresh-token-rotation) · [Revogação de refresh tokens](https://auth0.com/docs/secure/tokens/refresh-tokens/revoke-refresh-tokens)

## Configuração da aplicação

| Chave de ambiente | Valor |
| --- | --- |
| `Auth0__Emissor` | Origem HTTPS do tenant com barra final |
| `Auth0__Audiencia` | Identificador da API configurada no Auth0 |
| `Auth0__ClienteId` e `Auth0__SegredoCliente` | Credenciais da aplicação web Auth0 |
| `Auth0__OrigemPublica` | Origem HTTPS do Meio, sem barra final |
| `Auth0__MinutosInatividade` e `Auth0__MinutosSessao` | Limites locais. Os valores iniciais são 30 e 480 minutos |
| `Cadastro__VersaoTermos` e `Cadastro__EnderecoTermos` | Versão vigente e URL HTTPS dos termos publicados |
| `Auth0__ProxyConfiavel` | IP de origem do proxy reverso observado pela aplicação |
| `AllowedHosts` | Hosts exatos da API separados por ponto e vírgula, incluindo `127.0.0.1` para a prontidão interna |

Consulte os [controles de segurança da API](seguranca-api.md) para TLS, proxy, CORS e limites. Use User Secrets para as credenciais no Mac e `.env.runtime` protegido na VPS. O certificado local deve ser confiável no navegador. No proxy reverso, preserve o host e sobrescreva os cabeçalhos encaminhados com os valores do próprio proxy. A rede protege o acesso à porta HTTP interna. O proxy publica HTTPS para o navegador. Mantenha o volume de chaves do ASP.NET Core persistente e com acesso restrito.

O perfil de desenvolvimento e o processo de publicação aplicam as migrações da versão com Auth0 antes de iniciar a API. Consulte o [guia de migrações automáticas](migracoes-automaticas-operacao.md) para aprovar a primeira publicação. O banco antigo pode conter contas de teste com o mesmo e-mail. Use uma base de teste nova ou e-mails inéditos. A identidade é vinculada pelo emissor e pelo identificador do Auth0. Para reverter antes do piloto, restaure a versão e o backup compatíveis em uma janela controlada.

## Operação de permissões

As permissões são decididas no banco do Meio. O Auth0 autentica a pessoa. O identificador do usuário local fica disponível em `GET /api/acesso/conta`.

- **Operador MEI.** Após a primeira entrada do operador, registre a aprovação e confirme seu GUID, emissor e identificador externo. A equipe com acesso de manutenção concede ou retira `usuarios.OperadorMei` pelo GUID. Mantenha a alteração e o registro de auditoria na mesma transação.
- **Conta.** O bloqueio preenche `usuarios.DesativadoEm` em UTC. Verifique também a revogação das sessões no procedimento de incidente antes de reativar uma conta.
- **Empresa.** Para retirar o vínculo, preencha `vinculos_empresa.RevogadoEm` em UTC para o usuário e a empresa específicos. Registre o autor, o motivo e a referência da mudança.

Produção deve limitar acesso de manutenção ao banco. As mudanças operacionais diretas de conta, papel e vínculo exigem procedimento auditado. Logout e aceite dos termos são auditados pela aplicação. A limpeza de tokens de renovação revogados é assíncrona e tolera indisponibilidade do Auth0. A sessão local já está encerrada antes da tentativa de limpeza.

## Homologar

- Abra `/acesso` em desktop e celular, entre, conclua o MFA e aceite os termos. Verifique a recuperação de conta com o fator escolhido.
- Entre com a mesma conta nos dois navegadores. Saia em um deles e consulte `/api/acesso/conta` no outro. A API deve responder `401`. Clique em **Entrar** e confirme que uma eventual sessão ativa do Auth0 abre uma nova sessão do Meio.
- Tire o vínculo de uma empresa de teste e confirme `404` na próxima consulta. Confirme `403` ao retirar o papel do operador e `401` ao bloquear a conta.
- Use `MEIO_TESTE_AUTH0_MYSQL` com uma base isolada e migrada para rodar a suíte de integração com provedor OIDC simulado. Use uma segunda execução manual no tenant real para validar MFA, recuperação e configurações do Auth0.
