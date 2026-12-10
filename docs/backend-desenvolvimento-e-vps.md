# Meio — desenvolvimento do backend e execução em VPS

## Estado desta entrega

O backend usa .NET 10 e EF Core com o provider oficial da Oracle. A primeira migração cria 23 tabelas. Os endpoints de acesso e operação habilitam-se quando há configuração do MySQL. As simulações de regras continuam disponíveis somente em ambiente de desenvolvimento.

| Área | Disponível no código | Pendências antes do lançamento |
| --- | --- | --- |
| Cadastro e acesso | Confirmação de e-mail, senha protegida, sessão bearer, triagem persistida, cadastro de empresa por operador com referência da verificação e convite gratuito | Configurar SMTP, domínio, termos e operadores. Validar consulta oficial de enquadramento, recuperação de conta, MFA e políticas separadas por perfil |
| NFS-e | Tomadores CNPJ, serviços, rascunho com chave de idempotência, agendamento, pausa, retomada e consulta de registros | Procuração verificada, assinatura da DPS, fila durável, envio, reconciliação, eventos fiscais e PDF/XML do emissor |
| DAS e faturamento | Consulta à competência e cálculo da situação a partir de guia e pagamentos persistidos, leitura de receitas e declaração anual | Integra Contador, geração agendada e atualização de guia, conciliação de pagamentos, lembretes, apuração de receita externa e transmissão da declaração |
| Assinatura | Consultas de assinaturas e cobranças registradas | Checkout, renovação, cancelamento e webhooks autenticados do Asaas. Definir plano, valor e política de atraso |
| Operação e privacidade | Auditoria das escritas implementadas, controle de acesso por vínculo, consultas de documentos e avisos | Armazenamento privado e download de arquivos, atendimento AGB, exportação, retenção e recuperação operacional |

## Organização do backend

| Projeto | Responsabilidade |
| --- | --- |
| `Meio.Domain` | Entidades de negócio em `Entidade/`, dados e resultados das avaliações, regras fiscais e operacionais. Usa apenas a biblioteca padrão do .NET. |
| `Meio.Application` | Casos de uso. As simulações atuais chamam o domínio e acrescentam a revisão dos parâmetros ao resultado. Contratos de persistência, envio e integrações entram aqui quando um caso de uso precisar deles. |
| `Meio.Infrastructure` | Implementações ligadas a banco de dados e integrações externas. Contém o contexto EF Core. |
| `Meio.Api` | Contratos HTTP, validação de entrada, configuração, injeção de dependência e execução dos casos de uso. Carrega os valores de `RegrasDeNegocio` e fornece a mesma revisão às avaliações. |

`Application` depende de `Domain`. `Infrastructure` referencia `Application` e a API compõe essas camadas. Os mapeamentos Fluent API e as migrações ficam na infraestrutura. As simulações avaliam fatos em memória. Os casos de uso MEI ficam em `Meio.Application/Mei`, com rotas em `/api/mei` e seleção pelo regime da empresa. As interfaces de repositório ficam em `Meio.Application/Persistencia`. Os DTOs de leitura usam AutoMapper em perfis de mapeamento da API. Introduzir interfaces quando houver um contrato usado por uma regra ou caso de uso.

### Entidades persistíveis

Os tipos abaixo ficam em [Meio.Domain/Entidade](../src/backend/Meio.Domain/Entidade), no namespace `Meio.Domain.Entidade`.

| Área | Entidades |
| --- | --- |
| Cadastro e acesso | `Usuario`, `Empresa`, `VinculoEmpresa`, `Triagem`, `Convite`, `AutorizacaoFiscal` |
| NFS-e | `Tomador`, `ServicoPrestado`, `AgendamentoNotaFiscal`, `PedidoNotaFiscal`, `NotaFiscal`, `EventoNotaFiscal` |
| DAS e faturamento | `CompetenciaDas`, `GuiaDas`, `PagamentoDas`, `LancamentoReceita`, `DeclaracaoAnual` |
| Mensalidade | `Assinatura`, `CobrancaAssinatura` |
| Documentos e operação | `Documento`, `Aviso`, `RegistroAuditoria`, `Encaminhamento` |

Cada entidade tem identidade própria. Os registros da empresa incluem seu identificador, e as consultas da API usam o vínculo com a empresa para restringir o acesso. Uma competência do DAS pode ter várias guias. O pedido de NFS-e guarda os dados da emissão e pode existir antes da nota autorizada.

