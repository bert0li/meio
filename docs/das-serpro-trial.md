# DAS no Trial do Integra Contador

O Trial está disponível na T6 e pelo terminal. As chamadas usam somente o endereço de demonstração publicado pelo Serpro, o token público e os contribuintes fictícios dos exemplos.

## Teste no Chrome

1. Inicie o perfil **Meio Desenvolvimento**, entre como titular da empresa ativa e abra **Fiscal e documentos → DAS → Trial do Serpro**. O bloco e as rotas dependem de `Das:Trial:Habilitado`, de `Das:Simulacao:Habilitada` e do ambiente `Development`.
2. Clique em **Gerar guia no Trial**. A tela deve mostrar uma guia fictícia e oferecer o PDF.
3. Clique em **Atualizar guia no Trial**. O Meio solicita a data de consolidação de 15/03/2019 e mostra a guia devolvida. O Trial pode repetir o mesmo exemplo e a resposta não comprova recálculo fiscal.
4. Clique em **Consultar pagamentos no Trial**. Confira o tipo, a data e o valor retornados. No teste no Chrome, a demonstração retornou um **DARF fictício**. A consulta não marca competência como paga nem grava guias no histórico do titular.

## Teste pelo terminal

O comando roda a partir da raiz do Meio e dispensa iniciar a API web ou conectar ao banco.

```sh
dotnet run --project src/backend/Meio.Api --no-launch-profile -- testar-das-trial gerar
dotnet run --project src/backend/Meio.Api --no-launch-profile -- testar-das-trial atualizar 2019-03-15
dotnet run --project src/backend/Meio.Api --no-launch-profile -- testar-das-trial pagamentos
```

- **Gerar** chama `PGMEI / GERARDASPDF21` para a competência fictícia de janeiro de 2019. [Cenário PGMEI](https://apicenter.estaleiro.serpro.gov.br/documentacao/api-integra-contador/pt/cenarios_trial/cenarios_pgmei/)
- **Atualizar** repete o serviço com o campo opcional `dataConsolidacao`. O Trial pode devolver a mesma resposta de demonstração ou rejeitar uma variação do exemplo. Isso não comprova cálculo de encargos. [Contrato de geração](https://apicenter.estaleiro.serpro.gov.br/documentacao/api-integra-contador/pt/solucoes/integra-mei/pgmei/servicos/gerar_das/)
- **Pagamentos** chama `PAGTOWEB / PAGAMENTOS71` com o intervalo publicado no exemplo. A resposta pertence a um cenário independente da emissão e pode trazer outros tipos de documento. Ela não confirma o pagamento da guia fictícia gerada. [Cenário PAGTOWEB](https://apicenter.estaleiro.serpro.gov.br/documentacao/api-integra-contador/pt/cenarios_trial/cenarios_pagtoweb/)

O comando verifica o status HTTP, o status do envelope e a lista JSON em `dados`. Exibe apenas a contagem ou o motivo da falha. A confirmação fiscal com dados reais faz parte do [planejamento da T6](planejamento-das-t6.md).

## Resultado observado

As três chamadas ao Trial responderam com um registro fictício cada. A geração e a solicitação com data de consolidação devolveram PDFs com assinatura de arquivo PDF. O teste comprova a comunicação e a leitura dos retornos de demonstração. A variação da data de consolidação não comprova recálculo de encargos.

### Pagamento de DAS mensal do MEI

Os três cenários documentados de `PAGTOWEB / PAGAMENTOS71` foram consultados diretamente no Trial em 11/12/2026. O filtro por data de arrecadação, o filtro por código de receita e a combinação de data e valor devolveram HTTP 200 e o mesmo DARF fictício. Três variações com o filtro de tipo DAS também devolveram esse DARF. [Cenários de demonstração](https://apicenter.estaleiro.serpro.gov.br/documentacao/api-integra-contador/pt/cenarios_trial/cenarios_pagtoweb/)

A documentação geral ilustra um retorno de arrecadação do MEI para novembro de 2022, de R$ 151,44, com pagamento em 19/12/2022. [Exemplo oficial de retorno](https://apicenter.estaleiro.serpro.gov.br/documentacao/api-integra-contador/pt/solucoes/integra-pagamento/pagtoweb/exemplos/retorno_consulta_pagamento/)

Em 11/12/2026, um primeiro teste com os dados de novembro de 2022 em um banco descartável confirmou a exibição do pagamento na T6. A reprodução atual usa o fluxo de [conciliação local do exemplo][conciliacao]. A conciliação de dados reais depende da integração autenticada prevista no [planejamento da T6](planejamento-das-t6.md).

[conciliacao]: das-simulado.md#conciliação-do-exemplo-do-pagtoweb
