# Manuais do Meio por perfil

Titulares e operadores devem conseguir aprender, na própria jornada do Meio, como concluir os processos disponíveis em cada tela.

## Escopo

- Cada tela terá um manual didático para o perfil que a utiliza. Quando a mesma área tiver ações diferentes para titular e operador, o conteúdo explicará as ações de cada perfil.
- Os manuais terão componentes compartilhados. A avaliação visual usará o Gentelella como referência e considerará a navegação, a busca e a identidade visual já usadas no Meio. [Painéis e busca do Meio](paineis-e-busca-de-telas.md) · [Inventário de telas](inventario-de-telas.md)
- **Acesso na tela e na Central de ajuda.** O usuário pode consultar o manual da tela atual e encontrar na Central os manuais disponíveis para o seu perfil.
- **Passo a passo com exemplos.** A primeira versão usará instruções numeradas, os nomes dos controles, exemplos fictícios e o resultado esperado. Dúvidas complementares podem ficar em seções expansíveis.
- **Ajuda antes do login.** Incluir manuais nas telas públicas de acesso desde a primeira versão. A pessoa poderá consultar a ajuda da própria tela para criar conta, confirmar ou reenviar a confirmação de e-mail, entrar e recuperar a senha.
- **Ações de teste.** Incluir ajuda para simulação e homologação desde a primeira versão. Exibir as instruções, identificadas como teste, somente quando a ação correspondente estiver habilitada para a conta naquele ambiente. [DAS simulado](das-simulado.md) · [NFS-e simulada](emissao-nfse-simulada.md)

## Design proposto

- Usar a mesma fonte de conteúdo e o mesmo componente de leitura nas duas entradas. Reaproveitar o painel compartilhado e o comportamento de teclado e retorno de foco já usado nas janelas do Meio. A ajuda em formulários deve preservar os campos preenchidos e a etapa atual. [Painel compartilhado](../src/frontend/Meio.Web/Pages/Shared/_Painel.cshtml) · [Componente de janelas](../src/frontend/Meio.Web/wwwroot/js/janelas-painel.js)
- Usar os cartões do Gentelella como referência para agrupar temas na Central, listas numeradas para o passo a passo e acordeões para dúvidas complementares. A prévia indicada não abriu na ferramenta de consulta. Os componentes foram conferidos na documentação do tema e na folha de estilos local. [Playground do Gentelella](https://gentelella.colorlib.com/docs/playground/#whats-in-the-playground) · [Estilos locais](../src/frontend/Meio.Web/wwwroot/gentelella/gentelella-4.0.1.css)
- Filtrar os guias pelas permissões vigentes da conta, incluindo a distinção entre operadores comuns e administradores. Quando o conteúdo for restrito, validar a permissão também na entrega pelo servidor. [Navegação por perfil](planejamento-layout-navegacao.md#submenus-aprovados)
- Organizar o catálogo por identificador estável de tela, público, assunto e requisitos de acesso. Manter os textos versionados junto ao projeto e compartilhar trechos que descrevam o mesmo comportamento. A Central poderá buscar por título, tarefa e termos usados na interface, com reaproveitamento da normalização da busca atual. A busca de telas continua levando às telas, e a busca da Central leva aos guias.
- Preferir uma janela de ajuda a partir do cabeçalho da tela e uma página de leitura a partir da Central, ambas com o mesmo conteúdo. Em formulários que já estão em uma janela, usar uma seção de ajuda no próprio formulário para manter os campos e evitar sobrepor janelas. Nas telas públicas, reaproveitar o componente de leitura e oferecer a ajuda perto do formulário.
- Usar o inventário como referência e conferir cada guia contra as telas e os estados realmente disponíveis. Uma área parcial recebe instruções sobre as ações em uso. O catálogo deve acompanhar mudanças de rótulos, permissões e disponibilidade na revisão que alterar o fluxo. [Inventário de telas](inventario-de-telas.md) · [Pendências de homologação](pendencias-homologacao-e-lancamento.md)

## Exemplo para validar a proposta

Em **Chamados**, o titular encontra o roteiro de abertura, acompanhamento e resposta. O operador encontra o roteiro para atender o chamado e alterar sua situação. Os dois guias podem compartilhar a explicação dos estados e usar exemplos diferentes para as ações de cada perfil. [Fluxos dos painéis](paineis-e-busca-de-telas.md)

## Verificação da primeira versão

- Conferir a cobertura de cada tela em uso, incluindo as públicas, os painéis e as áreas reservadas a administradores. Verificar que a ajuda contextual abre o guia da tela ativa e que o mesmo conteúdo pode ser encontrado pela Central.
- Verificar como visitante, titular antes e depois da ativação, operador comum e administrador. Conferir a busca e os acessos diretos e confirmar que guias restritos e seções de teste só são entregues quando autorizados.
- No Chrome em desktop e celular, percorrer pelo menos um fluxo público, um de titular e um de operador seguindo apenas o guia. Conferir rótulos e resultados, navegação por teclado, foco ao fechar e preservação dos dados quando houver um formulário aberto.
- Em um ambiente com simulação habilitada, conferir a ajuda do DAS ou da NFS-e. Repetir com a ação desabilitada e verificar que as instruções de teste estão ausentes da tela, da Central e de acessos diretos.

## Questões em aberto

Nenhuma para a primeira versão. O funcionamento e a manutenção do que foi implementado estão no [guia dos manuais do Meio](manuais-do-meio.md).
