# Meio — regras de negócio para revisão contábil

O Meio ajuda o MEI prestador de serviços a emitir notas, acompanhar o DAS e organizar seu faturamento. Este documento registra as decisões do primeiro lançamento, as regras previstas para os fluxos e os pontos que precisam de validação antes de operar com clientes reais.

## 1. O que já foi decidido

| Tema | Decisão |
| --- | --- |
| Público inicial | MEIs prestadores de serviços que atendem exclusivamente tomadores com CNPJ. |
| Acesso ao Meio | Acesso gratuito por convite e assinatura paga serão liberados juntos. |
| Mensalidade | A assinatura paga será cobrada pelo Asaas. Cartão de crédito recorrente é o meio inicial proposto. Pix Automático depende da habilitação da conta do Meio. |
| Emissão de NFS-e | O MEI pode pedir uma nota na hora ou autorizar uma emissão mensal. O Meio usa seu próprio certificado digital com procuração válida para representar o cliente. |
| Dia do envio mensal | O MEI escolhe um dia de 1 a 28 ou a opção **Último dia do mês**. |
| DAS | O Meio gera a guia mensal automaticamente. O valor vem do sistema oficial e o MEI paga a guia pelo banco dele. |

**Jornada do cliente:** criação da conta → solicitação da empresa pelo Meio → aprovação cadastral → ativação por convite ou assinatura → cadastros básicos → autorização fiscal e rotinas de NFS-e e DAS.

## 2. Cadastro, acesso e autorizações

- **Triagem.** Verifica se o cliente está no público atendido, com CNPJ ativo, enquadramento no MEI e ocupação autorizada. Considera também faturamento, participação em outras empresas, quantidade de estabelecimentos e empregados. As regras aplicáveis dependem do ano e da situação do cliente. Casos fora do recorte inicial seguem para orientação ou encaminhamento contábil.
- **Cadastro.** A proposta inicial é uma empresa por conta de cliente. O cadastro pode ser interrompido e retomado. O aceite dos termos fica registrado com data e versão. Depois da aprovação da empresa e da ativação do acesso, o cliente cadastra, consulta e edita seus serviços e tomadores com CNPJ.
- **Acesso.** O convite dá acesso gratuito sem gerar mensalidade. Na modalidade paga, o acesso é ativado após a confirmação do pagamento pelo Asaas. O convidado que contratar o plano pode manter a mesma conta e o histórico da empresa. A equipe terá acesso conforme sua função.
- **Autorizações distintas.** A procuração para NFS-e permite que o Meio emita pela empresa. As permissões de consulta do DAS e de pagamentos são verificadas de acordo com o serviço oficial utilizado. O cliente não entrega seu certificado digital ou sua senha gov.br ao Meio.

## 3. Nota fiscal de serviço

| Situação | Regra prevista |
| --- | --- |
| Nota solicitada na hora | O MEI escolhe o tomador, revisa o serviço, o valor, o município e a data da prestação e confirma o pedido. O Meio envia ao emissor nacional e mostra o resultado. |
| Nota mensal | O MEI autoriza o agendamento com tomador, serviço e valor. Pode editar ou pausar os próximos envios. A especificação prevê aviso na véspera. Na opção **Último dia do mês**, a data segue o calendário, inclusive em fevereiro. |
| Data da prestação na nota mensal | O MEI define a regra ao configurar o agendamento. O Meio segue com a emissão automática quando a regra se aplica. Se houver uma exceção, o titular corrige a data e confirma o envio daquela nota em uma ação separada. |
| Alteração do agendamento | Mudar o tomador, o serviço, o valor ou a regra da data da prestação exige nova autorização do titular para os próximos envios com esses dados. Mudar apenas o dia de envio mantém a autorização vigente. |
| Autorização pendente no dia do envio | O Meio segura a nota daquele mês e avisa o titular. A nota fica visível como pendente de autorização, sem transmissão ao emissor. |
| Envio de nota retida | Reautorizar o agendamento libera os próximos envios programados. A nota retida exige revisão e confirmação próprias do titular, após as validações fiscais para emissão depois da data programada. |
| Procuração vencida ou revogada | A emissão pelo Meio fica suspensa até a regularização da autorização. |
| Pedido repetido ou emissor indisponível | Repetir o mesmo pedido não deve gerar outra nota. Se houver dúvida sobre o resultado, o Meio consulta o emissor antes de tentar novamente. A especificação prevê novas tentativas por até 24 horas em caso de indisponibilidade. |
| Nota autorizada ou rejeitada | A nota autorizada fica no histórico com PDF e XML. Se houver rejeição, o cliente recebe o motivo em linguagem clara e pode corrigir o pedido ou buscar suporte. |
| Cancelamento | Depende das regras e do prazo do emissor nacional e requer o motivo. Quando confirmado, o cancelamento é registrado no histórico e deixa de compor o faturamento. A substituição está proposta para etapa posterior. |

**Para validar:** o dia programado é o dia do envio. É preciso definir quando ele pode ser usado como data da prestação, como tratar um envio atrasado e quando uma mudança de valor ou serviço exige nova confirmação do cliente.

## 4. DAS, faturamento e obrigações anuais

