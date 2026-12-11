# Emissão de NFS-e no Meio

## Onde estamos

A tela T2 já prepara a nota. O titular escolhe tomador e serviço, revisa os dados, salva um rascunho ou configura um agendamento mensal que pode pausar e retomar. O backend persiste essa preparação. Faltam a transmissão fiscal, o processamento automático dos agendamentos, a conciliação com o autorizador e a disponibilização da nota autorizada. [Preparação da NFS-e](preparacao-nfse.md)

O escopo deste plano é o MEI prestador de serviços com tomadores CNPJ. O piloto contempla emissão avulsa confirmada pelo titular e emissão mensal automática nos dias 1 a 28 ou no último dia do mês. A geração do DAS tem planejamento separado. [Regras de negócio](regras-de-negocio.md)

Na emissão mensal, o titular define no agendamento a regra para calcular a data da prestação. O Meio usa essa regra a cada mês e segue com o envio automático quando ela se aplica. Se houver uma exceção, a nota daquele mês aguarda revisão. O titular pode salvar a data corrigida e, em uma ação separada, confirmar o envio daquela nota. O Meio revalida os dados antes de liberar a nota para transmissão. O agendamento mantém sua regra para os demais meses.

Alterar o tomador, o serviço, o valor ou a regra da data da prestação exige uma nova autorização explícita do titular para os próximos envios com esses dados. Alterar apenas o dia de envio mantém a autorização vigente. A confirmação do agendamento e a confirmação de uma nota com data excepcional são ações distintas.

Se chegar o dia do envio com a nova autorização pendente, o Meio retém a nota daquele mês e avisa o titular. A nota fica visível como pendente de autorização e o processador fica impedido de transmiti-la, inclusive com os dados anteriores. Reautorizar o agendamento libera os próximos envios programados. A nota retida continua fora da fila de transmissão. Para enviá-la, o titular revisa os dados e confirma aquela nota em uma ação própria, após as validações fiscais aplicáveis ao envio após a data programada.

## Serviços oficiais

