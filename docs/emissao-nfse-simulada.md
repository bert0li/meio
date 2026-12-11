# Emissão simulada de NFS-e

Com o perfil **Meio Desenvolvimento**, o Meio pode testar a emissão avulsa e mensal com uma SEFIN simulada. Os fluxos usam os cadastros e a ativação da empresa. O simulador funciona sem e-CNPJ e sem procuração real. Ele grava uma nota de teste com identificador `SIMULADA-…`, sem tráfego para a SEFIN e sem XML fiscal ou DANFSe oficial.

O perfil aplica a migração `EmissaoNfseSimulada` ao MySQL local. A simulação depende de `Nfse:Simulacao:Habilitada` e do ambiente `Development`. Em outros ambientes, as rotas e o processador da simulação ficam indisponíveis. Separe o banco de testes de qualquer base usada para emissão fiscal real.

## Emissão avulsa

1. Entre com um titular de empresa ativa e abra **Preparar nota**.
2. Escolha **Emitir nota simulada**, selecione o tomador e o serviço e preencha o valor, a descrição e a data da prestação.
3. Revise e selecione **Confirmar emissão simulada**. O pedido vai para a fila.
4. Abra **Notas** e atualize a consulta após alguns segundos. O pedido deve aparecer como **Autorizada · teste**. A mesma nota pode ser consultada após recarregar o painel. Um rascunho já salvo também pode ser confirmado em **Notas**.

## Emissão agendada

1. Em **Preparar nota**, escolha **Agendamento mensal**. Defina quando enviar e a regra da data da prestação. Para o teste, use o dia de envio, um dia fixo de 1 a 28 ou o último dia do mês.
2. Revise e selecione **Autorizar agendamento simulado**.
3. Em **Conta**, consulte o agendamento e selecione **Simular ocorrência** para testar sem esperar o dia programado. O teste grava dados fictícios para o mês do envio programado. Repita o botão e confira em **Notas** que a mesma ocorrência continua com um único pedido. A simulação consome a ocorrência daquele mês na base de desenvolvimento.
4. Para testar o processamento pelo calendário, crie um agendamento com envio marcado para o dia atual em Brasília, quando ele couber nas opções disponíveis. Aguarde alguns segundos e consulte **Notas**. Um agendamento pausado fica indisponível para simulação e para execução automática.
5. Para testar a retenção, edite o valor do agendamento antes de simular sua ocorrência. O Meio registra a nota como **Aguardando autorização** e cria um aviso. **Autorizar próximos envios** libera os próximos meses. A nota já retida exige uma confirmação separada em **Notas**.
6. Para criar uma exceção de data, use envio no dia 1 e prestação no último dia do mês. Em **Notas**, corrija a data quando a ocorrência aparecer como **Revisar prestação**, salve e confirme o envio com a ação separada. O salvamento da data, por si só, mantém a ocorrência em revisão.

Agendamentos salvos antes da simulação continuam no painel. Use **Configurar simulação** e confirme a nova autorização para habilitar o processamento desses registros. O processador consulta o mês corrente. Ocorrências encontradas após o dia programado nesse mês ficam para revisão. Os testes com data antecipada usam o dia programado como referência apenas na ação **Simular ocorrência**.

## Persistência e integração oficial

O pedido avulso usa a mesma chave do rascunho para recuperar a tentativa original. O agendamento tem uma ocorrência por mês e uma nota por pedido. O processo simulado persiste a nota e muda o estado do pedido na mesma operação de banco. Perder uma resposta de interface ou repetir uma ação não gera outra nota para o mesmo pedido. A simulação serve para testar o fluxo do Meio. A validação de procuração e do contrato fiscal continua no [guia de homologação da NFS-e](homologacao-nfse.md).

## Verificação

Os cenários foram exercitados com MySQL 8.4 descartável. No Chrome, a T2 gerou uma nota avulsa, o teste de antecipação gerou a ocorrência do último dia do mês e um agendamento no dia corrente foi processado automaticamente. A suíte de integração testou também a retenção por nova autorização pendente e a confirmação separada dessa nota.

O Chrome também confirmou o fluxo de reautorização. Após alterar o valor e simular a ocorrência, a nota ficou **Aguardando autorização**. Reautorizar o agendamento voltou a deixá-lo **Programado**. A nota do mês continuou retida após recarregar o painel e só passou a **Autorizada · teste** depois de **Confirmar envio simulado** no detalhe da nota.

No Chrome, o envio no dia 15 com prestação prevista para o último dia do mês colocou a nota em **Revisar prestação**. Corrigir e salvar a data manteve a situação mesmo após recarregar o painel e aguardar um ciclo do processador. A nota só ficou **Autorizada · teste** após a confirmação separada, com uma única emissão para a ocorrência.

