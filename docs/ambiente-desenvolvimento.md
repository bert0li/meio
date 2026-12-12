# Ambiente de desenvolvimento do Meio no Windows e no macOS

O desenvolvimento roda direto na máquina, sem Docker. Clone o repositório, instale os quatro requisitos abaixo, restaure as ferramentas do projeto e inicie a API.

| Requisito | Versão | Onde está fixada |
| --- | --- | --- |
| .NET SDK | 10.0.100 ou feature band posterior da linha 10.0 | [global.json](../global.json) (`rollForward: latestFeature`) |
| MySQL Server | 8.4 LTS | Versão adotada pelo projeto, a mesma usada até então na produção |
| Ferramentas .NET do projeto | `dotnet-ef` 10.0.16 e `smtp4dev` 3.15.0 | [.config/dotnet-tools.json](../.config/dotnet-tools.json) |
| Git e um editor | VS Code com a extensão C# ou Visual Studio / Rider | — |

O SMTP de desenvolvimento é o **smtp4dev**, instalado como ferramenta local do projeto. Ele substitui o Mailpit, que exigia Docker, e usa as mesmas portas: SMTP em `127.0.0.1:1025` e caixa de mensagens em <http://localhost:8025>. O `appsettings.Development.json` já aponta para essa porta.

Os comandos `dotnet` são iguais nos dois sistemas. Quando a sintaxe muda, o guia mostra a versão para o terminal do macOS (zsh) e para o PowerShell do Windows. Execute tudo na raiz do repositório.

## 1. Instalar o .NET SDK 10

- **macOS:** baixe o instalador `.pkg` do SDK 10 em [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0). Escolha **Arm64** para Mac com Apple Silicon e **x64** para Mac Intel.
- **Windows:** baixe o instalador do SDK 10 na mesma página ou use `winget install Microsoft.DotNet.SDK.10`.

Confira na raiz do repositório. O comando deve mostrar uma versão `10.0.1xx` ou posterior da linha 10.0. Se aparecer erro de SDK não encontrado, a versão instalada é anterior à exigida pelo `global.json`.

```sh
dotnet --version
```

## 2. Instalar e preparar o MySQL 8.4

### macOS

