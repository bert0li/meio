# Login do Meio com JWT Bearer

O Meio segue o fluxo do CadastroUnico-1. O navegador envia e-mail e senha para a API, recebe um JWT e um refresh token e salva os dois no `localStorage` da origem em `meio.sessao`. O navegador e o Swagger usam a mesma sessão quando abertos na mesma origem. O backend continua usando ASP.NET Core Identity para contas, senhas, confirmação de e-mail e recuperação.

## Fluxo e prazos

| Operação | Comportamento |
| --- | --- |
| `POST /api/acesso/entrar` | Valida as credenciais e a confirmação do e-mail. Retorna `token`, `refreshToken`, `tokenExpiraEm`, `sessaoExpiraEm` e `minutosInatividade`. |
| `POST /api/acesso/renovar` | Recebe `refreshToken` no JSON e troca o par de tokens. Apenas uma chamada consegue usar a mesma credencial, mesmo quando chegam juntas. |
| Rotas protegidas | Recebem `Authorization: Bearer <token>`. A API verifica assinatura, emissor, audiência, prazo, conta ativa, sessão e permissões atuais. |
| `POST /api/acesso/sair` | Usa o JWT válido e encerra todas as sessões da conta. O navegador remove os tokens e atualiza as outras abas da mesma origem. |
| `POST /api/acesso/alterar-senha` | Valida a senha atual e solicita novo login em todos os dispositivos após a troca. |
| Recuperação de senha | Tem confirmação por e-mail e encerra todas as sessões anteriores. |

Por padrão, o JWT vale 10 minutos e a sessão dura até 8 horas, com limite de 60 minutos de inatividade. A API conta tempo desde a última chamada autenticada ou renovação. O navegador também verifica tempo desde a última interação. Use `Identidade__MinutosAcesso`, `Identidade__MinutosSessao` e `Identidade__MinutosInatividade` para ajustar esses limites. Dados no banco guardam apenas o hash SHA-256 do refresh token e os metadados de sessão.

Após um login bem-sucedido, a API remove os registros de sessões da mesma conta que já tenham sido revogadas ou atingido a expiração absoluta. A limpeza preserva sessões ativas e eventos de auditoria. Uma sessão encerrada por inatividade passa a ser elegível à limpeza quando atinge a expiração absoluta.

O cliente tenta renovar antes da expiração do JWT. Se receber `429 Too Many Requests`, mantém os tokens e, quando houver um `Retry-After` válido, informa a espera e compartilha o prazo entre abas da mesma origem. Uma nova ação pode tentar renovar após esse prazo. Sem um prazo válido, o cliente exibe uma mensagem genérica de espera. Se a API recusar a credencial com `401 Unauthorized`, o cliente limpa a sessão.

