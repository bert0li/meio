# Publicação em produção: situação após a remoção do Docker

**Situação em 12/12/2026:** o Meio não tem um processo de publicação em produção. O Docker foi retirado de todo o repositório, inclusive da publicação na VPS. O desenvolvimento roda direto na máquina. [Ambiente de desenvolvimento](ambiente-desenvolvimento.md)

A forma de publicar será definida quando houver necessidade. Pode voltar a ser Docker ou outra opção, como o .NET publicado em um serviço `systemd` atrás de um proxy reverso.

## O que deixou de funcionar

O deploy na VPS não funciona mais como estava. Foram removidos:

| Arquivo removido | Função que exercia |
| --- | --- |
| `Dockerfile` | Gerava a imagem da API (`dotnet publish`) e o bundle de migrações do EF Core. Rodava a API com usuário sem privilégios e o diretório de chaves `/chaves` |
| `.dockerignore` | Limitava o contexto de build ao código de `src/` |
| `compose.yaml` | MySQL 8.4 interno com volume persistente, a API exposta só no loopback da VPS e o serviço `migrador`, que executava as migrações |
| `deploy/publicar.sh` | Publicação controlada: trava por ambiente, conferência e classificação das migrações, janela de manutenção, criação da conta `meio_api` e liberação da API após `/health/ready` |
| `.env.example` | Modelo das senhas do MySQL e das portas usadas pelo Compose |
| `compose.dev.yaml` e `compose.smtp.dev.yaml` | MySQL e Mailpit de desenvolvimento, substituídos por MySQL local e smtp4dev |

Uma instalação que já esteja rodando na VPS continua no ar com a versão publicada. O que não existe mais no repositório é o caminho para publicar uma nova versão ou recriar o ambiente.

## Como restaurar a versão anterior

Os arquivos continuam no histórico do Git. A última revisão que os contém é `e73c61a` ("alteração no layout do perfil do usuário"). Para trazê-los de volta para a pasta de trabalho, rode na raiz do repositório:

```sh
git checkout e73c61a -- Dockerfile .dockerignore compose.yaml .env.example deploy/publicar.sh
```

Para consultar um arquivo sem restaurá-lo, use `git show e73c61a:compose.yaml`. As instruções antigas de operação estão nos mesmos documentos daquela revisão, por exemplo `git show e73c61a:docs/migracoes-automaticas-operacao.md`.

## O que continua no código e serve para a próxima publicação

O código da API não depende do Docker e não foi alterado. Estes recursos continuam disponíveis para qualquer forma de publicação:

- **Migração de publicação.** `dotnet Meio.Api.dll --conferir-migracoes` e `--aplicar-migracoes` (`MigracaoPublicacao.cs`). Lêem `ConnectionStrings__DefaultConnection`, `MEIO_REVISAO_IMAGEM` (identificação da revisão publicada), `MEIO_AMBIENTE`, `MEIO_MIGRACOES_APROVADAS` e `MEIO_MANUTENCAO_ATIVA`. Aplicam um bloqueio no MySQL e executam o bundle de migrações. Esse bundle era gerado pelo `Dockerfile` com `dotnet ef migrations bundle` e precisa ser gerado por um novo processo.
- **Classificação de riscos.** [riscos-migracoes.json](../src/backend/Meio.Api/Migracoes/riscos-migracoes.json), com as categorias `comum`, `risco` e `manutencao`. [Operação das migrações](migracoes-automaticas-operacao.md#classificação-e-aprovação)
- **Saúde.** `/health/live` e `/health/ready`. A prontidão retorna `503` com migrações pendentes.
- **Segurança.** `AllowedHosts`, proxy confiável, HTTPS obrigatório e diretório de chaves (`Sessao__DiretorioChaves`). [Segurança da API](seguranca-api.md)

## O que a próxima publicação precisa cobrir

Os itens abaixo eram atendidos pelos arquivos removidos.

1. Gerar o `dotnet publish` em Release e o bundle de migrações da mesma revisão.
2. Hospedar o MySQL 8.4 sem exposição pública, com backup e restauração ensaiados.
3. Usar duas credenciais: uma de migração, com permissão de alterar o esquema, e `meio_api`, só com `SELECT`, `INSERT`, `UPDATE` e `DELETE`.
4. Rodar a API com usuário sem privilégios, só no loopback, atrás de um proxy reverso com TLS.
5. Persistir o diretório de chaves do Data Protection entre versões. Sem ele, links de confirmação e recuperação e sessões em andamento deixam de valer.
6. Guardar a configuração de produção (JWT, SMTP, Asaas, `AllowedHosts`) fora do Git e com acesso restrito.
7. Conferir e classificar as migrações, respeitar aprovação e janela de manutenção e liberar a nova versão só após `/health/ready`.
