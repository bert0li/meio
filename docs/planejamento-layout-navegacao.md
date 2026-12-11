# Revisão do layout e da navegação do Meio

Facilitar a navegação nos painéis do titular e do operador, aproximar as ações do lugar em que o usuário está trabalhando e corrigir problemas de alinhamento em desktop e celular.

## Escopo

- Permitir recolher e expandir o menu lateral. Agrupar as opções existentes em submenus que façam sentido para cada perfil, respeitando as permissões e a ativação da empresa.
- No desktop, manter uma faixa compacta com ícones quando o menu estiver recolhido. A marca e os grupos continuam acessíveis, com rótulos que podem ser identificados por teclado e leitor de tela.
- Fazer a marca Meio dentro do painel abrir o painel do perfil atual. Para o titular, o destino é `/painel`. Para o operador, é `/operacao`. `_Painel.cshtml` é o layout compartilhado dessas páginas.
- Abrir as ações existentes de inclusão, alteração e exclusão ou inativação em janelas centrais no desktop. Isso inclui os fluxos longos de cadastro da empresa e preparo de NFS-e, com o preenchimento e a revisão na mesma janela. Ao fechar, devolver o usuário ao ponto da página ou lista em que estava.
- Revisar alinhamento de títulos, rótulos, campos, mensagens, botões, cartões e tabelas, incluindo telas estreitas e textos longos. Reaproveitar componentes e estilos compartilhados onde couber.

## Como era antes

O botão de menu estava disponível somente em telas estreitas. As opções apareciam em uma lista por perfil e a marca apontava para a página pública. Os formulários de tomadores, serviços e operadores apareciam dentro da página. A busca de telas já usava um diálogo. [Layout dos painéis](../src/frontend/Meio.Web/Pages/Shared/_Painel.cshtml) · [Marca](../src/frontend/Meio.Web/Pages/Shared/_Marca.cshtml) · [Painel do titular](../src/frontend/Meio.Web/Pages/Painel.cshtml) · [Áreas de operação](../src/frontend/Meio.Web/Pages/Shared/_AreasOperacao.cshtml)

A última célula das tabelas ficava à direita, mesmo quando o cabeçalho da coluna estava à esquerda. A inspeção dos formulários também identificou caixas de seleção acima da primeira linha dos rótulos. [Estilos do Meio](../src/frontend/Meio.Web/wwwroot/css/meio.css)

## Submenus aprovados

| Perfil | Opções diretas | Grupos sugeridos |
| --- | --- | --- |
| Titular | Minha empresa, Conta | **Cadastros** com Tomadores e Serviços. **Fiscal e documentos** com Procurações, Preparar NFS-e, Notas, Receitas, Documentos e Declaração anual. **Acompanhamento** com Avisos e Chamados. |
| Operador | Minha conta | **Empresas** com Solicitações de empresa e Clientes. **Fiscal** com DAS em atraso e Notas rejeitadas. **Atendimento** com Chamados e Encaminhamentos. **Administração** com Regras e Usuários operadores, quando autorizado. |

## Comportamento aprovado

- **Navegação.** No celular, o menu abre sobre o conteúdo e fecha ao navegar. No desktop, a faixa compacta mantém ícones identificáveis e permite abrir os submenus por clique ou teclado. A busca encontra itens de submenus recolhidos. A opção atual fica marcada.
- **Formulários.** Usar um componente de diálogo compartilhado para tomadores, serviços, operadores, cadastro e ajuste de empresa, formulários de chamados e decisões da operação. Aplicar o mesmo padrão à preparação de notas, às edições de agendamentos e às revisões que já fazem parte do fluxo atual. A página de origem mantém o contexto, como lista, histórico ou resumo.
- **Confirmações.** Usar janelas compactas nas ações que já pedem confirmação, como inativar operador. Manter o efeito original da ação e a proteção do último administrador. Consultas, filtros e históricos continuam na página.
- **Uso em telas estreitas.** Usar janelas amplas para formulários longos no desktop e ocupar a tela no celular quando necessário. Manter o título e os botões acessíveis durante a rolagem. Em erro, preservar os campos preenchidos e mostrar a mensagem na própria janela. Após salvar, atualizar a página de origem e devolver o foco. Cancelar ou fechar não grava alterações.
- **Apresentação.** Preservar a identidade do Meio e a estrutura Razor existente. Revisar a página pública e as telas de acesso quanto a alinhamento; a mudança de menu e os formulários flutuantes se aplicam aos painéis. Manter contratos, permissões e regras das operações.

## Sequência e verificação

| Etapa | Entrega | Como verificar |
| --- | --- | --- |
| Navegação por perfil | Menu compacto, submenus, navegação no celular e destino da marca | Abrir e recolher o menu com mouse, toque e teclado. Verificar a marca em `/painel` e `/operacao`. Buscar uma página de submenu fechado e verificar que as telas administrativas continuam restritas. |
| Formulários compartilhados | Janelas para cadastros, edição, confirmações e fluxos longos | Testar tomador, serviço e operador. Simular erro e cancelar com dados preenchidos. Conferir a atualização após salvar e a volta de foco. Percorrer solicitação de empresa, emissão simulada e agendamento até a revisão, sem mudar suas regras. |
| Revisão visual | Alinhamento consistente em tabelas, detalhes, formulários e cabeçalhos | Conferir largura de celular, tablet e notebook. Usar nomes e mensagens longas, tabelas com e sem coluna de ações e telas com e sem registros. |

O comportamento disponível está registrado no [guia dos painéis e da busca](paineis-e-busca-de-telas.md).
