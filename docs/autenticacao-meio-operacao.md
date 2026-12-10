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

Por padrão, o JWT vale 10 minutos e a sessão dura até 8 horas, com limite de 60 minutos de inatividade. A API conta tempo desde a última chamada autenticada ou renovação. O navegador também verifica tempo desde a última interação. Use `Identidade__MinutosAcesso`, `Identidade__MinutosSessao` e `Identidade__MinutosInatividade` para ajustar esses limites. O cliente tenta renovar antes da expiração, mantém a sessão em caso de `429` e limpa a sessão quando a credencial de renovação é recusada. Dados no banco guardam apenas o hash SHA-256 do refresh token e os metadados de sessão.

Scripts que executam na origem podem ler os dois tokens no `localStorage`. O Meio usa HTTPS, política de conteúdo restrita na tela de acesso, dados da conta inseridos como texto e renovação de uso único para limitar a exposição. Evite scripts de terceiros na origem e preserve a política de conteúdo ao evoluir o frontend. [OWASP — armazenamento de credenciais no navegador](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html#html5-web-storage-api)

## Testar no Mac

1. Confirme o MySQL local em User Secrets e autorize o certificado HTTPS com `dotnet dev-certs https --trust`.
2. Inicie o perfil **Meio Desenvolvimento**. Ele aplica as migrações e configura termos fictícios para testes.
3. Abra [Acesso ao Meio](https://localhost:5080/acesso), crie uma conta de teste e confirme o e-mail. Sem SMTP, a aplicação grava mensagens `.eml` na pasta `meio-correio` do diretório temporário. Use `open "${TMPDIR%/}/meio-correio"` ou defina `Correio:DiretorioLocal`.
4. Entre e aceite os termos. Atualize a página para conferir a restauração da sessão. Abra o [Swagger](https://localhost:5080/swagger) na mesma origem e execute `GET /api/acesso/conta`. O Swagger também aceita um JWT pelo botão **Authorize**.
5. Em **Ferramentas do desenvolvedor → Aplicativo → Armazenamento local**, verifique a chave `meio.sessao`. Faça logout para confirmar que ela desaparece. Use dados fictícios e evite copiar os tokens para logs ou mensagens.

```sh
dotnet run --project src/backend/Meio.Api --launch-profile "Meio Desenvolvimento"
```

Em Development, a API gera uma chave temporária na memória por padrão. Para manter o JWT válido após reinicializações locais, configure uma chave no User Secrets.

```sh
dotnet user-secrets set "Identidade:ChaveAssinatura" "$(openssl rand -base64 32)" --project src/backend/Meio.Api
```

## Publicar na VPS

- Em `.env.runtime`, configure `Identidade__OrigemPublica` com o domínio HTTPS usado no navegador e `Identidade__ChaveAssinatura` com uma chave aleatória em Base64 de pelo menos 32 bytes. Gere uma chave exclusiva por ambiente e compartilhe-a entre instâncias da mesma API. Guarde-a fora do Git.
- Configure `Correio__Servidor`, `Correio__Porta`, `Correio__Remetente`, `Correio__Usuario` e `Correio__Senha` para SMTP com STARTTLS. Defina os termos reais em `Cadastro__VersaoTermos` e `Cadastro__EnderecoTermos`.
- Configure `AllowedHosts`, o TLS do proxy reverso e `SegurancaApi__ProxyConfiavel`. Preserve as chaves de Data Protection para os links de confirmação e recuperação.
- Após a troca do fluxo, os usuários entram novamente com seu e-mail e senha. O novo login reaproveita o banco de contas e sessões. As tabelas do emissor anterior foram preservadas por compatibilidade com as migrações e ficam fora do fluxo ativo.
- Homologue a entrega de e-mail, a recuperação e as permissões por empresa no domínio real. A função de operador é concedida no Meio pelo identificador local do usuário.

[Segurança da API](seguranca-api.md) · [Swagger](swagger-api.md)