O modelo usa chaves compostas nas relações internas entre empresas. As tabelas, as restrições e a migração inicial estão em `Meio.Infrastructure/Persistencia`. Datas civis usam colunas `DATE` com conversão para `DateOnly` no domínio. Instantes são gravados em UTC, em colunas `datetime(6)`. Tipos de simulação continuam em `Regras/`. Tabelas técnicas, como histórico de migrations e estado da fila de processamento, pertencem à infraestrutura.

| Área | Implementado | Ainda precisa de validação ou implementação |
| --- | --- | --- |
| Triagem | Avaliação de CNPJ ativo, SIMEI, natureza jurídica, ocupação, tomadores CNPJ, outra empresa, estabelecimentos, empregados e faturamento projetado. Registro com a revisão dos parâmetros aplicada | Consultas oficiais, propriedade do CNPJ, exceções de empregados e receita anterior |
| Receita | Limite anual por ano, proporcional no mês de abertura, marcos de alerta e cobertura do total | Conciliação de notas externas, cancelamentos, cobertura histórica, projeção e orientação contábil sobre excesso |
| NFS-e mensal | Dia fixo de 1 a 28 ou último dia, pausa e retomada persistidas, rascunho com idempotência. Avaliação simulada da véspera, autorização, situação da conta e data da prestação | Vigência da procuração, critérios de data fiscal e reautorização, tolerância de atraso, processamento automático e integração oficial |
| DAS e DASN-SIMEI | Data nominal e oficial, estados do DAS com evidência de pagamento e prazo normal da declaração | Geração da guia, conciliação, lembretes, débitos anteriores e casos especiais de declaração |
| Assinatura | Emissão e aceite de convite, consulta de cobranças, avaliação dos marcos de atraso | Definições sobre suspensão e reativação, checkout e webhooks |
| Operação e documentos | Health checks, autorização por vínculo, auditoria de escritas e consulta de metadados dos documentos | Guarda dos arquivos, acesso pós-cancelamento, políticas de retenção e compartilhamento com a AGB |

## Ajustar uma regra provisória

A convenção de português e formatação está no [AGENTS.md](../AGENTS.md). Os endereços e campos HTTP das simulações têm os nomes do contrato já existente.

Os parâmetros estão na seção `RegrasDeNegocio` de [appsettings.json](../src/backend/Meio.Api/appsettings.json). Use uma nova identificação em `Revisao` quando aplicar uma revisão aprovada. Os anos no catálogo são explícitos. A simulação informa a ausência de regra para anos sem parâmetros. Depois de alterar a configuração, reinicie a API e rode os testes. A API valida a configuração na inicialização. Se houver sobrescritas de ambiente da seção anterior `BusinessRules`, atualize suas chaves para os nomes sob `RegrasDeNegocio` no arquivo de exemplo.

Os contratos temporários aceitam fatos de entrada para revisar cenários, como uma data oficial de pagamento que o Serpro já teria confirmado. Os fluxos reais deverão obter esses fatos em fontes autorizadas. Regras ainda sem definição, como o comportamento após perder a data de emissão mensal, ficam indicadas para revisão no resultado ou nesta documentação. Os percentuais e prazos são hipóteses de simulação, inclusive os efeitos de cinco e quinze dias na assinatura.

## Rodar no Mac

Requisitos iniciais são .NET SDK 10 e, para validar a persistência, um MySQL 8.0 ou posterior. Docker é opcional quando já houver MySQL local. Execute na raiz do projeto.

```sh
dotnet restore Meio.slnx
dotnet test Meio.slnx
ASPNETCORE_ENVIRONMENT=Development dotnet ef database update \
  --project src/backend/Meio.Infrastructure \
  --startup-project src/backend/Meio.Api
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/backend/Meio.Api --urls http://localhost:5080
```

A API lê `ConnectionStrings:DefaultConnection` dos **User Secrets** do perfil local em `Development`. Em outra máquina, grave a conexão local por entrada padrão de `dotnet user-secrets set --project src/backend/Meio.Api`, usando um JSON com a chave `ConnectionStrings:DefaultConnection`. O arquivo compartilhado de configuração não contém credenciais.

| Endereço | O que verifica |
| --- | --- |
| `/health/live` | O processo responde |
| `/health/ready` | A conexão autenticada com o MySQL funciona. Retorna `503` enquanto a conexão estiver ausente, indisponível ou com migrações pendentes |
| `/openapi/v1.json` | Contrato das rotas em Development |
| `/api/development/rule-previews/*` | Simulação local com dados fictícios. Use [Meio.Api.http](../src/backend/Meio.Api/Meio.Api.http) para exercitar as rotas |