Em novo teste isolado no Chrome, após corrigir e autorizar a nota, recarregar o painel e selecionar novamente **Simular ocorrência** para o mesmo agendamento devolveu a nota já autorizada, com a data corrigida e o mesmo número. O MySQL descartável confirmou um único pedido e uma única nota para a competência.

Com o relógio fiscal avançado para janeiro de 2027 em uma instância isolada, o mesmo agendamento criou no Chrome uma nova ocorrência **Revisar prestação**, com a data calculada de 31/01/2027 e sem número de nota. A ocorrência de dezembro continuou **Autorizada · teste**, com a data corrigida de 10/12/2026 e o mesmo número. O MySQL confirmou uma ocorrência por competência e uma única nota autorizada no total.

Em outra prova isolada, a data da ocorrência de janeiro foi corrigida para 10/01/2027. Salvar manteve **Revisar prestação**. A confirmação separada autorizou janeiro com um número próprio. Após recarregar o painel, dezembro manteve o número original e a data de 10/12/2026. O MySQL confirmou uma nota autorizada por competência.

Depois de autorizar dezembro e janeiro em uma nova base de teste, recarregar o Chrome e simular janeiro novamente devolveu a ocorrência já autorizada. As duas notas mantiveram os números e as datas corrigidas de 10/12/2026 e 10/01/2027. O MySQL confirmou um pedido e uma nota em cada competência do mesmo agendamento.

Em uma prova no Chrome, alterar apenas o dia de envio de 15 para 16 manteve o agendamento **Programado** após recarregar, sem pedir nova autorização. As notas de dezembro e janeiro conservaram seus números e as datas corrigidas de 10/12/2026 e 10/01/2027. O MySQL confirmou o novo dia, a autorização vigente e uma nota por competência.

Com o envio alterado para o dia 16, o teste no Chrome avançou o relógio fiscal primeiro para 15/02/2027 e depois para 16/02/2027. Fevereiro apareceu apenas no dia 16, por execução automática, em **Revisar prestação**, com a data calculada de 28/02/2027 e sem número de nota. Dezembro e janeiro conservaram suas datas corrigidas e números. O MySQL confirmou um pedido para fevereiro e nenhuma nota autorizada para essa competência.

No Chrome, corrigir a prestação de fevereiro de 28/02/2027 para 16/02/2027 manteve a ocorrência em **Revisar prestação**. Depois de **Confirmar envio simulado**, fevereiro ficou **Autorizada · teste** com número próprio. Dezembro e janeiro mantiveram seus números e as datas de 10/12/2026 e 10/01/2027. O MySQL confirmou uma nota autorizada por competência para o mesmo agendamento.

Após recarregar o painel e simular fevereiro novamente no Chrome, o Meio devolveu a ocorrência já autorizada. Dezembro, janeiro e fevereiro mantiveram os números e as datas de 10/12/2026, 10/01/2027 e 16/02/2027. O MySQL confirmou três pedidos e três notas, exatamente um pedido e uma nota por competência do mesmo agendamento.

A prova de março no Chrome confirmou que a ocorrência ainda não existia em 15/03/2027. Em 16/03/2027, ela apareceu automaticamente em **Revisar prestação**, com 31/03/2027 como data calculada e sem número de nota. Dezembro, janeiro e fevereiro preservaram os números e as datas corrigidas. O MySQL registrou um pedido para março e uma nota autorizada em cada competência anterior.

No Chrome, a correção da prestação de março de 31/03/2027 para 16/03/2027 manteve o pedido em **Revisar prestação** até a ação **Confirmar envio simulado**. Após a confirmação, março ficou **Autorizada · teste**. As três notas anteriores preservaram seus números e as datas de 10/12/2026, 10/01/2027 e 16/02/2027. O MySQL confirmou uma nota autorizada por competência.

Após recarregar o painel e simular março novamente no Chrome, o Meio devolveu a ocorrência já autorizada. As quatro notas preservaram os números e as datas de prestação de 10/12/2026, 10/01/2027, 16/02/2027 e 16/03/2027. O MySQL confirmou um pedido e uma nota por competência para o mesmo agendamento.

No Chrome, a ocorrência de abril estava ausente em 15/04/2027 e apareceu automaticamente em 16/04/2027 em **Revisar prestação**, com data calculada de 30/04/2027 e sem número. Dezembro, janeiro, fevereiro e março conservaram as datas e os números. O MySQL confirmou um pedido para abril e uma nota autorizada para cada uma das quatro competências anteriores.
