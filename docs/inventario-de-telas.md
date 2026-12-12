# Meio — inventário das telas

Revisão de 11/12/2026 com base nas 31 telas do mapa da especificação (páginas 2 e 3) e nas descrições das páginas 3 a 27. O estado reflete as telas e rotas do repositório. Os testes no Chrome em modo celular confirmaram a solicitação da empresa, a aprovação e ativação por convite, os cadastros de tomador e serviço e a autorização da NFS-e avulsa no simulador.

| Frente | Implementada no fluxo atual | Parcial em relação ao PDF | Sem tela | Fora do escopo atual |
| --- | ---: | ---: | ---: | ---: |
| Acesso | 5 | 0 | 0 | 0 |
| Cadastro e ativação | 0 | 6 | 0 | 1 |
| Área do titular | 0 | 11 | 0 | 0 |
| Painel interno | 0 | 8 | 0 | 0 |
| **Total** | **5** | **25** | **0** | **1** |

A classificação **Parcial** compara cada área com tudo que o PDF prevê. Uma área parcial pode ter seu fluxo principal funcionando, como Chamados e Tomadores com CNPJ. A busca de telas no cabeçalho usa o menu da sessão. Ela foi implementada além das 31 telas enumeradas no anexo.

## Acesso

| Código | Tela | Situação | O que existe |
| --- | --- | --- | --- |
| A1 | Boas-vindas | Implementada | Página pública com apresentação, plano mensal ilustrativo e entrada para login e cadastro. |
| A2 | Criar conta | Implementada com adaptação | Nome, e-mail e senha. O aceite dos termos é feito após o login. Celular fica de fora do fluxo atual. |
| A3 | Confirmar código | Implementada com adaptação | Confirmação e reenvio por link de e-mail. O SMS previsto no PDF foi substituído no fluxo atual. |
| A4 | Entrar | Implementada com adaptação | Login por e-mail e senha para titular e operador. O segundo fator foi adiado. |
| A5 | Recuperar senha | Implementada | Solicitação por e-mail, link e redefinição. O prazo atual do link é de uma hora. |

## Cadastro e ativação

| Código | Tela | Situação | O que existe e o que falta |
| --- | --- | --- | --- |
| C1 | Triagem | Parcial | Declarações de elegibilidade na solicitação, análise do operador, orientação para abrir CNPJ e pedido de contato contábil com consentimento. Faltam busca oficial de ocupação, CPF e a triagem como etapa independente. |
| C2 | Dados da empresa | Parcial | Dados básicos preenchidos pelo titular e acompanhados no painel. Faltam consulta automática ao CNPJ e campos como CNAEs, endereço, contatos da empresa e faturamento anterior. |
| C3 | Serviços prestados | Parcial | Cadastro, consulta, edição, descrição para nota, código de tributação, município e valor. Faltam sugestões de códigos, listas pesquisáveis e o uso do cadastro como etapa obrigatória. |
| C4 | Procuração | Parcial | Orientação e consulta das autorizações fiscais já registradas. Faltam a conferência oficial e sua atualização automática. |
| C5 | Certificado digital | Fora do escopo | O fluxo vigente usa procuração e certificado do próprio Meio. O envio de A1 pelo cliente fica fora do desenho atual. |
| C6 | Plano e pagamento | Parcial | Convite gratuito testado. Checkout recorrente do Asaas por cartão e consulta de cobranças já existem no código. Falta homologar o Sandbox de ponta a ponta. Pix e boleto estão fora do checkout atual. |
| C7 | Conclusão do cadastro | Parcial | Situação da empresa e da ativação, resumo de serviços e procurações registradas. Falta a lista de conclusão com todas as etapas e links para resolver pendências. |

## Área do titular