O canal aplicável ao MEI é a **API do Emissor Público Nacional da NFS-e**, operada pela **SEFIN Nacional**. O Meio usará o autorizador nacional para os MEIs atendidos, independentemente do município. A administração estadual da NF-e de mercadorias usa outro sistema. [Orientação oficial para o MEI](https://www.gov.br/nfse/pt-br/mei-prestadores-de-servico-de-todo-o-pais-estao-obrigados-a-emitir-nfs-e)

| Operação | Rota da SEFIN Nacional | Uso no Meio |
| --- | --- | --- |
| Autorizar | `POST /nfse` | Enviar a Declaração de Prestação de Serviços (DPS) em XML assinado, compactado em GZip e codificado em Base64. A resposta traz a nota autorizada ou a rejeição. |
| Conciliar pelo identificador da declaração | `GET /dps/{id}` | Recuperar a chave da nota quando a transmissão ficou sem resposta conclusiva. |
| Consultar a nota pela chave | `GET /nfse/{chaveAcesso}` | Recuperar o XML autorizado e reconciliar o registro local. |
| Registrar e consultar eventos | `POST` e `GET /nfse/{chaveAcesso}/eventos` | Etapa específica de cancelamento, após a homologação da emissão. Validar o retorno do evento antes de atualizar o status. |

[Manual oficial das APIs do Emissor Nacional](https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/documentacao-atual/manual-contribuintes-emissor-publico-api-sistema-nacional-nfs-e.pdf/%40%40download/file) · [Endereços oficiais por ambiente](https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/apis-prod-restrita-e-producao)

**Ambientes.** Começar em Produção Restrita. Adotar como alvo o leiaute 1.02 da NT 009, publicado também em produção, onde o portal lista 1.01 e 1.02 em paralelo. Confirmar o contrato efetivo e testar as rotas de emissão e de consulta na Produção Restrita com os respectivos anexos e XSD antes de habilitar o endereço de produção. Configurar endpoint, ambiente e versão em conjunto. [Produção Restrita](https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/producao-restrita) · [Documentação de produção](https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/documentacao-atual)

**Identificadores fiscais.** A NT 009 inclui CNPJ alfanumérico e altera a composição do identificador da NFS-e. Revisar as validações de cadastro que aceitam apenas dígitos. Preservar a chave como texto conforme o esquema vigente e testar a consulta e o QR Code com uma chave do novo formato. [NT 009 v1.02, itens 2.1 e 2.17](https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/rtc/nt-009-se-cgnfse-v1-02.pdf)

**Procuração.** O MEI concede ao Meio a autorização específica da NFS-e no Portal de Serviços da Receita Federal. Com a autorização vigente, o Meio pode usar seu e-CNPJ para autenticar a conexão por certificado (mTLS) e assinar a DPS. O CNPJ do prestador continua como emitente. Confirmar o vínculo com um MEI autorizado no ambiente de testes e bloquear novos envios quando a procuração estiver pendente, vencida ou revogada. [FAQ oficial, seções 17.7 e 28](https://www.gov.br/nfse/pt-br/perguntas-frequentes/teste-do-perguntas)

**XML e PDF.** Guardar o XML autorizado e gerar o PDF do DANFSe a partir dele seguindo a NT 008. O portal informa que a API governamental de geração do PDF está suspensa. Disponibilizar ambos com verificação de acesso à empresa emitente. [FAQ oficial, seção 17.8](https://www.gov.br/nfse/pt-br/perguntas-frequentes/teste-do-perguntas) · [NT 008 v1.02](https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/rtc/nt-008-se-cgnfse-danfse-20260714-v1-02.pdf)

## Etapas propostas

| Etapa | Trabalho | Critério de aceite |
| --- | --- | --- |
| 1. Homologar procuração e leiaute | Preparar e-CNPJ do Meio e procuração de um MEI de referência. Validar com a contabilidade os códigos de serviço e os campos fiscais exigidos do MEI. Conferir série da DPS e eventual uso de outro emissor via API. | A Produção Restrita autoriza uma nota do MEI representado e recusa o cenário sem procuração. As consultas por DPS e chave recuperam a mesma nota. |
| 2. Concluir a emissão avulsa | Reaproveitar T2 e o pedido fiscal existente. Na confirmação, congelar os dados, reservar série e número da DPS em transação e registrar o pedido na fila persistente do MySQL. Um processador em segundo plano assina, transmite e guarda o retorno. Exibir andamento, rejeição ou autorização em Notas. | Uma confirmação gera no máximo uma nota, inclusive com cliques repetidos, reinício do serviço ou resposta perdida. O titular autorizado consulta XML e DANFSe e recebe orientação se houver rejeição. |
| 3. Ativar a emissão mensal | Reaproveitar os agendamentos e gerar um único pedido por agendamento e mês de execução, no horário de Brasília. Revalidar ativação, situação do agendamento, autorização dos dados e procuração antes do envio. Calcular a data da prestação pela regra do titular e registrá-la separadamente da data de envio. Encaminhar a ocorrência para revisão quando houver uma exceção. | Testes cobrem dia 15, último dia de fevereiro, pausa, retomada, procuração revogada e execução concorrente. Uma ocorrência regular segue automaticamente. Uma autorização pendente impede o envio e gera um aviso. A reautorização libera os próximos envios programados. A nota retida e a nota com data corrigida exigem confirmação específica. |
| 4. Preparar a operação do piloto | Testar isolamento entre empresas, recuperação após falhas, alertas de emissão e rotação do certificado. Homologar cancelamento por evento com as condições fiscais validadas antes de disponibilizá-lo. | O operador consegue investigar um pedido pendente. O painel reflete os resultados confirmados pelo autorizador. Manual e recorrente são homologados para o piloto. |

Se a SEFIN receber a DPS, mas o Meio perder a resposta, o pedido entra em conciliação. Consultar pelo identificador original antes de decidir sobre nova transmissão. Se a consulta também for inconclusiva, manter o pedido pendente para nova conciliação e sinalizar para operação conforme o limite aprovado. Em uma tentativa autorizada pela política de retomada, preservar a identidade da DPS. Uma rejeição definitiva deve indicar o dado a corrigir. Guardar o certificado e sua senha em segredos do ambiente. Usar identificadores de correlação e códigos de retorno nos logs e restringir o acesso ao XML e PDF.

O procedimento de [homologação de NFS-e](homologacao-nfse.md) cobre a primeira etapa. Em desenvolvimento, os fluxos avulso e mensal podem ser exercitados com a [SEFIN simulada](emissao-nfse-simulada.md).

## Validações antes do piloto

**Pendências de homologação.** Confirmar o formato exato da requisição e da resposta da versão 1.02, inclusive os retornos para DPS ainda indisponível e procuração revogada. Validar com a contabilidade as opções para a regra da data da prestação, os campos fiscais dos serviços do piloto e as regras aplicáveis quando o envio atrasar ou houver pedido de cancelamento. O prazo de cancelamento deve considerar a parametrização aplicável. [FAQ oficial da NFS-e](https://www.gov.br/nfse/pt-br/perguntas-frequentes/teste-do-perguntas)
