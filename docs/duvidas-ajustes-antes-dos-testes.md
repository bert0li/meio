# Dúvidas sobre os ajustes antes dos testes

Data: 20/12/2026. Referência: documento "Meio - Ajustes no sistema antes dos testes", de 19/12/2026.

Os ajustes já foram feitos no sistema. Os pontos abaixo ficaram em aberto porque o documento não respondeu a eles ou
deu margem a mais de uma leitura. Para cada um, o sistema já segue uma resposta provisória. Basta confirmar a resposta
ou indicar a correta.

Pontos que envolvem lei ou norma devem ser conferidos pelo contador.

## Faturamento e data da nota

**1. Qual data vale como "data de emissão" da nota?**
Hoje: a data em que a nota foi aprovada pela prefeitura ou pelo emissor nacional.
Pergunta: está certo, ou deve valer a data impressa na própria nota?

**2. Nota emitida no mês seguinte ao serviço: o que a equipe faz na revisão?**
Hoje: a nota conta no mês do serviço. A equipe só marca que conferiu.
Pergunta: a equipe pode mudar a nota para o mês da emissão, ou só confere?

**3. Serviço feito em dezembro de 2026 com nota emitida em janeiro de 2027.**
Hoje: segue a regra antiga e conta em dezembro, sem revisão.
Pergunta: está certo?

**4. Aviso para nota de serviço de mês anterior.**
Hoje: o cliente confirma a frase "Esta nota é de um serviço de mês anterior e conta no faturamento daquele mês".
Pergunta: a frase fica assim?

## Receitas informadas pelo cliente

**5. Mês sem faturamento no cadastro.**
Hoje: o cliente informa o valor de cada mês do ano. O mês com zero também fica registrado, para o sistema saber que o
ano está completo.
Pergunta: está certo?

**6. Até quando o cliente pode informar faturamento anterior?**
Hoje: até a data em que o cadastro dele foi aprovado no Meio.
Pergunta: está certo?

**7. Lançamentos antigos que pegam dois anos.**
Hoje: o sistema não corrige sozinho. A equipe vê esses lançamentos numa lista e acerta com o cliente.
Pergunta: está certo?

## Limite e passagem de 2026 para 2027

**8. Empresa aberta no meio de 2026.**
Hoje: a tabela de transição (R$ 81 mil, R$ 97,2 mil e R$ 110 mil) é aplicada com os valores cheios.
Pergunta: para empresa aberta durante 2026, esses valores devem ser proporcionais aos meses de atividade?

**9. Excesso acima de 20% no ano de abertura.**
Hoje: quando a empresa foi aberta no próprio ano, aparece o texto específico do ano de abertura.
Pergunta: está certo?

**10. Valores de 2029.**
Hoje: repetem os de 2028 (limite de R$ 140 mil e até 2 empregados).
Pergunta: avisar quando houver valor oficial.

## Vencimento do DAS

**11. Quais dias não têm expediente bancário?**
Hoje: o sistema usa os feriados nacionais (1º/1, 21/4, 1º/5, 7/9, 12/10, 2/11, 15/11, 20/11 e 25/12), além de Carnaval,
Sexta-feira Santa e Corpus Christi de 2026 a 2029.
Pergunta: qual lista oficial devemos usar? O dia 31/12 entra?

**12. Feriados estaduais e municipais.**
Hoje: não são considerados.
Pergunta: está certo?

**13. Avisos de DAS no ambiente de testes.**
Hoje: os avisos de "DAS disponível", "perto do vencimento" e "vencido" só aparecem com guia real. Na simulação, não
aparecem.
Pergunta: isso atende aos testes?

## Cadastro da empresa

**14. Pergunta "a empresa é de empresário individual?".**
Hoje: continua no cadastro. Se a resposta for não, a equipe analisa.
Pergunta: a pergunta continua?

**15. Lista de ocupações permitidas ao MEI.**
Hoje: o cliente só responde se a ocupação dele está na lista.
Pergunta: enviar a lista oficial de ocupações, com o código de atividade e a indicação das ocupações que pagam
contribuição patronal.

**16. Aviso de contribuição patronal.**
Hoje: o texto do aviso está pronto, mas ainda não aparece, porque depende da lista do item 15.
Pergunta: nenhuma, além de enviar a lista do item 15.

**17. Número máximo de empregados.**
Hoje: 1 empregado em 2026 e 2 a partir de 2027.
Pergunta: está certo?

**18. Receita do ano anterior.**
Hoje: é obrigatória para empresa aberta antes do ano atual. Se passar do limite do ano anterior, a equipe analisa.
Pergunta: está certo?

**19. Faturamento previsto no cadastro.**
Hoje: o cliente não digita mais um valor previsto. O sistema soma os meses informados.
Pergunta: está certo?

## Códigos de serviço e municípios

**20. Tabelas oficiais.**
Hoje: as tabelas de códigos de serviço e de municípios ainda não foram carregadas.
Pergunta: de qual fonte oficial e de qual versão devemos carregar?

**21. Códigos dos exemplos.**
Hoje: os códigos de exemplo (site e design gráfico) só serão corrigidos quando as tabelas oficiais forem carregadas.
Pergunta: está certo?

## Procurações

**22. Cliente sem procuração válida.**
Hoje: a nota fica parada e o cliente recebe um aviso. As notas programadas continuam programadas, mas cada uma fica
parada até haver procuração válida.
Pergunta: as notas programadas devem ser pausadas?

**23. Procuração sem data de validade.**
Hoje: vale até ser revogada.
Pergunta: está certo?

## Declaração anual

**24. Prazo da declaração para quem saiu do MEI sem fechar a empresa.**
Hoje: o sistema usa o prazo normal, 31 de maio do ano seguinte.
Pergunta: qual é o prazo nesse caso?

**25. Multa por atraso.**
Hoje: o sistema explica a regra (2% ao mês, máximo de 20%, mínimo de R$ 50), mas não calcula o valor.
Pergunta: só a explicação basta?

**26. Avisos de declaração.**
Hoje: o aviso diário trata só do ano anterior. Anos mais antigos aparecem na tela, sem aviso.
Pergunta: está certo?

**27. Link para entregar a declaração.**
Hoje: o sistema usa o link do gov.br que já existia.
Pergunta: o endereço está certo?

## Telas

**28. Itens de teste na área do cliente.**
Hoje: ficam escondidos e só aparecem quando a equipe liga o modo de teste.
Pergunta: está certo?

**29. Textos da página inicial.**
Hoje: não mudaram, porque o documento pede para mudar só quando a nota e o DAS oficiais estiverem ligados.
Pergunta: está certo?

**30. Formato da data no celular.**
Hoje: o formato da data segue o idioma do aparelho. Não foi possível conferir em celular de verdade.
Pergunta: verificar nos testes em celular.
