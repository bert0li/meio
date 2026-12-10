# Meio — operação das migrações automáticas

As migrações do EF Core são aplicadas ao iniciar o perfil local da API e, na VPS, por um serviço de migração executado durante a publicação. O processo web da VPS usa credencial própria sem permissão de alterar o esquema.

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

O perfil usa `Development` e `Migracoes:AplicarNoInicio=true`. Use `ConnectionStrings:DefaultConnection` nos User Secrets para o banco `meio` em `localhost`, `127.0.0.1` ou `::1`. A porta pode ser a do MySQL instalado no Mac ou a porta publicada pelo Docker no loopback. Mantenha a conexão local exclusiva para desenvolvimento. Use a configuração do [guia de autenticação](autenticacao-meio-operacao.md) para habilitar os endpoints de acesso. A API encerra a inicialização se o destino estiver incorreto ou a migração falhar. Testes e outros perfis não habilitam esse comportamento automaticamente.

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

1. Use um checkout limpo da revisão aprovada. Para atualizar uma instalação existente, preserve o nome do projeto Compose e o volume atual.
2. Configure `.env` com `MEIO_DB_ROOT_PASSWORD`, `MEIO_DB_PASSWORD` e a nova `MEIO_DB_API_PASSWORD`. Gere um valor hexadecimal de pelo menos 32 caracteres para a nova credencial. Preserve as senhas de root e do migrador já configuradas no volume existente. Use `.env.runtime` para o emissor do Meio e demais configurações da API.
3. Execute `./deploy/publicar.sh`. O script aguarda o banco existente, gera a imagem da revisão, consulta as migrações pendentes e provisiona a conta `meio_api` se necessário. A conta `meio` provisionada pelo Compose continua sendo usada pelo migrador.
4. O migrador usa o bundle EF Core contido na mesma imagem da API. O script libera a nova API após o sucesso do migrador e confirma `/health/ready`. Use `MEIO_AMBIENTE` para nomear o destino da aprovação. O padrão é `producao`.

Use um checkout de publicação por ambiente e preserve `.estado-publicacao/` entre atualizações. O diretório guarda a trava do deploy, os logs e o registro de uma publicação interrompida. O migrador também usa um bloqueio do MySQL que serializa a conferência e a aplicação por banco.

### Classificação e aprovação

Classifique cada nova migração em [riscos-migracoes.json](../src/backend/Meio.Api/Migracoes/riscos-migracoes.json) e revise o SQL no mesmo pull request. Uma migração pendente sem classificação válida bloqueia a publicação.

| Classificação | Quando usar | Publicação |
| --- | --- | --- |
| `comum` | Mudança compatível com a API em execução, com baixo impacto | Automática |
| `risco` | Mudança compatível com risco operacional, por exemplo um índice com volume relevante | Exige aprovação vinculada à revisão e ao ambiente |
| `manutencao` | Mudança incompatível ou que exige pausa nas escritas | Exige aprovação e autorização da janela |

O deploy identifica o valor exigido para aprovação na saída. A migração inicial é comum. As migrações que alteram a autenticação estão classificadas para manutenção. Uma instalação nova com essa migração ainda pendente segue a mesma classificação.

```sh
revisao=$(git rev-parse HEAD)
MEIO_MIGRACOES_APROVADAS="$revisao@producao" ./deploy/publicar.sh
```

Para uma migração de manutenção, confirme a janela e o ponto de recuperação antes de autorizar. Quando houver consumidores externos, pause também suas escritas. O script para o serviço da API e seus processos em segundo plano antes de aplicar as alterações.

```sh
revisao=$(git rev-parse HEAD)
MEIO_MIGRACOES_APROVADAS="$revisao@producao" \
MEIO_JANELA_AUTORIZADA="$revisao@producao" \
./deploy/publicar.sh
```

O fluxo usa as credenciais e o MySQL do Compose. Outros tipos de hospedagem do banco precisam de provisionamento equivalente da conta de migração e da conta de execução.

## Se a publicação falhar

Consulte `.estado-publicacao/<ambiente>.log` e `docker compose logs api`. Uma falha após iniciar a publicação deixa um registro `.pendente`. O MySQL pode ter aplicado parte das alterações de esquema. Compare o banco com o histórico do EF Core e decida entre concluir o reparo ou restaurar um backup compatível. Evite remover linhas do histórico para forçar a reaplicação.

Depois de verificar o banco e concluir a recuperação, execute `./deploy/publicar.sh --confirmar-recuperacao` com as aprovações da revisão, se ainda forem necessárias. Se a interrupção deixou um diretório `.lock`, confirme que nenhum processo de publicação está ativo antes de remover apenas esse diretório. Em uma migração incompatível, mantenha a manutenção até confirmar a prontidão da API com o esquema recuperado.

## Verificações realizadas

- O perfil local iniciou a API com um MySQL 8.4 vazio e passou pela segunda inicialização com o esquema atualizado.
- O bundle aplicou uma atualização com dados preexistentes. Duas execuções concorrentes aplicaram a migração uma vez. A conta da API conseguiu escrever dados e recebeu negativa ao tentar criar uma tabela.
- O deploy recusou migração sem classificação, aprovação ou janela aplicável. Um deploy autorizado concluiu e confirmou a prontidão. Uma falha de DDL simulada bloqueou a nova versão e a tentativa automática seguinte.
- A suíte .NET passou com 30 testes. Esses cenários usaram bancos temporários no Docker Desktop.
