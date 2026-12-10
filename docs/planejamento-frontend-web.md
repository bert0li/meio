# Meio — revisão do plano para frontend web

**Proposta para revisão.** Este texto atualiza a seção 8 do planejamento, os critérios de aceite do lançamento e a fronteira entre a interface e o backend.

## Uso em computador e celular

O Meio terá **uma aplicação web responsiva**, acessada pelo navegador em desktops, notebooks e celulares. A mesma conta, os mesmos dados e as mesmas rotinas estarão disponíveis nos dispositivos. O lançamento usa o navegador como canal de acesso. Instalação como PWA e aplicativo nativo podem ser avaliados após o piloto.

| Área | No computador | No celular |
| --- | --- | --- |
| **Cliente MEI** · `/app` | Navegação lateral, resumo do mês e listas com filtros | Navegação compacta, formulário em etapas e ação de emitir nota em destaque. Notas e guias aparecem em listas legíveis, com acesso aos documentos e à linha digitável |
| **Operação do Meio** · `/operacao` | Menu lateral, filas de pendências, tabelas e detalhes da empresa | Menu recolhível, filtros compactos e acesso ao detalhe e às ações autorizadas. Tabelas que precisem manter várias colunas podem rolar dentro do próprio componente |

A área acessível depende do perfil e do vínculo do usuário, independentemente do dispositivo. Usar a identidade visual do Meio nas duas áreas, com navegação própria para cada público.

## Implementação recomendada

**ASP.NET Core Razor Pages em .NET 10**, com HTML renderizado no servidor, CSS responsivo e JavaScript pontual para interações como abrir menus, copiar a linha digitável e atualizar o status de uma nota. Os fluxos do lançamento são principalmente formulários, listas, acompanhamento de status e links para documentos. Razor Pages atende esses fluxos com C# e permite aproveitar a estrutura HTML do tema. [Microsoft — Razor Pages no ASP.NET Core](https://learn.microsoft.com/aspnet/core/razor-pages/?view=aspnetcore-10.0)

- **Mesmo deploy inicial.** Hospedar páginas e API no mesmo ASP.NET Core e domínio. Manter páginas e recursos visuais agrupados por área de interface no host, com layouts comuns. As páginas e os endpoints usam os mesmos casos de uso de `Meio.Application`. Os endpoints HTTP permanecem organizados como Minimal APIs nos casos previstos pelo plano.
- **Sessão web.** Usar a autenticação do Meio com JWT Bearer, renovação de uso único e sessão no armazenamento local. [Guia de autenticação](autenticacao-meio-operacao.md) As permissões continuam sendo verificadas no servidor. No retorno do checkout do Asaas, mostrar o estado confirmado pelo backend, inclusive quando o pagamento ainda estiver em processamento.
- **Rotinas fiscais.** O navegador consulta o andamento. A emissão de NFS-e, o agendamento e a geração do DAS continuam no servidor quando o usuário fecha a aba, troca de dispositivo ou perde conexão. Arquivos fiscais e páginas autenticadas ficam fora de qualquer cache offline.
- **Alternativas.** React com TypeScript é uma opção se a equipe já tiver experiência sólida com essa stack ou se os fluxos passarem a exigir muita interação no navegador. O HTML e os estilos do Gentelella precisariam virar componentes React. Blazor também é viável se houver necessidade de componentes ricos em C#. Para o escopo atual, Razor Pages com interações pontuais tem menor custo de adaptação.

## Gentelella v4

**Recomendação de uso.** Adotar seletivamente o Gentelella para o painel interno. Aproveitar menu, formulários, tabelas, cartões e indicadores de situação. Para o cliente MEI, usar a identidade do Meio e reaproveitar elementos do tema onde ajudarem na navegação, principalmente em telas estreitas.

| Critério | Resultado |
| --- | --- |
| Responsividade | O tema tem menu lateral no desktop e menu recolhível no celular. A demonstração pública do painel se ajustou a 1366, 390 e 320 px sem rolagem horizontal da página no carregamento. O menu abriu nas duas larguras móveis. A página de exemplo **Invoice** também se ajustou a 390 px. |
| Adequação ao negócio | A interface atende bem listas de empresas, notas rejeitadas, guias vencidas e formulários internos. Os fluxos do MEI para emitir nota, cadastrar recorrência e consultar o DAS precisam de telas próprias. A página de fatura do tema é apenas uma demonstração visual. |
| Integração | A v4 vem em HTML, SCSS e JavaScript, com Vite no projeto original. Seus trechos podem ser adaptados para layouts e componentes Razor. Recomendo importar só os estilos e comportamentos necessários. Login, permissões, paginação com dados reais e validação serão do Meio. |
| Acessibilidade e licença | O projeto declara licença MIT, que permite uso comercial com preservação dos avisos de licença exigidos. O mantenedor informa que o tema ainda não passou por auditoria formal de acessibilidade. O teste em navegador foi pontual, na demonstração pública. Ainda falta validar as telas do Meio em dispositivos reais. |

[Repositório oficial](https://github.com/ColorlibHQ/gentelella) · [Demonstração pública](https://preview.colorlib.com/theme/gentelella/) · [Arquitetura do tema](https://gentelella.colorlib.com/docs/architecture/) · [Licença MIT](https://github.com/ColorlibHQ/gentelella/blob/master/LICENSE.txt)

## Mudança no aceite do lançamento

Após a aprovação do plano, a primeira validação de interface deve usar duas telas representativas com dados fictícios. Uma tela do MEI para revisar uma NFS-e e uma tela interna para tratar notas rejeitadas. Elas permitem avaliar a experiência móvel e o custo real de adaptar o tema antes de replicar o desenho pelo produto.

- Validar emissão de nota, pausa de agendamento, consulta do DAS, download de PDF/XML e retorno do checkout do Asaas em Chrome para Android e Safari para iOS, além dos navegadores de desktop.
- Verificar formulários e navegação por teclado, foco do menu, toque, contraste, zoom e leitura em 320 px. Conter rolagem horizontal nas tabelas que precisem de duas dimensões. [W3C — WCAG 2.2, adaptação do conteúdo à largura](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html)
- Verificar que o usuário consegue consultar o estado de um pedido após reabrir a página ou entrar em outro dispositivo e que a autorização é aplicada em ambas as áreas.
