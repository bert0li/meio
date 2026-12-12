# DAS no ambiente de desenvolvimento

A T6 fica em **Fiscal e documentos → DAS**, na busca de telas e no atalho **DAS do mês** de **Minha empresa**. O perfil **Meio Desenvolvimento** habilita `Das:Simulacao:Habilitada` e aplica as migrações ao iniciar. Use uma conta de titular com empresa aprovada e acesso ativo.

## Geração automática da competência anterior

Ao iniciar a API, a rotina calcula o mês anterior no fuso de Brasília e gera a primeira guia para empresas MEI com acesso ativo e abertas até o fim daquela competência. Ela verifica a cada cinco segundos se apareceu alguma empresa elegível sem guia, o que também cobre ativações depois da abertura do mês e retomadas após desligar a API. A rotina preserva a guia já registrada, inclusive quando ela foi gerada manualmente. Ela não emite outros meses nem atualiza guia vencida.

Para conferir no Chrome, consulte **Competência mais recente** sem clicar em **Gerar**. A guia gerada pela rotina aparece com **Geração: Automática** no detalhe. Anote o identificador `SIM-…`, reinicie a API, recarregue o painel e consulte novamente. A mesma guia deve aparecer, com o mesmo identificador e sem **Guias anteriores** quando só houver a primeira emissão.

## Teste no Chrome

1. Abra `https://localhost:5080/painel` e entre como titular. Para testar no celular, ative a emulação do Chrome e use, por exemplo, 390 × 844.
2. Em **DAS**, consulte a competência mais recente ou use o histórico por ano. O histórico começa no mês de abertura da empresa e mostra somente competências concluídas.
3. Abra a competência na janela central. Em um mês antigo ainda sem guia, selecione **Gerar guia de teste** e confirme. **Baixar guia de teste** entrega um PDF marcado como simulado, sem códigos de pagamento.
4. Na competência vencida, selecione **Gerar guia atualizada** e confirme. A guia nova tem um valor fictício com encargos e um novo limite para pagamento. O vencimento original permanece visível e o PDF anterior fica em **Guias anteriores**.
5. Clique em **Já paguei**. Sem evidência simulada, a tela mostra **Pagamento ainda não localizado**.
6. Com a guia dentro do limite simulado de pagamento, selecione **Simular pagamento no banco** e confirme. Essa ação só registra o recebimento no banco fictício. Clique novamente em **Já paguei** para consultar e obter **Pago · teste**.
7. Recarregue o painel, volte ao DAS e confirme que a competência e as versões das guias continuam disponíveis.

## Conciliação do exemplo do PAGTOWEB

1. Com o perfil **Meio Desenvolvimento**, consulte uma competência com guia de teste em aberto. Se necessário, gere a guia pela janela da competência.
2. Na janela, clique em **Conciliar exemplo do PAGTOWEB** e confirme em **Conciliar pagamento de teste**. A aplicação lê a resposta fictícia e persiste a confirmação. A competência aparece como **Pago · teste** e mostra a data de arrecadação.
3. Recarregue o painel e consulte a mesma competência para conferir a persistência.

