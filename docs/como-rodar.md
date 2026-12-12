# Como rodar o Meio

Passo a passo curto para Windows e macOS. Os detalhes e a solução de problemas estão no [guia completo do ambiente](ambiente-desenvolvimento.md).

## Uma vez por máquina

1. **Instale o .NET SDK 10.** [Download](https://dotnet.microsoft.com/download/dotnet/10.0)
2. **Instale o MySQL 8.4 e deixe-o rodando na porta 3306.**
   - macOS: `brew install mysql@8.4` e depois `brew services start mysql@8.4`
   - Windows: instalador do MySQL Community Server 8.4 LTS em [dev.mysql.com](https://dev.mysql.com/downloads/mysql/)
3. **Crie os bancos e o usuário.** Entre no MySQL como `root` e rode:

   ```sql
   CREATE DATABASE meio CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
   CREATE DATABASE meio_teste CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
   CREATE USER 'meio'@'localhost' IDENTIFIED BY 'sua-senha-local';
   CREATE USER 'meio'@'127.0.0.1' IDENTIFIED BY 'sua-senha-local';
   GRANT ALL PRIVILEGES ON meio.* TO 'meio'@'localhost', 'meio'@'127.0.0.1';
   GRANT ALL PRIVILEGES ON meio_teste.* TO 'meio'@'localhost', 'meio'@'127.0.0.1';
   ```

## Uma vez por clone do repositório

Na raiz do projeto:

```sh
dotnet tool restore
dotnet dev-certs https --trust
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Port=3306;Database=meio;User ID=meio;Password=sua-senha-local" --project src/backend/Meio.Api
```

## Todo dia

Use dois terminais, ambos na raiz do projeto.

**Terminal 1. Caixa de e-mail de teste:**

```sh
dotnet tool run smtp4dev --smtpport=1025 --urls=http://localhost:8025 --allowremoteconnections- --imapport=1143 --pop3port=1110
```

**Terminal 2. Sistema:**

```sh
dotnet run --project src/backend/Meio.Api --launch-profile "Meio Desenvolvimento"
```

No VS Code, o terminal 2 pode ser trocado por **F5**.

## Onde acessar

| Endereço | O que é |
| --- | --- |
| <https://localhost:5080> | O sistema |
| <https://localhost:5080/swagger> | Documentação da API |
| <http://localhost:8025> | E-mails enviados pelo sistema, como confirmação de cadastro |

As migrações do banco são aplicadas automaticamente ao iniciar o sistema.

## Rodar os testes

```sh
dotnet test Meio.slnx
```

Sem configuração extra, os testes que usam banco aparecem como **Inconclusive**. Para rodá-los também, siga a [seção de testes do guia completo](ambiente-desenvolvimento.md#8-rodar-os-testes-de-integração).