| Tema | Regra prevista e ponto de atenção |
| --- | --- |
| Geração e vencimento do DAS | A competência anterior deve ter a guia gerada no início do mês. O vencimento normal é dia 20 do mês seguinte, ajustado quando não houver expediente bancário. O Meio mostra o vencimento informado na guia. A obrigação do DAS continua nos meses sem faturamento. |
| Pagamento do DAS | O botão **Já paguei** solicita uma consulta. O Meio confirma o pagamento quando houver evidência oficial vinculada à competência. Se a informação ainda não estiver disponível, mostra que a verificação está pendente. Se vencida, a guia atualizada vem do sistema oficial. |
| Avisos do DAS | A proposta é avisar quando a guia estiver disponível, perto do vencimento e após o atraso. Os dias do PDF são sugestões. Os avisos devem acompanhar o vencimento real e cessar quando houver confirmação do pagamento. |
| Faturamento | Acompanhar notas autorizadas, descontar cancelamentos confirmados e identificar valores anteriores ao cadastro ou apurados fora do Meio. Cada valor precisa ter origem e período para evitar duplicidade. Se a cobertura estiver incompleta, o total exibido será o valor registrado no Meio. |
| Limite e avisos de receita | A LC 238/2026 prevê R$ 110 mil para 2027 e R$ 140 mil a partir de 2028, com proporcional no ano de abertura e condição orçamentária. A proposta do Meio usa 80% como aviso preventivo e 100% e 120% como marcos de acompanhamento. O produto alerta e orienta. O efeito fiscal do excesso exige análise contábil. |
| DASN-SIMEI | A declaração normal é referente ao ano anterior e vence em 31 de maio. A especificação prevê que o MEI revise os valores e informe se teve empregado antes da entrega, com guarda do recibo. Preparação e transmissão pelo Meio estão propostas para depois do lançamento inicial. |
| Atendimento a pessoa física | A ampliação para tomadores pessoa física depende de validar as alternativas aplicáveis em 2027 para consumidor final sem CNPJ, incluindo a DASN-SIMEI ou o documento fiscal consolidado, quando cabíveis. Também é preciso confirmar o tratamento do relatório mensal na transição de 2026 para 2027. |

Fontes oficiais para revisão. [LC 238/2026 — limites, empregados e vigência](https://www.planalto.gov.br/ccivil_03/leis/lcp/lcp238.htm) · [Resolução CGSN 140/2018 e alterações](https://normas.receita.fazenda.gov.br/sijut2consulta/link.action?idAto=92278) · [Manual do PGMEI](https://www8.receita.fazenda.gov.br/simplesnacional/arquivos/manual/manual_pgmei_2018.pdf) · [Serviço da DASN-SIMEI](https://www.gov.br/pt-br/servicos/declarar-receita-bruta-anual-para-o-mei) · [Receita Federal — DASN-SIMEI para consumidor final PF](https://www.gov.br/receitafederal/pt-br/assuntos/noticias/2026/outubro/novas-medidas-simplificam-obrigacoes-da-reforma-tributaria-para-nanoempreendedores-e-meis/)

## 5. Mensalidade, atendimento e documentos

- **Mensalidade.** O Asaas processa pagamentos, renovações e cancelamentos da assinatura. O Meio acompanha a situação e preserva o histórico. A mensalidade do Meio é independente do DAS.
- **Atraso da assinatura.** A especificação sugere avisar após 5 dias e suspender emissão automática e agendamentos após 15 dias, mantendo consulta e documentos acessíveis. Os prazos e a reativação após pagamento precisam de aprovação comercial.
- **Atendimento.** O cliente tem acesso aos dados da própria empresa. O suporte acompanha pendências e orienta correções. A administração gerencia acessos internos e configurações autorizadas. O acesso da AGB está proposto para uma fase posterior, limitado aos encaminhamentos e aos dados necessários ao atendimento contábil.
- **Documentos e histórico.** Guardar notas, guias, comprovantes e recibos disponíveis, com acesso somente a pessoas autorizadas. Registrar quem realizou alterações críticas e quando. O prazo de cinco anos previsto na especificação precisa ser validado por tipo de documento, incluindo o início da contagem e o acesso do cliente depois do cancelamento.

## 6. Pontos para a revisão do contador

1. **Triagem e limite.** Confirmar as regras por ano, os valores proporcionais no ano de abertura, as exceções de empregados e os efeitos de ultrapassar o limite em até ou acima de 20%. Indicar quando orientar o cliente ou encaminhá-lo à contabilidade.
2. **Nota mensal.** Validar data da prestação e competência, emissão em atraso, cancelamento, substituição e campos de IBS/CBS aplicáveis ao MEI.
3. **Total de receitas.** Definir como incorporar faturamento anterior, notas emitidas fora do Meio e cancelamentos retroativos, inclusive quando o ano já tiver sido declarado.
4. **DAS.** Confirmar como tratar pagamento ainda não localizado, guia atualizada, feriados bancários e débitos de competências anteriores ou em dívida ativa.
5. **Pessoa física e declaração anual.** Validar as regras da virada de 2026 para 2027, a possibilidade de documento consolidado, o uso da DASN-SIMEI, o tratamento do relatório mensal e o procedimento de retificação.
6. **Guarda e encaminhamento.** Confirmar os prazos de guarda por documento e quais dados podem ser compartilhados com a AGB. Validar com o jurídico o acesso após o cancelamento e as regras de privacidade.

Fontes para os fluxos de representação e consulta. [Portal Nacional da NFS-e — representação nas APIs](https://www.gov.br/nfse/pt-br/noticias/nova-funcionalidade-possibilita-representacao-e-alternancia-de-perfis-na-nfs-e) · [Serpro — serviços e procurações](https://apicenter.estaleiro.serpro.gov.br/documentacao/api-integra-contador/pt/servicos_vs_procuracoes/)
