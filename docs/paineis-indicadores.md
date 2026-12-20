# Indicadores dos painéis do titular e da operação

Documento de referência do plano aprovado em 12/12/2026 e da implementação correspondente. Registra as decisões, as
regras de cálculo, os pontos de código e as limitações conhecidas, para que qualquer ajuste futuro parta do que foi
decidido.

Plano original de discussão: Claude Doc "Indicadores dos painéis" (link no histórico do projeto). Este arquivo
prevalece sobre o plano quando houver diferença.

## 1. Escopo aprovado

Entrega inicial com os passos 1 a 5 do plano para o titular e com os contadores da operação que já tinham consulta no
backend. Indicadores comerciais (conversão, receita recorrente, inadimplência agregada) e filtros da carteira pela
faixa de 80% ficaram para uma etapa posterior.

| Painel | O que foi entregue |
| --- | --- |
| Titular (T1) | Quatro cartões de destaque (faturado no ano, projeção, folga até o limite, notas no mês), medidor do limite com marcas em 80%, 100% e 120%, gráfico de faturamento mensal com seleção de ano e tabela acessível, cartões de DAS do mês, declaração anual, notas e maiores tomadores, e faixa de situação da conta. |
| Operação (P1) | Nova área **Visão geral**, aberta por padrão, com seis contadores clicáveis: clientes na carteira, solicitações em análise, DAS em atraso, notas rejeitadas, chamados e encaminhamentos. Cada contador abre a fila correspondente. |

## 2. Decisões e fundamento

As decisões abaixo foram aprovadas pelo usuário. A coluna "Natureza" distingue o que é texto legal, orientação
administrativa e escolha de produto.

| # | Decisão | Natureza e fundamento |
| --- | --- | --- |
| 1 | ~~Competência do faturamento é o mês da data da prestação.~~ **Substituída em 20/12/2026** (documento "Meio - Ajustes no sistema antes dos testes", item 1.1): notas até 31/12/2026 seguem a prestação; a partir de 01/01/2027 (`RegrasDeNegocio:InicioRegraDataEmissao`) a receita conta na data de emissão quando emissão e prestação estão no mesmo mês; emissão em mês posterior mantém a prestação e marca o lançamento para revisão. Regra única em `RegrasFiscais.DefinirCompetenciaReceita`. Ver `docs/ajustes-antes-dos-testes.md`. | Decisão do negócio no documento de ajustes. |
| 2 | `LancamentoReceita` é o **razão único** de receitas. Notas autorizadas geram lançamento; receitas externas e faturamento anterior continuam como lançamentos próprios. | Escolha de arquitetura. Evita somar a mesma receita por duas fontes (nota e lançamento). |
| 3 | A cobertura do ano é exibida como selo **completo** ou **parcial**. | Escolha de produto. O Meio só conhece receitas a partir do início do acompanhamento; antes disso depende do faturamento anterior informado. |
| 4 | Exatamente **100% do limite** é faixa de **atenção** (laranja), não excesso. Excesso começa acima de 100%. | Lei: LC 123/2006, art. 18-A, §1º, fala em receita bruta "até" o limite. Orientação administrativa: Perguntão MEI (perguntas 6.4 e 6.8), que remete ao art. 18-A, §7º, e à Resolução CGSN 140/2018, art. 115. Excesso de até 20% produz efeitos a partir de 1º de janeiro do ano seguinte, com recolhimento do DAS sobre o excesso. Excesso acima de 20% retroage a 1º de janeiro do próprio ano. O texto do art. 18-A não foi conferido diretamente na página do Planalto (a página veio truncada na consulta); a conferência foi feita pelo Perguntão MEI. Revisar se a Receita Federal publicar nova versão. |

As faixas do medidor seguem `RegrasFiscais.ClassificarFaixa`:

| Percentual do limite | Faixa | Cor |
| --- | --- | --- |
| abaixo de 80% | `BelowWarning` | verde |
| de 80% a 100%, inclusive | `Warning` | laranja |
| acima de 100% até 120% | `AboveLimit` | vermelho |
| acima de 120% | `AboveExcessThreshold` | vermelho escuro |

Os textos das faixas acima do limite descrevem os efeitos do excesso de até 20% e acima de 20% e orientam o titular a
falar com a contabilidade. O Meio não decide o desenquadramento.

## 3. Regras de cálculo

### 3.1 Projeção anual

`RegrasFiscais.ProjetarFaturamento(ano, dataAbertura, dataAvaliacao, faturamentoRegistrado)`:

- Retorna nulo quando o ano não tem parâmetros em `RegrasDeNegocio:AnosFiscais`, quando a empresa abriu depois do ano
  ou quando a data de avaliação é anterior ao ano.
- Mês inicial: mês de abertura, se a empresa abriu no ano; caso contrário, janeiro.
- Meses de atividade = 13 − mês inicial. Meses decorridos contam o mês corrente.
- Projeção = registrado ÷ meses decorridos × meses de atividade. Em ano encerrado, a projeção é o próprio registrado.
- Folgas até 80%, 100% e 120% nunca são negativas.
- Folga mensal até o limite = folga até 100% ÷ meses restantes (incluindo o mês corrente).

