# Meio — migrações automáticas do MySQL

Aplicar as migrações versionadas do EF Core automaticamente ao iniciar o ambiente local e ao publicar uma versão na VPS.

## Escopo

- Usar as migrações existentes do Meio e o provider oficial da Oracle para MySQL.
- Automatizar a aplicação no Mac e na VPS, incluindo a primeira instalação e as atualizações.

Hoje o guia orienta a aplicar as migrações separadamente. O Compose aguarda a saúde do MySQL, e a API retorna prontidão `503` enquanto houver migrações pendentes. [Guia do backend](backend-desenvolvimento-e-vps.md) · `compose.yaml`, removido em 12/12/2026. [Publicação em produção](publicacao-producao.md)

## Fluxos de execução

| Ambiente | Gatilho | Como |
| --- | --- | --- |
| Mac | Ao iniciar o perfil de desenvolvimento da API | Aplicar as pendências antes de servir requisições, com habilitação explícita no perfil e somente para o banco local autorizado. |
| VPS | Antes de liberar cada nova versão | Executar um serviço de migração de curta duração com credencial própria. Validar um bundle do EF Core gerado da mesma revisão da API com o provider e o MySQL do projeto. Liberar a nova API após o sucesso e manter a verificação de prontidão. |

No deploy, garantir uma execução por banco, registrar o resultado e impedir a liberação da nova versão se a migração falhar. O processo web usa uma credencial de execução sem permissão para alterar a estrutura. [Aplicação de migrações no EF Core](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying) · [Ordem de inicialização no Docker Compose](https://docs.docker.com/compose/how-tos/startup-order/)

## Aprovação em produção

**Decisão confirmada.** Apenas migrações de risco precisam de aprovação. O deploy aplica automaticamente as migrações comuns e executa as de risco após a aprovação.

**Classificação proposta.** Registrar o risco por migração junto ao código e revisar o SQL da mudança. Uma migração comum deve ser compatível com a API que já está em execução e ter baixo impacto operacional. Mudanças destrutivas, incompatíveis, com SQL de impacto incerto ou que possam bloquear tabelas exigem aprovação. Quando faltar classificação, o deploy aguarda revisão.

**Janela de manutenção.** A publicação de migrações incompatíveis com a API em execução pode usar uma janela de manutenção. A proposta é agendar a janela, aprovar a revisão exata a publicar, pausar o tráfego e as tarefas de escrita, confirmar um ponto de recuperação e executar o migrador. Retomar o tráfego quando a nova API passar na verificação de prontidão. Em caso de falha, manter a manutenção até confirmar um esquema compatível ou concluir a recuperação.

**Falha após o início.** Bloquear a publicação e conservar os logs e o histórico. O MySQL pode confirmar operações de estrutura separadamente, então uma falha no meio da migração pode deixar parte das alterações aplicada. Verificar o estado do banco antes de tentar novamente ou restaurar. [MySQL 8.4 — DDL atômico](https://dev.mysql.com/doc/refman/8.4/en/atomic-ddl.html)

## Inicialização local

**Decisão confirmada.** A migração será disparada ao iniciar o perfil de desenvolvimento da API no IDE ou pelo terminal.

Criar um perfil versionado que habilite a migração em `Development` e preserve as credenciais nos User Secrets. Antes de migrar, validar que o destino é o MySQL de desenvolvimento autorizado no Mac, incluindo a porta publicada em loopback quando o banco estiver no Docker. Testes e outros perfis ficam com a migração na inicialização desabilitada. Se não houver pendências, a API segue normalmente. Se houver falha ou um destino inválido, interromper a inicialização e registrar o motivo sem expor credenciais. [Guia do backend](backend-desenvolvimento-e-vps.md)

## Sequência de implementação

| Etapa | Entrega | Critério de aceite |
| --- | --- | --- |
| 1. Perfil local | Adicionar o perfil e aplicar as migrações pendentes antes da inicialização da API. | Um banco local vazio é preparado ao abrir a API, uma segunda execução identifica o banco atualizado e um endereço remoto é rejeitado antes da tentativa de alteração. |
| 2. Artefato e credenciais | Criar o bundle da mesma revisão da API e um serviço de migração que termina após executar. Provisionar credenciais separadas para execução e migração, incluindo volumes MySQL existentes. | O serviço migra um MySQL 8.4 temporário usando o provider Oracle. A API consulta e grava seus dados com sua credencial, e essa credencial não consegue alterar a estrutura. O migrador inicia só com configuração de banco. |
| 3. Publicação e aprovação | Encadear a publicação na VPS. Aguardar o banco, classificar as migrações pendentes, serializar o deploy no ambiente, executar um migrador novo para a revisão e aguardar a prontidão da nova API. Vincular aprovações de risco à revisão e ao ambiente. | Mudanças comuns seguem sem intervenção. Revisões sem classificação ou sem aprovação de risco aguardam antes de alterar o banco. Uma falha do migrador impede a liberação da nova API. |
| 4. Recuperação e documentação | Documentar o fluxo de manutenção e testar banco vazio, atualização com dados, reaplicação, execução concorrente e falha após alteração parcial. | Durante o exercício de falha, a nova versão fica bloqueada, a falha fica registrada e a recuperação é decidida com base no esquema e no histórico de migrações. |

O serviço de migração fica sem reinício automático. Em uma falha após iniciar mudanças, a equipe confirma o estado do banco antes de retomar. O fluxo de publicação usa o código de saída do migrador da própria revisão e o readiness da nova API. A conectividade do MySQL e o sucesso de um contêiner de uma publicação anterior não autorizam por si só a próxima versão.

Os testes de implementação confirmarão o comportamento do bundle com o provider Oracle, o caminho de recuperação e a arquitetura de destino da VPS. As decisões de funcionamento estão prontas para revisão.

A configuração entregue e o procedimento de publicação estão no [guia de migrações automáticas](migracoes-automaticas-operacao.md).
