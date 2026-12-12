# Meio — operação das migrações automáticas

As migrações do EF Core são aplicadas ao iniciar o perfil local da API. A publicação em produção usava um serviço de migração em Docker, removido em 12/12/2026. Até haver um novo processo, a VPS não tem publicação automatizada. [Publicação em produção](publicacao-producao.md)

## Desenvolvimento no Mac

Selecione **Meio Desenvolvimento** no IDE ou inicie pelo terminal.

```sh
dotnet run --project src/backend/Meio.Api --launch-profile "Meio Desenvolvimento"
```

Para usar hot reload, execute na raiz do repositório.

```sh
dotnet watch --project src/backend/Meio.Api/Meio.Api.csproj run --launch-profile "Meio Desenvolvimento"
```

Na pasta `src/backend/Meio.Api`, `dotnet watch run` seleciona esse perfil automaticamente. Com MySQL configurado, o perfil disponibiliza também o login próprio. Em produção, configure a origem HTTPS, a chave JWT e o SMTP.

O perfil usa `Development` e `Migracoes:AplicarNoInicio=true`. Use `ConnectionStrings:DefaultConnection` nos User Secrets para o banco `meio` em `localhost`, `127.0.0.1` ou `::1`. A porta é a do MySQL instalado na máquina de desenvolvimento, normalmente `3306`. [Ambiente de desenvolvimento](ambiente-desenvolvimento.md) Mantenha a conexão local exclusiva para desenvolvimento. Use a configuração do [guia de autenticação](autenticacao-meio-operacao.md) para habilitar os endpoints de acesso. A API encerra a inicialização se o destino estiver incorreto ou a migração falhar. Testes e outros perfis não habilitam esse comportamento automaticamente.

## Criar uma migração

Use a API como projeto de destino e inicialização. A pasta de saída é relativa ao projeto da API.

```sh
ASPNETCORE_ENVIRONMENT=Development dotnet ef migrations add NomeDaMigracao \
  --project src/backend/Meio.Api \
  --startup-project src/backend/Meio.Api \
  --output-dir Migracoes/MySql
```

A fábrica lê a conexão de desenvolvimento dos User Secrets ou de `ConnectionStrings__DefaultConnection`. Classifique a nova migração no arquivo de riscos antes de publicar.

## Publicar na VPS

O fluxo com `deploy/publicar.sh` e Docker Compose foi removido. O executável da API mantém os comandos `--conferir-migracoes` e `--aplicar-migracoes`, e a classificação abaixo continua valendo para a próxima forma de publicação. [Publicação em produção](publicacao-producao.md)

### Classificação e aprovação

Classifique cada nova migração em [riscos-migracoes.json](../src/backend/Meio.Api/Migracoes/riscos-migracoes.json) e revise o SQL no mesmo pull request. Uma migração pendente sem classificação válida bloqueia a publicação.

| Classificação | Quando usar | Publicação |
| --- | --- | --- |
| `comum` | Mudança compatível com a API em execução, com baixo impacto | Automática |
| `risco` | Mudança compatível com risco operacional, por exemplo um índice com volume relevante | Exige aprovação vinculada à revisão e ao ambiente |
| `manutencao` | Mudança incompatível ou que exige pausa nas escritas | Exige aprovação e autorização da janela |

A aprovação é vinculada à revisão e ao ambiente, no formato `<revisao>@<ambiente>`, pela variável `MEIO_MIGRACOES_APROVADAS`. Para aplicar uma migração de manutenção, `MEIO_MANUTENCAO_ATIVA` também deve ter esse valor, com a API parada. A migração inicial é comum. As migrações que alteram a autenticação estão classificadas para manutenção.

## Verificações realizadas

- O perfil local iniciou a API com um MySQL 8.4 vazio e passou pela segunda inicialização com o esquema atualizado.
- O bundle aplicou uma atualização com dados preexistentes. Duas execuções concorrentes aplicaram a migração uma vez. A conta da API conseguiu escrever dados e recebeu negativa ao tentar criar uma tabela.
- O deploy recusou migração sem classificação, aprovação ou janela aplicável. Um deploy autorizado concluiu e confirmou a prontidão. Uma falha de DDL simulada bloqueou a nova versão e a tentativa automática seguinte.
- A suíte .NET passou com 30 testes, com bancos MySQL temporários.
