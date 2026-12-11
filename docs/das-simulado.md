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