Com o [Homebrew](https://brew.sh) instalado:

```zsh
brew install mysql@8.4
brew services start mysql@8.4
```

A fórmula `mysql@8.4` não é ligada ao `PATH` automaticamente. Siga a orientação exibida pelo `brew` ao final da instalação para adicionar o cliente `mysql` ao `PATH`, ou use o caminho completo informado por ele. O MySQL sobe em `127.0.0.1:3306` com o usuário `root` sem senha. Defina uma senha local com `mysql_secure_installation`. [Fórmula mysql@8.4](https://formulae.brew.sh/formula/mysql@8.4)

Como alternativa sem Homebrew, use o instalador DMG do MySQL Community Server 8.4 LTS. [Instalação no macOS](https://dev.mysql.com/doc/refman/8.4/en/macos-installation-notes.html)

### Windows

Baixe o **MySQL Installer** ou o MSI do MySQL Community Server **8.4 LTS** em [dev.mysql.com/downloads](https://dev.mysql.com/downloads/mysql/). Na configuração, mantenha a porta `3306`, defina a senha do `root` e deixe o serviço do Windows iniciar automaticamente. Use o **MySQL 8.4 Command Line Client**, instalado junto, para os comandos SQL abaixo.

### Criar os bancos e o usuário local

Entre como `root` no cliente `mysql` e execute o SQL. Troque a senha por uma de uso exclusivo local. O banco `meio` atende a API. O banco `meio_teste` atende os testes de integração e pode ser apagado a qualquer momento.

```sql
CREATE DATABASE IF NOT EXISTS meio CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
CREATE DATABASE IF NOT EXISTS meio_teste CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
CREATE USER IF NOT EXISTS 'meio'@'localhost' IDENTIFIED BY 'troque-esta-senha-local';
CREATE USER IF NOT EXISTS 'meio'@'127.0.0.1' IDENTIFIED BY 'troque-esta-senha-local';
GRANT ALL PRIVILEGES ON meio.* TO 'meio'@'localhost', 'meio'@'127.0.0.1';
GRANT ALL PRIVILEGES ON meio_teste.* TO 'meio'@'localhost', 'meio'@'127.0.0.1';
```

O nome `meio` do banco é obrigatório. O perfil de desenvolvimento só aplica migrações quando o servidor é `localhost`, `127.0.0.1` ou `::1` e o banco é `meio`. [Migrações locais](migracoes-automaticas-operacao.md)

**Diferença entre Windows e Linux.** O MySQL usa `lower_case_table_names=1` no Windows, `2` no macOS e `0` no Linux da VPS. No Windows, nomes de tabela não diferenciam maiúsculas de minúsculas. O EF Core gera o SQL com os nomes corretos, então o Meio funciona igual nos três sistemas. Em SQL escrito à mão, como scripts e migrações com `migrationBuilder.Sql`, respeite a grafia exata das tabelas (`AspNetUsers`, `OpenIddictTokens`, `usuarios`). Um erro de caixa passa no Windows e falha em produção. Não altere essa opção depois de o MySQL ser inicializado. [Sensibilidade de identificadores](https://dev.mysql.com/doc/refman/8.4/en/identifier-case-sensitivity.html)

## 3. Restaurar as ferramentas do projeto

```sh
dotnet tool restore
```

O comando instala, só para este repositório, as versões fixadas no manifesto. Depois dele, `dotnet ef` e `dotnet tool run smtp4dev` ficam disponíveis na raiz. Não é preciso instalar ferramentas globais. Repita o comando quando o manifesto mudar.

A versão do `dotnet-ef` acompanha a dos pacotes EF Core do projeto. Ao atualizar uma, atualize a outra.

## 4. Confiar no certificado HTTPS de desenvolvimento

A API roda em `https://localhost:5080`. Crie e confie no certificado local uma vez por máquina. O macOS pede a senha do usuário e o Windows mostra um aviso de segurança para confirmar.

```sh
dotnet dev-certs https --trust
```

[Certificado de desenvolvimento](https://learn.microsoft.com/aspnet/core/security/enforcing-ssl#trust-the-aspnet-core-https-development-certificate)

## 5. Configurar a conexão nos User Secrets

A API lê `ConnectionStrings:DefaultConnection` dos User Secrets do projeto `Meio.Api`. O valor fica no perfil do usuário, fora do repositório. Use a senha definida no passo 2.

```sh
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Port=3306;Database=meio;User ID=meio;Password=troque-esta-senha-local" --project src/backend/Meio.Api
```

O comando fica no histórico do terminal. Use somente uma senha local de desenvolvimento. Para conferir as chaves gravadas, rode `dotnet user-secrets list --project src/backend/Meio.Api`. As demais chaves locais, como operadores iniciais e Asaas Sandbox, estão em [Operadores iniciais](operadores-iniciais.md) e na [primeira entrega web](frontend-primeira-entrega-operacao.md).

## 6. Iniciar o SMTP de desenvolvimento

Deixe um terminal aberto com o smtp4dev durante os testes de cadastro, confirmação de e-mail e ativação de operadores.

```sh
dotnet tool run smtp4dev --smtpport=1025 --urls=http://localhost:8025 --allowremoteconnections- --imapport=1143 --pop3port=1110
```

| Argumento | Efeito |
| --- | --- |
| `--smtpport=1025` | Porta SMTP usada pelo `appsettings.Development.json`. O padrão do smtp4dev seria `25` |
| `--urls=http://localhost:8025` | Caixa de mensagens no navegador. O padrão seria `5000` |
| `--allowremoteconnections-` | Aceita conexões só do próprio computador (loopback) |
| `--imapport=1143 --pop3port=1110` | Tira IMAP e POP3 das portas padrão `143` e `110`, que podem estar ocupadas ou exigir permissão |

Abra <http://localhost:8025> para ver as mensagens. Elas ficam guardadas entre execuções na pasta de dados do usuário do smtp4dev. Encerre com `Ctrl+C`. A API aceita SMTP sem TLS somente em `Development`, para endereço de loopback e sem credenciais. [Opções do smtp4dev](https://github.com/rnwood/smtp4dev/blob/master/docs/Configuration.md)

## 7. Compilar, testar e iniciar a API

```sh
dotnet restore Meio.slnx
dotnet build Meio.slnx
dotnet run --project src/backend/Meio.Api --launch-profile "Meio Desenvolvimento"
```

O perfil **Meio Desenvolvimento** aplica as migrações pendentes no banco `meio` antes de iniciar. Abra <https://localhost:5080>. Para hot reload, use `dotnet watch run` na pasta `src/backend/Meio.Api`. No VS Code, abra a raiz do repositório e pressione **F5** com a configuração **Meio Desenvolvimento**.

| Endereço | O que verifica |
| --- | --- |
| <https://localhost:5080/health/ready> | Conexão com o MySQL e ausência de migrações pendentes |
| <https://localhost:5080/swagger> | Swagger UI, somente em Development |
| <http://localhost:8025> | Mensagens capturadas pelo smtp4dev |

## 8. Rodar os testes de integração

Sem configuração, os testes que dependem do MySQL ficam como **Inconclusive** e os demais rodam normalmente. Para executá-los, migre o banco `meio_teste` e informe a conexão pela variável `MEIO_TESTE_IDENTIDADE_MYSQL`. Use uma base limpa a cada rodada completa. Dados de uma rodada anterior podem gerar falhas falsas.

### macOS (zsh)

```zsh
export MEIO_TESTE_IDENTIDADE_MYSQL='Server=127.0.0.1;Port=3306;Database=meio_teste;User ID=meio;Password=troque-esta-senha-local'
ConnectionStrings__DefaultConnection="$MEIO_TESTE_IDENTIDADE_MYSQL" dotnet ef database update \
  --project src/backend/Meio.Api --startup-project src/backend/Meio.Api
dotnet test Meio.slnx
```

### Windows (PowerShell)

```powershell
$env:MEIO_TESTE_IDENTIDADE_MYSQL = 'Server=127.0.0.1;Port=3306;Database=meio_teste;User ID=meio;Password=troque-esta-senha-local'
$env:ConnectionStrings__DefaultConnection = $env:MEIO_TESTE_IDENTIDADE_MYSQL
dotnet ef database update --project src/backend/Meio.Api --startup-project src/backend/Meio.Api
Remove-Item Env:ConnectionStrings__DefaultConnection
dotnet test Meio.slnx
```

Para limpar a base antes de outra rodada, execute como `root` `DROP DATABASE meio_teste; CREATE DATABASE meio_teste CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;` e repita a migração.

Antes de entregar mudanças, rode também a verificação de formatação do [AGENTS.md](../AGENTS.md):

```sh
dotnet format whitespace Meio.slnx --verify-no-changes --no-restore
```

## 9. Criar uma migração

O `dotnet ef` usa a conexão dos User Secrets quando `ASPNETCORE_ENVIRONMENT` é `Development`.

```zsh
ASPNETCORE_ENVIRONMENT=Development dotnet ef migrations add NomeDaMigracao \
  --project src/backend/Meio.Api --startup-project src/backend/Meio.Api --output-dir Migracoes/MySql
```

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet ef migrations add NomeDaMigracao --project src/backend/Meio.Api --startup-project src/backend/Meio.Api --output-dir Migracoes/MySql
Remove-Item Env:ASPNETCORE_ENVIRONMENT
```

Classifique a nova migração em `riscos-migracoes.json` antes de publicar. [Migrações e publicação](migracoes-automaticas-operacao.md#criar-uma-migração)

## Problemas comuns

| Sintoma | Causa provável e correção |
| --- | --- |
| `A compatible .NET SDK was not found` | SDK anterior ao `global.json`. Instale o SDK 10 atual |
| API não inicia: "Configure o MySQL local do Meio" | Falta a conexão nos User Secrets, ou o servidor não é local, ou o banco não se chama `meio` |
| API não inicia: "o MySQL local não pôde ser migrado" | MySQL parado, senha errada ou usuário sem permissão no banco `meio` |
| `/health/ready` retorna `503` | MySQL indisponível ou migrações pendentes |
| E-mail de confirmação não aparece | smtp4dev não está rodando na porta `1025`. Confira o terminal do passo 6 e peça **Reenviar confirmação** |
| `Address already in use` ao iniciar o smtp4dev | Outra instância ou outro programa usa a porta `1025` ou `8025`. Encerre o processo que ocupa a porta |
| Navegador alerta sobre o certificado | Rode `dotnet dev-certs https --trust` e reinicie o navegador |
| `dotnet ef` não encontrado | Rode `dotnet tool restore` na raiz do repositório |

## Publicação em produção

O repositório não tem mais Docker nem processo de publicação. A situação e a forma de restaurar a versão anterior estão em [Publicação em produção](publicacao-producao.md).