Exemplo (teste automatizado): limite 2027 de R$ 110.000, R$ 40.000 registrados até abril. Projeção de R$ 120.000,
folga de R$ 70.000 e folga mensal de R$ 7.777,78 nos nove meses restantes.

Limite proporcional do ano de abertura: usa `AvaliarFaturamento` existente (limite mensal × meses de atividade).

### 3.2 Cobertura

`RegrasFiscais.AvaliarCobertura(ano, dataAbertura, inicioAcompanhamento, periodosInformados)`:

- Início de referência = maior entre 1º de janeiro do ano e a data de abertura.
- Completa quando o acompanhamento começou até o início de referência.
- Caso contrário, os lançamentos de `FaturamentoAnterior` precisam cobrir, sem lacunas, do início de referência até o
  dia anterior ao início do acompanhamento.
- O início do acompanhamento é a data de criação da empresa no Meio (`Empresa.CriadaEm`).

### 3.3 Gráfico mensal

- Lançamentos com início e fim no mesmo mês entram no mês, separados em **Notas** (origem `NotaFiscal`) e **Outras
  receitas** (demais origens).
- Lançamentos que abrangem mais de um mês (faturamento anterior informado por período) entram em **sem mês definido** e
  aparecem em nota abaixo do gráfico. Eles contam no total anual e na cobertura.
- A linha tracejada é a referência mensal: limite do ano ÷ meses de atividade. Anos sem parâmetros não exibem linha.

### 3.4 Demais cartões do titular

- **DAS do mês**: competência anterior ao mês corrente, pela consulta do `ServicoDasMei`; sem guia registrada, mostra o
  valor nominal de `AvaliarDas`.
- **Declaração anual**: DASN-SIMEI do ano anterior com prazo configurado (31/05). Fica nula quando a empresa abriu no
  ano corrente; a tela explica que não há declaração a entregar. Fica em destaque de janeiro a maio enquanto não
  transmitida. Quando transmitida, compara o faturamento declarado com o registrado.
- **Notas**: quantidade e valor no mês e no ano pela data da prestação, rejeitadas e pedidos aguardando o titular
  (aguardando autorização, revisar prestação ou resultado incerto). Próxima nota agendada por
  `AvaliarAgendamentoNota`.
- **Maiores tomadores**: três maiores por documento no ano, com participação percentual.
- **Conta**: convite ativo, cobrança de assinatura vencida mais antiga e situação de aviso ou suspensão por
  `AvaliarAssinatura`.

### 3.5 Operação

Contadores de `GET /api/operacao/mei/indicadores`: clientes na carteira, solicitações em análise e com ajuste pedido,
dias da solicitação mais antiga, clientes e guias com DAS vencido, clientes e notas rejeitadas, chamados aguardando a
equipe e aguardando o cliente, encaminhamentos autorizados.

## 4. Implementação

### 4.1 Backend

| Arquivo | Mudança |
| --- | --- |
| `Meio.Domain/Regras/RegrasFiscais.cs` | `ClassificarFaixa`, `ProjetarFaturamento`, `AvaliarCobertura`, records `ProjecaoFaturamento` e `PeriodoInformado`. |
| `Meio.Domain/Entidade/LancamentoReceita.cs` | Fábrica `DaNotaAutorizada(nota, pedido, registradoEm)`, com valor do pedido e início e fim na data da prestação. |
| `Meio.Api/Servicos/Fiscal/ServicoNfseSimulada.cs` | Ao autorizar, grava a nota e o lançamento na mesma transação. É o único ponto de autorização hoje. |
| `Meio.Api/Migracoes/MySql/20261212203215_LancarReceitaDasNotasAutorizadas.cs` | Carga retroativa idempotente (`NOT EXISTS`) de lançamentos para notas autorizadas já existentes. O `Down` remove apenas lançamentos de origem nota. Classificada como `comum` em `riscos-migracoes.json`. Sem mudança de modelo. |
| `Meio.Application/Dtos/Mei/ContratosPainelMei.cs` | Campos opcionais em `ResumoPainelDto` (percentual, faixa, cobertura, projeção) e DTOs `FaturamentoMensalDto`, `IndicadoresTitularDto`, `IndicadoresOperacaoDto` e auxiliares. |
| `Meio.Api/Servicos/Entrada/ConsultasIndicadoresPainelMei.cs` | Consultas dos indicadores. Registrado em `Program.cs`. |
| `Meio.Api/Rotas/Mei/RotasPainelMei.cs` | Resumo passa a usar as novas consultas. Novas rotas abaixo. |
| `Meio.Api/Ajuda/Manuais.json` | Manuais `ativo-indicadores` e `operacao-visao-geral`. |

Rotas novas:

