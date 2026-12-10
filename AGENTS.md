# Regras de desenvolvimento do Meio

Estas regras se aplicam a todo o repositório.

- Escreva em português do Brasil os nomes criados pelo projeto em código, testes e exemplos. Use nomes claros para tipos, métodos, parâmetros, variáveis, mensagens e comentários. Prefira identificadores sem acentos e texto com a grafia correta.
- Preserve nomes impostos pelo .NET, bibliotecas, ferramentas e contratos externos. Mantenha o idioma original de rotas, campos, valores e identificadores já publicados quando uma alteração quebraria a compatibilidade. Para novos contratos controlados pelo Meio, prefira português.
- Use quatro espaços para indentação no C#. Coloque chaves de blocos em linhas próprias e um comando por linha. Quebre declarações e chamadas longas em linhas alinhadas. Use 120 colunas como referência para manter a leitura.
- Aplique boas práticas de Clean Code. Mantenha métodos com uma responsabilidade clara, use nomes do negócio, evite duplicação e introduza abstrações quando houver um uso concreto.
- Antes de entregar mudanças de código, verifique a formatação com `dotnet format whitespace Meio.slnx --verify-no-changes --no-restore` e execute os testes da Solution.
- Registre em `docs/` as decisões que afetam o desenvolvimento, os contratos ou a operação do Meio.