| Código | Tela | Situação | O que existe e o que falta |
| --- | --- | --- | --- |
| T1 | Início | Parcial | Resumo, medidor do limite com projeção e cobertura, gráfico de faturamento mensal, cartões de DAS do mês, declaração anual, notas e maiores tomadores e situação da conta. Faltam os atalhos fiscais previstos. [Indicadores dos painéis](paineis-indicadores.md) |
| T2 | Emitir nota | Parcial | Formulário com seleção de tomador e serviço, revisão, rascunho e emissão avulsa e mensal simuladas. A nota avulsa chegou a **Autorizada · teste** no Chrome em modo celular. A Produção Restrita tem um comando de homologação separado. Faltam a prova autenticada, a integração da API web com o emissor oficial e os retornos fiscais na tela. A especificação também prevê modelos reutilizáveis e avisos de limite na revisão. [Simulação](emissao-nfse-simulada.md) · [Homologação](homologacao-nfse.md) |
| T3 | Notas | Parcial | Lista com paginação, filtro por situação e abertura do detalhe. Exibe notas simuladas autorizadas. Faltam busca por número ou cliente, filtros adicionais e agrupamento por mês. |
| T4 | Detalhe da nota | Parcial | Detalhe, histórico e download de PDF/XML quando os arquivos estão disponíveis. A simulação exibe número e identificador de teste. Faltam os documentos oficiais, ações no emissor como cancelar, corrigir e reenviar, além de compartilhar ou enviar por e-mail. |
| T5 | Clientes | Parcial | Cadastro, consulta e edição de tomadores CNPJ, com contato, endereço e observação. A busca de tomador já funciona na emissão. Faltam busca na lista de Tomadores, consulta externa de CNPJ e CEP, arquivamento, atalho para emitir com o tomador preenchido e consulta às suas notas. CPF está fora do recorte inicial. |
| T6 | DAS | Parcial | Tela do titular com histórico anual, geração automática da competência anterior, atualização, PDF e consulta de pagamento simulados em desenvolvimento. A API oficial ainda lê dados persistidos e a operação tem a fila de atrasos (P3). A integração com o Serpro e as rotinas de produção permanecem pendentes. [DAS simulado](das-simulado.md) |
| T7 | Receitas sem nota | Parcial | Consulta dos lançamentos. Faltam inclusão, edição, exclusão e resumos da área. O fluxo de pessoa física permanece fora do recorte inicial. |
| T8 | Documentos | Parcial | Lista, detalhe e download dos arquivos já disponibilizados. Faltam pastas, anexos, compartilhamento e exportação anual. |
| T9 | Avisos | Parcial | Consulta de avisos pendentes e resolvidos e contador no resumo da empresa. Faltam as rotinas completas de geração e envio, a gravidade e os atalhos para resolução. |
| T10 | Declaração anual | Parcial | Consulta dos registros e link para o serviço oficial. Faltam preparação, revisão, entrega assistida ou integrada e guarda do recibo pelo fluxo web. |
| T11 | Conta | Parcial | Perfil consultável, troca de senha, saída, pausa e retomada de agendamentos, edição no modo simulado e consulta de assinatura e cobranças. Chamados já têm área própria. Faltam edição completa do perfil e da empresa, exclusão de agendamentos, gestão da assinatura, preferências de avisos e ações de privacidade. |

## Painel interno

| Código | Tela | Situação | O que existe e o que falta |
| --- | --- | --- | --- |
| P1 | Clientes | Parcial | Visão geral com contadores clicáveis, fila de solicitações e carteira com busca. Faltam filtros avançados, como a faixa de 80% do limite, e exportação. [Indicadores dos painéis](paineis-indicadores.md) |
| P2 | Ficha do cliente | Parcial | Ficha resumida da carteira e detalhe cadastral com decisão e emissão de convite. Faltam abas fiscais, histórico completo e intervenções de suporte. |
| P3 | DAS em atraso | Parcial | Fila consultável das guias registradas com vencimento passado e sem pagamento identificado. Faltam registro de contato, nova consulta oficial e envio de guia atualizada. |
| P4 | Notas rejeitadas | Parcial | Fila consultável dos pedidos rejeitados. Faltam diagnóstico detalhado, tradução de motivos, reenvio e operações de tratamento da rejeição. |
| P5 | Chamados | Parcial, fluxo principal funcional | Abertura pelo titular, conversa, responsável na primeira atualização, mudanças manuais e automáticas de situação, resolução e reabertura. O fluxo entre as duas contas e a preservação do histórico foram testados no Chrome. Faltam recursos do PDF como fila por prioridade, anexos, respostas prontas, avisos por e-mail e encaminhamento direto do chamado à AGB. |
| P6 | Regras | Parcial | Consulta administrativa dos parâmetros configurados. Faltam edição com vigências, gestão de catálogos e histórico das alterações. |
| P7 | Encaminhamentos à AGB | Parcial | Registro com consentimento e fila interna. Faltam sessão própria do parceiro, acesso restrito à sua carteira e mudança da situação do encaminhamento. |
| P8 | Usuários internos | Parcial | A tela Usuários operadores lista, cadastra com ativação por e-mail, edita, inativa e permite conceder administração. A operação comum e a administração usam a permissão `EhAdm`. A redefinição de acesso iniciada por um administrador e o perfil restrito de parceiro ainda estão pendentes em relação ao PDF. |

A homologação do Asaas está concentrada na C6. O fluxo por convite já exercitou a liberação do painel, e o percurso com empresa aprovada, pagamento no Sandbox e confirmação via webhook segue pendente. [Guia de homologação](frontend-primeira-entrega-operacao.md#homologação-do-asaas)

Referências no repositório. [Páginas web](../src/frontend/Meio.Web/Pages) · [Rotas MEI](../src/backend/Meio.Api/Rotas/Mei) · [Painéis e busca](paineis-e-busca-de-telas.md) · [Regras de negócio](regras-de-negocio.md)
