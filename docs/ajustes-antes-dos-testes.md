# Ajustes antes dos testes (20/12/2026)

Implementação do documento "Meio - Ajustes no sistema antes dos testes" (19/12/2026, base aff0db0). Dúvidas abertas
para o negócio: `docs/duvidas-ajustes-antes-dos-testes.md`.

## Parâmetros novos (`appsettings.json`, seção `RegrasDeNegocio`)

| Parâmetro | Valor | Uso |
|---|---|---|
| `Revisao` | `contabil-ajustes-2026-12-19` | Identifica a revisão das regras nas triagens e avaliações. |
| `AnosFiscais:2025` | 81.000 / 6.750 / 1 | Necessário para conferir a receita do ano anterior na triagem feita em 2026. |
| `AnosFiscais:2029` | 140.000 / 11.666,67 / 2 | Igual a 2028, até haver valor oficial. |
| `InicioRegraDataEmissao` | 2027-01-01 | Início da contagem pela data de emissão. |
| `DiasSemExpedienteBancario` | `DatasFixas` (MM-dd) e `DatasMoveis` por ano | Vencimento do DAS no próximo dia útil bancário. Lista a validar. |
| `DiasAvisoVencimentoDas` | 5 | Aviso "DAS perto do vencimento". |
| `DiasAvisoVencimentoProcuracao` | 30 | Aviso "procuração perto do vencimento". |

Outros: `Avisos:RotinaDiaria` (padrão ligado; os testes desligam), `Documentos:DiretorioPrivado` (caminho absoluto onde
ficam recibos e anexos da aprovação; sem ele a aprovação devolve 503; em desenvolvimento, se vazio, usa
`src/backend/Meio.Api/.documentos-dev`, ignorada pelo Git), `Painel:FerramentasDeTeste` (padrão desligado).

## Regras (pontos únicos no código)

- Competência da receita: `RegrasFiscais.DefinirCompetenciaReceita` (item 1.1).
- Vencimento do DAS: `RegrasFiscais.ObterVencimentoDas` (dia 20 ou próximo dia com expediente bancário, item 2.1).
- Limite do ano de abertura limitado ao anual: `RegrasAnoFiscal.ObterLimiteFaturamento` (110.000,04 vira 110.000).
- Excesso: `RegrasFiscais.AvaliarExcesso`; textos exatos em `TextosAvisoMei` (`ServicoAvisosMei.cs`).
- Transição 2026 → 2027: `RegrasFiscais.AvaliarTransicao2027`.
- Prazo da declaração anual com baixa: `RegrasFiscais.ObterPrazoDeclaracao`.

## O que mudou por item

- **1.1** Lançamento da nota guarda a data de emissão e a marca de revisão; nota emitida em mês posterior gera aviso
  e entra na fila "Receitas em revisão". Agendamento retido de mês anterior passa a "Revisar prestação". Prestação em
  mês anterior exige `confirmaMesAnterior`. Ano com declaração entregue bloqueia emissão.
- **1.2 / 1.4** Rotas `GET/POST /receitas`, `PUT/DELETE /receitas/{id}`, `GET /receitas/total`, com auditoria e as
  validações do documento. Tela Receitas com total do ano no topo e formulários de receita sem nota e de faturamento
  anterior (mês a mês ou valor único do período).
- **1.3** `POST nfse-simulada/pedidos/{id}/cancelamento` (só na simulação): situação Cancelado, evento, estorno do
  lançamento e aviso de retificação se a declaração já foi entregue.
- **1.5** Mensagens de excesso no resumo e botão de encaminhamento; aviso da transição em 2027.
- **2.1 / 2.2** Vencimento ajustado; DAS em atraso com competência por extenso e dias de atraso.
- **3.1** Triagem com perguntas sim/não obrigatórias, faturamento mês a mês, receita do ano anterior, piso dos
  empregados. A aprovação exige comprovante de inscrição do CNPJ e consulta de optante (guardados como documentos) e
  lança o faturamento informado (mês a mês no ano atual e valor único da receita do ano anterior, que alimenta a
  linha daquele ano na declaração anual). O detalhe da solicitação mostra respostas e limites.
- **3.3** Operação registra e revoga procurações na ficha; emissão sem procuração de NFS-e válida fica retida.
- **4.1** `RotinaAvisosMei` (diária, horário de Brasília) e `POST /api/operacao/mei/avisos/rotina` para rodar na hora.
- **4.2** `GET /declaracoes-anuais/situacao` e `POST /declaracoes-anuais/entrega` (com recibo). Operação registra
  baixa e saída do MEI.
- **5** Novos indicadores e filas (`/carteira-alertas?tipo=limite-80|acima-limite|procuracoes|declaracao`,
  `/receitas-revisao`, `/receitas-entre-anos`), ficha completa e encerramento de avisos que dependem da operação.
- **6** Tabelas viram cartões em telas estreitas; número da nota abreviado na lista; efeito da nota no limite na
  revisão; itens de teste escondidos; textos corrigidos.

## Migração

`20261220110956_AjustesAntesDosTestes`: colunas novas em lançamentos, notas, pedidos, avisos, empresas e declarações,
e preenchimento da data de emissão dos lançamentos já existentes a partir de `notas_fiscais.AutorizadaEm`.

## Fora deste ajuste

Catálogos (Anexo XI, códigos de tributação nacional, municípios IBGE), correção dos códigos de exemplo e aviso de
contribuição patronal dependem de dados oficiais. Ver o arquivo de dúvidas.
