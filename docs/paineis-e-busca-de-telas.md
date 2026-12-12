# Painéis e busca de telas do Meio

O cabeçalho do painel do titular e da operação oferece **Buscar telas**. Abra por toque, clique, **⌘K** no Mac ou **Ctrl+K** nos demais sistemas. Digite parte do nome, use as setas para escolher, **Enter** para abrir e **Esc** para fechar. A busca usa as opções disponíveis no menu da sessão e aceita termos sem acentos. No titular, as áreas contratuais aparecem após a ativação. Regras e Usuários operadores aparecem para operadores autorizados como administradores.

## Menu e formulários

- No desktop, **Recolher menu** mantém uma faixa com os ícones dos grupos. Clique em um grupo para expandir o menu e abrir o submenu. Em telas estreitas ou com pouca altura, como o celular na horizontal, o menu abre sobre a página e fecha ao escolher uma tela.
- A marca Meio no menu leva ao início do painel do perfil atual. A busca também encontra opções de submenus fechados, sempre de acordo com as permissões e a situação de acesso da conta.
- Cadastros, edições e confirmações abrem em janelas centrais. O cadastro da empresa e a preparação de NFS-e mantêm o preenchimento e a revisão na mesma janela. Quando necessário, essas janelas ocupam a tela no celular.
- Se o servidor rejeitar uma alteração, o formulário continua aberto com os campos preenchidos e a mensagem. Ao fechar a janela, o foco volta ao botão de origem quando ele ainda está disponível.
- Nas caixas de seleção, a caixa fica alinhada à primeira linha do rótulo. Clique ou toque também no texto para marcar ou desmarcar. Em telas pequenas, o rótulo oferece uma área de toque de pelo menos 44 pixels de altura. O cadastro da empresa usa duas colunas onde há espaço e passa a uma coluna em telas estreitas.

## Áreas entregues

| Área do inventário | O que está disponível |
| --- | --- |
| C1, C2 e C7 | Solicitação e triagem existentes, orientação para abrir CNPJ, pedido de contato contábil com consentimento e resumo cadastral com pendências verificáveis. |
| C3 e T5 | Descrição do serviço e dados de contato, endereço e observação do tomador. O CNPJ permanece fixo na edição. |
| C4 | Orientação de procuração e consulta das autorizações registradas. |
| C6 | O painel mantém a ativação existente. A Conta consulta assinaturas e cobranças. |
| T1 | Indicadores do ano (faturado, projeção, folga, notas no mês), medidor do limite, gráfico de faturamento mensal, DAS do mês, declaração anual, maiores tomadores e situação da conta, além do resumo da empresa. A cobertura aparece como completa ou parcial. [Indicadores dos painéis](paineis-indicadores.md) |
| T3 e T4 | Lista filtrável por estado, detalhe, histórico e download dos arquivos existentes quando configurado. |
| T7, T8, T9 e T10 | Consultas de receitas, documentos, avisos pendentes e resolvidos e declaração anual. A declaração também oferece o acesso ao serviço oficial. |
| T11 | Perfil, segurança, pausa e retomada de agendamentos registrados, consultas da assinatura e chamados. O perfil abre na janela Minha conta, pelo avatar com as iniciais na barra superior. [Perfil do usuário](perfil-usuario.md) |
| Visão geral da operação | Contadores de clientes, solicitações, DAS em atraso, notas rejeitadas, chamados e encaminhamentos. Cada contador abre a fila correspondente. [Indicadores dos painéis](paineis-indicadores.md) |
| P1 a P4 | Carteira com busca, ficha resumida, fila de guias vencidas já registradas e fila de pedidos rejeitados. |
| P5 | Titular abre o chamado e responde. Operador consulta, responde e altera a situação, registrando o responsável na primeira atualização. Uma resposta do titular em **Aguardando o cliente** muda a situação para **Em atendimento**. Uma resposta do operador em **Em atendimento** muda a situação para **Aguardando o cliente**. A mensagem e a mudança são gravadas juntas, com auditoria. |
| P6 a P8 | Consulta administrativa dos parâmetros e usuários internos, além da fila de encaminhamentos. Dados de contato só são exibidos na fila quando existe consentimento registrado. |

## Configuração

- A migração `AmpliarCadastrosEAtendimentoMei` é aditiva e executa com o perfil **Meio Desenvolvimento**. Em produção, segue o fluxo de migrações do projeto.
- Regras e Usuários operadores exigem a permissão **Administrador?** em um perfil de operador ativo. [Administração de operadores](operadores-iniciais.md)
- Para baixar arquivos já registrados, configure `Documentos__DiretorioPrivado` como um diretório absoluto fora da raiz pública, sob controle da API. O arquivo fica em `<raiz>/<EmpresaId sem hífens>/<ChaveArmazenamento>`. A chave é um nome simples de arquivo e o download exige acesso à empresa.

## Funcionalidades com dependências pendentes

A emissão de NFS-e e a geração de DAS seguem fora da entrega. A conferência oficial da procuração, a consulta externa do CNPJ e a homologação do checkout dependem das respectivas integrações. A área de documentos lista e baixa arquivos já disponibilizados pelo backend. Uploads, exportação anual e entrega da DASN-SIMEI pelo Meio seguem pendentes. As filas operacionais são consultivas até que existam ações homologadas de nova consulta fiscal, reenvio e correção no emissor. A gestão de regras e operadores é consultiva e a AGB ainda não tem acesso próprio. Cadastro de receitas de pessoas físicas, mudanças nas regras de privacidade e gestão completa da assinatura seguem as decisões pendentes do produto.

[Inventário original das telas](inventario-de-telas.md) · [Primeira entrega](frontend-primeira-entrega-operacao.md)