Se preferir um MySQL separado para testes locais, prepare um arquivo `.env` a partir de `.env.example` e defina senhas diferentes para usuário e root. Execute `docker compose -f compose.yaml -f compose.dev.yaml up -d mysql`. Configure o User Secret para apontar para `127.0.0.1` na porta padrão local `3307`, com o usuário `meio` do contêiner. O MySQL local informado para o Mac usa a porta padrão `3306`.

## Cadastro e sessão

Em desenvolvimento, use `Cadastro__VersaoTermos=teste`, `Cadastro__RetornarCodigoEmDesenvolvimento=true` e `Cadastro__PermitirEmpresaDeTeste=true` para executar o roteiro local. Com esses controles, o código de confirmação é devolvido pela API e a empresa de teste pode ser vinculada pelo cliente. Use apenas dados fictícios nesse modo.

Em produção, configure a versão de termos publicada e os parâmetros SMTP e endereço HTTPS da interface pública em `Cadastro`. O endereço `/confirmar-email` na interface deve pedir o código do e-mail e a senha do cadastro e enviá-los ao `POST /api/acesso/confirmar-email`. O código de confirmação expira em 30 minutos. O aplicativo poderá usar `GET /api/acesso/conta` para obter o identificador do titular. O token de acesso obtido em `/api/acesso/entrar` deve ser recebido em HTTPS e enviado em `Authorization: Bearer`. Na primeira implantação, configurar operadores autorizados por `Cadastro__OperadoresMei__0` e chaves seguintes. A conta de cada operador também precisa ter e-mail confirmado.

O cadastro de empresa em produção depende de verificação externa de titularidade. Um operador pode registrar o cadastro em `/api/operacao/mei/empresas` com a referência da verificação. Isso não confirma enquadramento fiscal nem habilita integrações automaticamente. Para a gratuidade, o operador cria um convite para a empresa e seu titular autenticado efetua o aceite.

O AutoMapper 17.0.0 é usado somente para converter entidades e resultados para DTOs. Confirme os termos aplicáveis ao Meio e configure `AUTOMAPPER_LICENSE_KEY` para a implantação conforme a modalidade de licença. [NuGet — AutoMapper](https://www.nuget.org/packages/AutoMapper/17.0.0) · [AutoMapper — licenciamento](https://docs.automapper.io/en/latest/License-configuration.html)

## Executar em uma VPS Linux

A imagem .NET é gerada pelo `Dockerfile` e roda com usuário sem privilégios. Em Linux com Docker e Compose, use `.env` fora do controle de versão, com acesso restrito e senhas fortes. Use valores hexadecimais para as senhas desta configuração de exemplo.

```sh
docker compose config --quiet
docker compose up -d --build
curl --fail http://127.0.0.1:8080/health/ready
```

O Compose publica a API no loopback da VPS e mantém o MySQL na rede interna, com volume persistente. Use proxy reverso com TLS para acesso externo. Um MySQL gerenciado pode substituir o contêiner se a API receber `ConnectionStrings__DefaultConnection` pelo ambiente. O mesmo artefato pode rodar em Linux x64 ou ARM64 quando as imagens estiverem disponíveis para a arquitetura do host. As credenciais do Mac são específicas do ambiente de desenvolvimento.

Gere e revise o SQL com `dotnet ef migrations script`, apontando para os projetos de infraestrutura e API. Aplique a migração com credenciais de implantação, em uma etapa própria, antes de expor a API. O readiness verifica a conexão e a lista de migrações pendentes. O Compose aceita configurações adicionais não versionadas por `.env.runtime` e guarda as chaves de sessão no volume `chaves-api`. Proteja o arquivo de configuração e inclua o volume de chaves no procedimento de backup.

Antes de habilitar clientes reais, homologue as integrações fiscal e comercial, complete as etapas de segurança da tabela acima e ensaie backup e restauração do banco e dos documentos.

## Verificações realizadas

- 22 testes passaram. Incluem regras de negócio, validação de CNPJ numérico e alfanumérico, configuração dos perfis AutoMapper, modelo EF Core e endpoints HTTP.
- Em um banco temporário MySQL 8.4 no Docker Desktop, a migração inicial foi aplicada e a API respondeu com prontidão HTTP `200`. O roteiro HTTP também verificou cadastro, autenticação, isolamento entre empresas, triagem, tomadores, serviços, idempotência de rascunhos, pausa de agendamento e aceite de convite.

[Microsoft — User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets?view=aspnetcore-10.0) · [Oracle — suporte a EF Core](https://dev.mysql.com/doc/connector-net/en/connector-net-entityframework-core.html) · [Docker — imagem oficial do MySQL](https://hub.docker.com/_/mysql)