Scripts que executam na origem podem ler os dois tokens no `localStorage`. O Meio usa HTTPS, política de conteúdo restrita na tela de acesso, dados da conta inseridos como texto e renovação de uso único para limitar a exposição. Evite scripts de terceiros na origem e preserve a política de conteúdo ao evoluir o frontend. [OWASP — armazenamento de credenciais no navegador](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html#html5-web-storage-api)

## Integridade do cadastro

A API grava a identidade de acesso e o perfil de usuário juntos, com o mesmo identificador, em uma transação. O envio da confirmação acontece depois da gravação. O MySQL exige o perfil ao gravar a identidade e bloqueia a exclusão isolada de um perfil vinculado.

A migração `ExigirPerfilDaContaIdentidade` requer janela de manutenção. Com as escritas pausadas, confira se existem contas antigas sem perfil antes de executá-la. Caso a consulta retorne linhas, valide e restaure os vínculos antes de prosseguir. A migração preserva os cadastros existentes e o MySQL recusa a nova restrição enquanto houver órfãos.

```sql
SELECT identidade.Id
FROM identidades_usuario AS identidade
LEFT JOIN usuarios AS perfil ON perfil.Id = identidade.Id
WHERE perfil.Id IS NULL;
```

## Testar no Mac

1. Confirme o MySQL local em User Secrets e autorize o certificado HTTPS com `dotnet dev-certs https --trust`. Configure o [SMTP de desenvolvimento](#smtp-de-desenvolvimento).
2. Inicie o perfil **Meio Desenvolvimento**. Ele aplica as migrações e configura termos fictícios para testes.
3. Abra [Acesso ao Meio](https://localhost:5080/acesso), crie uma conta de teste e confirme o e-mail. Se a conta já existe e está pendente, use [Reenviar confirmação](https://localhost:5080/identidade/reenviar-confirmacao) com o mesmo endereço.
4. Entre e aceite os termos. Atualize a página para conferir a restauração da sessão. Abra o [Swagger](https://localhost:5080/swagger) na mesma origem e execute `GET /api/acesso/conta`. O Swagger também aceita um JWT pelo botão **Authorize**.
5. Em **Ferramentas do desenvolvedor → Aplicativo → Armazenamento local**, verifique a chave `meio.sessao`. Faça logout para confirmar que ela desaparece. Use dados fictícios e evite copiar os tokens para logs ou mensagens.

```sh
dotnet run --project src/backend/Meio.Api --launch-profile "Meio Desenvolvimento"
```

Em Development, a API gera uma chave temporária na memória por padrão. Para manter o JWT válido após reinicializações locais, configure uma chave no User Secrets.

```sh
dotnet user-secrets set "Identidade:ChaveAssinatura" "$(openssl rand -base64 32)" --project src/backend/Meio.Api
```

## SMTP de desenvolvimento

No cadastro, o titular informa nome, e-mail e senha. A API usa o e-mail informado como destinatário. O titular completa o cadastro pelo navegador, em computador ou celular, no sistema operacional de sua preferência. A equipe do Meio configura o remetente e o provedor uma vez por ambiente.

Para entregar no Outlook ou em outra caixa de entrada, configure um provedor SMTP antes de iniciar a API. Adicione as chaves abaixo ao User Secrets de `Meio.Api`, preservando a conexão do MySQL. Na raiz do projeto, use `dotnet user-secrets set "Correio:Servidor" "<host do provedor>" --project src/backend/Meio.Api` e repita para as demais chaves não confidenciais. Para a senha, edite o arquivo de segredos local ou informe-a com entrada oculta no zsh.

| Chave | Valor |
| --- | --- |
| `Correio:Servidor` | Host SMTP informado pelo provedor |
| `Correio:Porta` | Porta STARTTLS do provedor, geralmente `587` |
| `Correio:Remetente` | Endereço autorizado pelo provedor |
| `Correio:UsarStartTls` | `true` |
| `Correio:Usuario` e `Correio:Senha` | Credenciais SMTP, se exigidas. Guarde os valores somente no User Secrets |

```zsh
read -rs 'meio_senha_smtp?Senha SMTP: ' &&
  dotnet user-secrets set "Correio:Senha" "$meio_senha_smtp" --project src/backend/Meio.Api
unset meio_senha_smtp
```

Reinicie a API depois de configurar o provedor. Para uma conta pendente, peça o reenvio e consulte a caixa de entrada e o lixo eletrônico. O log da API registra o código SMTP em caso de falha, sem gravar o endereço do destinatário, a senha ou o código de confirmação. O reenvio aceita uma tentativa por minuto por conta pendente e dá a mesma resposta pública para qualquer endereço.

### Teste local com smtp4dev

Se você ainda não configurou um provedor, o perfil de desenvolvimento envia para o smtp4dev em `127.0.0.1:1025`. O smtp4dev é uma ferramenta local do projeto e não exige Docker. Rode o comando na raiz, mantenha o terminal aberto e acesse a [caixa SMTP local](http://localhost:8025). A caixa recebe as mensagens de cadastro, reenvio e recuperação. Para testar a entrega no Outlook, use a configuração do provedor acima. [Ambiente de desenvolvimento](ambiente-desenvolvimento.md#6-iniciar-o-smtp-de-desenvolvimento)

```sh
dotnet tool restore
dotnet tool run smtp4dev --smtpport=1025 --urls=http://localhost:8025 --allowremoteconnections- --imapport=1143 --pop3port=1110
```

Com esses argumentos, o smtp4dev aceita conexões apenas da própria máquina. A API aceita SMTP sem TLS apenas em Development para um endereço IP de loopback e sem credenciais. A captura em arquivos `.eml` deve ser habilitada explicitamente com `Correio:UsarCaixaLocal=true` e é usada nos testes automatizados.

#### Cadastro, confirmação e primeiro login no Chrome

1. Abra uma janela anônima do Chrome com a API no perfil **Meio Desenvolvimento**. Vá para [Criar conta](https://localhost:5080/identidade/cadastrar), informe um nome, um e-mail de teste novo e uma senha com pelo menos 12 caracteres, incluindo maiúscula, minúscula, número e símbolo. Clique em **Criar conta**.
2. Na mesma janela, abra o [smtp4dev](http://localhost:8025/) em outra aba. Localize a mensagem mais recente **Confirme seu e-mail no Meio** pelo endereço informado. Abra o link da mensagem e clique em **Confirmar e-mail** na página do Meio. Confira se aparece **E-mail confirmado.**
3. Clique em **Entrar no Meio**, informe o mesmo e-mail e senha e clique em **Entrar**. Confira se o nome cadastrado aparece. Para seguir ao painel, marque o aceite dos termos, clique em **Confirmar** e escolha **Abrir painel**. A conta nova pode então solicitar o cadastro da empresa.

Se a mensagem não aparecer, confira se o smtp4dev está rodando, atualize a caixa, confira o endereço informado e peça **Reenviar confirmação** na [página de acesso](https://localhost:5080/acesso). O smtp4dev captura o e-mail no ambiente local.

## Publicar na VPS

- Na configuração de produção, fora do Git, configure `Identidade__OrigemPublica` com o domínio HTTPS usado no navegador e `Identidade__ChaveAssinatura` com uma chave aleatória em Base64 de pelo menos 32 bytes. Gere uma chave exclusiva por ambiente e compartilhe-a entre instâncias da mesma API. Guarde-a fora do Git.
- Configure `Correio__Servidor`, `Correio__Porta`, `Correio__Remetente`, `Correio__Usuario` e `Correio__Senha` para SMTP com STARTTLS. Defina os termos reais em `Cadastro__VersaoTermos` e `Cadastro__EnderecoTermos`.
- Configure `AllowedHosts`, o TLS do proxy reverso e `SegurancaApi__ProxyConfiavel`. Preserve as chaves de Data Protection para os links de confirmação e recuperação.
- Após a troca do fluxo, os usuários entram novamente com seu e-mail e senha. O novo login reaproveita o banco de contas e sessões. As tabelas do emissor anterior foram preservadas por compatibilidade com as migrações e ficam fora do fluxo ativo.
- Configure a criação inicial dos operadores e teste o primeiro acesso pela ativação por e-mail. [Operadores iniciais](operadores-iniciais.md#produção-na-vps)
- Homologue a entrega de e-mail, a recuperação e as permissões por empresa no domínio real. A função de operador é concedida no Meio pelo identificador local do usuário.

[Segurança da API](seguranca-api.md) · [Swagger](swagger-api.md)