| Rota | Perfil | Retorno |
| --- | --- | --- |
| `GET /api/mei/empresas/{empresaId}/painel/faturamento-mensal?ano=AAAA` | Titular | `FaturamentoMensalDto` (ano entre 2000 e 9998; padrão, ano corrente) |
| `GET /api/mei/empresas/{empresaId}/painel/indicadores` | Titular | `IndicadoresTitularDto` |
| `GET /api/operacao/mei/indicadores` | Operador | `IndicadoresOperacaoDto` |

O resumo existente (`GET /api/mei/empresas/{empresaId}/painel/resumo`) ganhou percentual, faixa, cobertura e projeção, sem remover campos.

### 4.2 Frontend

| Arquivo | Mudança |
| --- | --- |
| `Pages/Painel.cshtml` | Seção `#indicadores-titular` antes do resumo da empresa, com componentes do Gentelella (`.card`, `.row`, progresso). Cartão de DAS simulado renomeado para "Guias do DAS (teste)". |
| `wwwroot/js/indicadores-titular.js` | Preenche cartões, medidor, gráfico e tabela. Carrega o ECharts por importação dinâmica. |
| `wwwroot/js/titular.js` | Chama os indicadores após o resumo e os oculta quando a conta não está ativa. Removidas do resumo as linhas de receitas e limite, agora no medidor. |
| `Pages/Operacao.cshtml`, `Pages/Shared/_Painel.cshtml`, `wwwroot/js/operacao.js`, `wwwroot/js/indicadores-operacao.js` | Área **Visão geral** como entrada padrão da operação, contadores clicáveis e item próprio no menu. |
| `wwwroot/css/meio.css` | Bloco de estilos dos indicadores, cores das faixas e ajustes para telas até 768 px. |

### 4.3 Gráfico (ECharts)

- Versão 6.1.0, pacote parcial (barras, linha, grade, tooltip, legenda, markLine, aria, renderizador canvas), cerca de
  564 KB, servido de `wwwroot/lib/echarts/echarts-meio.min.js` com `LICENSE.txt` e `NOTICE.txt` (Apache-2.0).
- A política de segurança do painel (`script-src 'self'; style-src 'self'`) impede CDN e estilos inline. Por isso o
  pacote é local e o tooltip usa `renderMode: "richText"`, desenhado no canvas.
- Cores: Notas `#1b5bb5`, Outras receitas `#12a38c`, validadas para daltonismo e contraste.
- Para regenerar o pacote: `cd src/frontend/echarts-meio && npm install && npm run gerar`. O arquivo `entrada.js`
  define os componentes incluídos. `node_modules/` está no `.gitignore`.

## 5. Testes realizados

- Seis testes novos em `tests/Meio.Tests/TestesRegrasNegocio.cs`: projeção e folgas, ano de abertura, ano encerrado e
  casos nulos, folga nunca negativa, cenários de cobertura e lançamento pela data da prestação. 17 de 17 testes de regras
  passaram.
- Suíte completa em base limpa: 65 aprovados e 2 falhas que já existiam antes da mudança
  (`DasSimuladoPreservaGuiasEConfirmaSomenteDepoisDaConsulta` e
  `EmiteAvulsaEAgendadaSemDuplicarEExigeConfirmacaoParaNotaRetida`).
- `dotnet format whitespace Meio.slnx --verify-no-changes --no-restore` sem pendências. Build sem avisos.
- Ponta a ponta em base local de desenvolvimento (nunca a de produção): nota simulada gerou o lançamento; a carga
  retroativa rodou duas vezes e manteve 59 lançamentos para 59 notas.
- Navegador (Chrome com Playwright) em 1920, 1366, 820 e 390 px de largura, com titular de ano completo, titular aberto
  no ano com cobertura parcial e operadora: sem rolagem horizontal, troca de ano, tabela e tooltip funcionando, cada
  contador da operação abrindo sua fila e nenhuma violação de CSP. Os únicos erros de console são os 401 de `/acesso`
  antes do login, já existentes.

Massa fictícia usada: quatro empresas (ano completo com faixa de 85%, aberta em abril com cobertura parcial, nota
rejeitada e DAS vencido, e duas solicitações em análise), notas de 2025 e 2026, receita externa, faturamento anterior,
DASN transmitida com valor divergente, chamado e encaminhamento.

## 6. Limitações conhecidas

- Não há fluxo de cancelamento de nota. Quando existir, deve estornar ou remover o lançamento correspondente.
- Não há formulário para o titular informar o faturamento anterior ao Meio (T7). Sem ele, empresas que entram no meio
  do ano ficam com cobertura parcial.
- Lançamentos que atravessam dois anos são ignorados no gráfico e no total.
- Anos sem parâmetros em `AnosFiscais` (hoje só 2026 a 2028) não exibem limite, faixa nem projeção.
- Receita externa "pendente de confirmação" ainda não existe como conceito.
- Indicadores comerciais e filtros da carteira pela faixa de 80% ficaram para depois.
- As duas falhas de teste preexistentes continuam abertas.