O exemplo local segue o envelope do PAGTOWEB, com a lista serializada no campo `dados`, o tipo DAS e a receita de INSS do MEI. O exemplo adapta o identificador fictício, o valor e a competência à guia selecionada. A data de arrecadação parte da véspera do vencimento e deve cair entre a emissão da versão selecionada e a consulta, no fuso de Brasília. Em uma guia atualizada depois do vencimento original, o exemplo usa o dia da emissão da nova versão. A conciliação exige uma única correspondência por documento, competência e valor dentro desse intervalo. DARF, divergências e resultados ambíguos ficam sem confirmação. [Exemplo oficial de retorno](https://apicenter.estaleiro.serpro.gov.br/documentacao/api-integra-contador/pt/solucoes/integra-pagamento/pagtoweb/exemplos/retorno_consulta_pagamento/)

A rota fica exclusivamente em desenvolvimento e exige acesso ativo à empresa da guia. A confirmação usa o histórico simulado, guarda a data de arrecadação separadamente da data da consulta e preserva a situação quando repetida. Aplica-se a migração `ConciliacaoPagtowebSimulada` pelo perfil de desenvolvimento. O [Trial remoto](das-serpro-trial.md) continua com sua consulta de demonstração separada.

## Dados e escopo

- A simulação funciona exclusivamente em `Development`. O histórico fica em `eventos_das_simulado`, por empresa e competência. Os registros fiscais e a fila oficial da operação usam outras tabelas.
- A primeira geração reproduz a versão original mesmo em um mês antigo, para permitir testar a atualização. Os valores de R$ 85,00 e R$ 101,25 são dados de teste. O vencimento simulado ajusta fins de semana. Produção usará as datas e os valores efetivamente retornados pelo PGMEI.
- As ações manuais simuladas respondem no momento da confirmação. O processamento oficial, a validação de procurações, os avisos e a linha digitável oficial fazem parte das etapas posteriores do [planejamento da T6](planejamento-das-t6.md).
- Repetir a geração ou a atualização para a mesma versão conserva a guia já emitida. Se outra solicitação modificar a competência em paralelo, atualize o painel antes de tentar novamente.

Use [das-simulado.http](das-simulado.http) para testar as rotas autenticadas.

## Verificação no Mac

Em 11/12/2026, o teste no Chrome em 390 × 844 gerou a guia de janeiro de 2026 por R$ 85,00, baixou o PDF da versão atualizada de R$ 101,25 e conferiu a versão anterior no histórico. A consulta retornou primeiro **Pagamento ainda não localizado**. Depois do registro no banco simulado e de uma nova consulta, janeiro apareceu como **Pago · teste**. A mesma situação permaneceu após recarregar e também apareceu no layout desktop.

No teste da rotina mensal, novembro de 2026 estava **Em preparação**. Depois de iniciar a API, a guia de R$ 85,00 apareceu como **A vencer**, com **Geração: Automática** e vencimento simulado em 21/12/2026. Um novo reinício, seguido de recarga do painel, manteve uma guia para a competência e o mesmo identificador.

No ensaio de virada, apenas o relógio do DAS em uma instância isolada foi fixado em 01/01/2027 às 00h10 de Brasília. O Chrome mostrou dezembro de 2026 como a competência mais recente, com guia automática de R$ 85,00 e vencimento simulado em 20/01/2027. Após reiniciar a instância, novembro e dezembro mantiveram os identificadores, e o MySQL descartável confirmou uma guia por competência.

No ensaio de fevereiro, a guia de dezembro foi reconstituída na nova cópia descartável com o identificador observado na virada anterior. Com o relógio do DAS em 01/02/2027 às 00h10 de Brasília, o Chrome mostrou a guia automática de janeiro por R$ 85,00, com vencimento simulado em 22/02/2027. Após repetir a rotina, novembro, dezembro e janeiro conservaram seus identificadores, com uma guia por competência confirmada no MySQL.

No teste da conciliação pelo Chrome, a guia de novembro de 2026 estava **A vencer**, por R$ 85,00. A ação **Conciliar exemplo do PAGTOWEB** confirmou a arrecadação de 11/12/2026 e mudou a situação para **Pago · teste**. Após recarregar, a mesma situação apareceu no destaque e no histórico. O banco descartável registrou uma guia e uma confirmação gerada pela API. O fluxo dispensou o registro manual de recebimento.

No teste de divergências pelo Chrome, uma cópia temporária da aplicação simulou um DARF para outubro de 2026 e um DAS de R$ 86,00 para a guia de R$ 85,00 de setembro. A T6 informou que o retorno era incompatível com a guia nos dois casos. Depois de recarregar, setembro e outubro continuaram **Vencido sem confirmação** e novembro permaneceu **Pago · teste**, com uma única confirmação de R$ 85,00 em 11/12/2026. O pagamento de novembro foi reproduzido pela própria T6 na nova instância descartável antes dos dois cenários de divergência.

No teste de repetição pelo Chrome, a confirmação de novembro de 2026 foi aberta em duas abas antes do primeiro envio. Depois de confirmar na primeira, o mesmo pedido foi enviado pela segunda. As duas respostas e a recarga da T6 mantiveram o identificador da guia, a situação **Pago · teste**, o valor de R$ 85,00 e a data de 11/12/2026. O MySQL descartável continha uma guia e uma única confirmação de pagamento para a competência.

No teste de uma guia paga, a janela de novembro de 2026 deixou de oferecer geração e atualização e manteve **Baixar guia de teste**. Os PDFs baixados no Chrome antes e depois da confirmação eram idênticos, com o mesmo identificador, vencimento em 21/12/2026 e valor de R$ 85,00. Pela API, a repetição da geração inicial devolveu a guia existente e a tentativa de atualização foi recusada com HTTP 409. O banco descartável manteve uma única guia e uma única confirmação.

No teste de atualização entre competências no Chrome, a guia vencida de outubro de 2026, de R$ 85,00, deu origem a uma nova versão de R$ 101,25. O vencimento original de 20/11/2026 e o histórico da primeira versão foram preservados. Após recarregar, novembro continuou **Pago · teste**, com o mesmo identificador da guia, valor de R$ 85,00, vencimento de 21/12/2026 e pagamento em 11/12/2026. O banco descartável confirmou duas versões para outubro e uma guia com uma confirmação para novembro.

No teste de conciliação da guia atualizada pelo Chrome, outubro de 2026 ficou **Pago · teste** na versão de R$ 101,25. A versão original de R$ 85,00 continuou disponível em **Guias anteriores**. Após recarregar, novembro permaneceu **Pago · teste** com a mesma guia, valor de R$ 85,00 e pagamento em 11/12/2026. O banco descartável confirmou uma baixa por competência e o vínculo da baixa de outubro com a versão atualizada. A simulação informou 19/11/2026 para o pagamento de outubro, um dia antes do vencimento original e antes da emissão da versão atualizada. Essa inconsistência fica restrita à data gerada pelo exemplo simulado.

Após a correção da data, um novo teste no Chrome confirmou o pagamento de outubro em 11/12/2026, no dia da emissão da versão de R$ 101,25. A guia original de R$ 85,00 permaneceu no histórico. Após a recarga, novembro continuou **Pago · teste**, com a mesma guia, valor de R$ 85,00 e pagamento em 11/12/2026. A correção se aplica a novas conciliações e preserva os pagamentos já gravados.

No teste de repetição da guia atualizada de outubro, a conciliação foi enviada em duas abas do Chrome. Outubro permaneceu **Pago · teste** por R$ 101,25, com data de 11/12/2026 e a guia original de R$ 85,00 no histórico. Após recarregar, novembro manteve a mesma guia e o pagamento de R$ 85,00 em 11/12/2026. O banco descartável registrou uma única confirmação para cada competência.

No teste dos downloads de outubro pago, a T6 ocultou **Gerar guia atualizada**. A tentativa de atualizar a guia pela API recebeu HTTP 409. O Chrome baixou a guia atual de R$ 101,25 e a original de R$ 85,00, disponível em **Guias anteriores**. Os PDFs exibiram a mesma competência e os respectivos identificadores e valores. O banco descartável manteve duas versões e uma confirmação de pagamento.
