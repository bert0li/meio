# Meio — desenvolvimento do backend e execução em VPS

## Estado desta entrega

A Solution contém a API, a camada de casos de uso e a infraestrutura EF Core com o provider oficial da Oracle. A primeira entrega implementa simulações de regras. A API não recebe dados reais de clientes, não grava registros fiscais e não efetua chamadas para NFS-e, Serpro ou Asaas nesta etapa. Em produção, as rotas disponíveis desta entrega são os health checks.

| Área | Implementado | Ainda precisa de validação ou implementação |
| --- | --- | --- |
| Triagem | Avaliação simulada de CNPJ ativo, SIMEI, natureza jurídica, ocupação, tomadores CNPJ, outra empresa, estabelecimentos, empregados e faturamento projetado | Consultas oficiais, propriedade do CNPJ, exceções de empregados, receita anterior e persistência do cadastro |
| Receita | Limite anual por ano, proporcional no mês de abertura, marcos de alerta e cobertura do total | Conciliação de notas externas, cancelamentos, cobertura histórica, projeção e orientação contábil sobre excesso |
| NFS-e mensal | Dia fixo de 1 a 28 ou último dia, véspera, pausa, autorização, situação da conta e data da prestação explícita | Vigência da procuração, critérios de data fiscal e reautorização, tolerância de atraso, pedidos persistentes, idempotência e integração oficial |
| DAS e DASN-SIMEI | Data nominal e oficial, estados do DAS com evidência de pagamento e prazo normal da declaração | Geração da guia, conciliação, lembretes, débitos anteriores e casos especiais de declaração |
| Assinatura | Acesso por convite ativo ou pagamento confirmado e simulação dos marcos de atraso | Autenticação, ciclo do convite, definições sobre suspensão e reativação, checkout e webhooks |
| Operação e documentos | Health checks, análise do papel dos perfis e dos dados em [regras de negócio](regras-de-negocio.md) | Isolamento por empresa, autorização, guarda, acesso pós-cancelamento, documentos, auditoria e compartilhamento com a AGB |

## Ajustar uma regra provisória

Os parâmetros estão na seção `BusinessRules` de [appsettings.json](../src/backend/Meio.Api/appsettings.json). Use uma nova identificação em `Revision` quando aplicar uma revisão aprovada. Os anos no catálogo são explícitos. A simulação informa a ausência de regra para anos sem parâmetros. Depois de alterar a configuração, reinicie a API e rode os testes. A validação da configuração acontece no startup.

Os contratos temporários aceitam fatos de entrada para revisar cenários, como uma data oficial de pagamento que o Serpro já teria confirmado. Os fluxos reais deverão obter esses fatos em fontes autorizadas. Regras ainda sem definição, como o comportamento após perder a data de emissão mensal, ficam indicadas para revisão no resultado ou nesta documentação. Os percentuais e prazos são hipóteses de simulação, inclusive os efeitos de cinco e quinze dias na assinatura.

## Rodar no Mac

Requisitos iniciais são .NET SDK 10 e, para validar a persistência, um MySQL 8.0 ou posterior. Docker é opcional quando já houver MySQL local. Execute na raiz do projeto.

```sh
dotnet restore Meio.slnx
dotnet test Meio.slnx
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/backend/Meio.Api --urls http://localhost:5080
```

A API lê `ConnectionStrings:DefaultConnection` dos **User Secrets** do perfil local em `Development`. Em outra máquina, grave a conexão local por entrada padrão de `dotnet user-secrets set --project src/backend/Meio.Api`, usando um JSON com a chave `ConnectionStrings:DefaultConnection`. O arquivo compartilhado de configuração não contém credenciais.

| Endereço | O que verifica |
| --- | --- |
| `/health/live` | O processo responde |
| `/health/ready` | A conexão autenticada com o MySQL funciona. Retorna `503` enquanto a conexão estiver ausente ou indisponível |
| `/openapi/v1.json` | Contrato das rotas em Development |
| `/api/development/rule-previews/*` | Simulação local com dados fictícios. Use [Meio.Api.http](../src/backend/Meio.Api/Meio.Api.http) para exercitar as rotas |

Se preferir um MySQL separado para testes locais, prepare um arquivo `.env` a partir de `.env.example` e defina senhas diferentes para usuário e root. Execute `docker compose -f compose.yaml -f compose.dev.yaml up -d mysql`. Configure o User Secret para apontar para `127.0.0.1` na porta padrão local `3307`, com o usuário `meio` do contêiner. O MySQL local informado para o Mac usa a porta padrão `3306`.

## Executar em uma VPS Linux

A imagem .NET é gerada pelo `Dockerfile` e roda com usuário sem privilégios. Em Linux com Docker e Compose, use `.env` fora do controle de versão, com acesso restrito e senhas fortes. Use valores hexadecimais para as senhas desta configuração de exemplo.

```sh
docker compose config --quiet
docker compose up -d --build
curl --fail http://127.0.0.1:8080/health/ready
```

O Compose publica a API no loopback da VPS e mantém o MySQL na rede interna, com volume persistente. Use proxy reverso com TLS para acesso externo. Um MySQL gerenciado pode substituir o contêiner se a API receber `ConnectionStrings__DefaultConnection` pelo ambiente. O mesmo artefato pode rodar em Linux x64 ou ARM64 quando as imagens estiverem disponíveis para a arquitetura do host. As credenciais do Mac são específicas do ambiente de desenvolvimento.

Antes de habilitar clientes reais, implementar autenticação, isolamento de dados, persistência e migrations, homologar as integrações e ensaiar backup e restauração. O contexto EF Core desta entrega verifica conectividade e ainda não possui tabelas da aplicação.

## Verificações realizadas

- 16 testes unitários e de integração HTTP passaram. Incluem validação de entrada, alteração de parâmetro por configuração e rotas de simulação indisponíveis em produção.
- A API respondeu com prontidão HTTP `200` no MySQL local 8.0.42, usando o banco de desenvolvimento `meio`.
- A publicação Release e a validação dos arquivos Compose passaram. A execução do contêiner e a conexão com MySQL 8.4 ainda precisam ser verificadas com um Docker ativo.

[Microsoft — User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets?view=aspnetcore-10.0) · [Oracle — suporte a EF Core](https://dev.mysql.com/doc/connector-net/en/connector-net-entityframework-core.html) · [Docker — imagem oficial do MySQL](https://hub.docker.com/_/mysql)
