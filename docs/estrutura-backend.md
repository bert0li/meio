# Estrutura do backend do Meio

O backend segue a separação de pastas do CadastroUnico. No Meio, `Rotas` corresponde a `Controllers` da referência e reúne os endpoints implementados com Minimal APIs.

```text
src/backend/
├── Meio.Api/
│   ├── Configuracoes/
│   ├── Documentacao/
│   ├── Middleware/
│   ├── Migracoes/MySql/
│   ├── Rotas/                         Acesso, Mei e Simulacoes
│   ├── Seguranca/
│   ├── Servicos/                      Acesso e Saude
│   └── Program.cs
├── Meio.Application/
│   ├── Dtos/                          Acesso, Mei e Simulacoes
│   ├── InjecaoDeDependencia/
│   ├── Interfaces/Persistencia/
│   ├── Mapeamentos/                   Perfis AutoMapper
│   ├── Servicos/                      Mei e Regras
│   └── Validacoes/Mei/
├── Meio.Domain/
│   ├── Entidade/
│   └── Regras/
└── Meio.Infrastructure/
    ├── Dados/
    ├── InjecaoDeDependencia/
    ├── Mapeamentos/                   Fluent API
    ├── Modelos/
    └── Repositorios/
```

- **API.** Compõe a aplicação e a infraestrutura, publica rotas e concentra a configuração HTTP, os filtros e a autenticação. Em `Program.cs` ficam a inicialização, a ordem dos middlewares e o mapeamento das rotas.
- **Application.** Organiza serviços por funcionalidade, DTOs, validadores e perfis AutoMapper. As interfaces de persistência pertencem a esse projeto porque expressam as operações que os casos de uso solicitam.
- **Domain.** Mantém as entidades em `Entidade/` e as regras fiscais e operacionais em `Regras/`. Usa a biblioteca padrão do .NET.
- **Infrastructure.** Concentra contexto EF Core, mapeamentos Fluent API, modelos técnicos e implementações dos repositórios. A Application e a Infrastructure registram suas dependências nas respectivas pastas `InjecaoDeDependencia/`.

```mermaid
flowchart LR
    Api["Meio.Api"] --> Aplicacao["Meio.Application"]
    Api --> Infra["Meio.Infrastructure"]
    Api --> Dominio["Meio.Domain"]
    Infra --> Aplicacao
    Infra --> Dominio
    Aplicacao --> Dominio
```

O Meio segue essa direção de dependências para que os casos de uso possam operar pelas interfaces de persistência. Os nomes dos campos JSON, as regras fiscais, as rotas HTTP e o fluxo JWT continuam com os contratos atuais.

## Migrações MySQL

O contexto está em `Meio.Infrastructure/Dados`, e os arquivos de migração e o snapshot ficam em `Meio.Api/Migracoes/MySql`. Os IDs de migração foram preservados. O perfil do Mac e o bundle usado na VPS descobrem as migrações no assembly da API. [Operação das migrações](migracoes-automaticas-operacao.md) · [Microsoft — migrações em outro projeto](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/projects)
