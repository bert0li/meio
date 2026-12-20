# Tema visual, modo escuro e polimento da interface

Registro de 20/12/2026. Escopo: só frontend (Meio.Web) e as páginas de acesso geradas pela API
(`RotasAcesso.ExibirAcesso` e `RotasIdentidade.Pagina`). Nenhuma regra de negócio, rota ou contrato mudou.

## Decisões

- **Gentelella atualizado de 4.0.1 para 4.2.2.** A folha foi gerada do repositório oficial
  (`npm ci` + `vite build`, commit `3f9d772`, 17/11/2026) e copiada para
  `wwwroot/gentelella/gentelella-4.2.2.css`. A diferença para a 4.0.1 é quase toda troca de `left/right` por
  propriedades lógicas e correções de rolagem horizontal em 390 px. Licença MIT mantida em `LICENSE.txt`.
- **A identidade do Meio prevalece sobre as cores do Gentelella.** O `meio.css` define papéis
  (`--fundo`, `--superficie`, `--texto`, `--texto-2`, `--linha`, `--primaria`, `--menu-fundo`, avisos de
  sucesso, alerta e erro) e aponta as variáveis do Gentelella (`--primary`, `--bg-surface`, `--text`,
  `--sidebar-bg` etc.) para eles. Assim os componentes do tema (cartões `.stat`, `.card`, `.status`,
  `.tb-btn`, `.tb-avatar`) seguem marinho, Azul Meio, Céu e Névoa.
- **Tema escuro derivado do marinho**, não o cinza-azulado do Gentelella. A marca usa a versão em negativo
  prevista no estudo de identidade (o "o" em céu e o visto em branco).
- **Escolha do tema:** sem escolha salva, segue o sistema operacional (`prefers-color-scheme`). O botão de
  sol/lua grava `meio-tema` = `claro` ou `escuro` no `localStorage` e vale para todas as abas abertas.
- **Sem clarão ao abrir:** `js/tema.js` é carregado sem `defer` no `<head>` e marca `<html data-theme>` antes
  da primeira pintura. É arquivo próprio porque a CSP é `script-src 'self'` (script inline seria bloqueado).
- **Ícones:** os caracteres Unicode do menu e dos indicadores (⌂ ▦ ▤ ☷ ◉ ☰ × etc.) foram trocados por SVG de
  traço no mesmo desenho do Gentelella (`Icones.cs`), porque variavam de tamanho e de fonte entre sistemas.

## Onde fica

| Peça | Arquivo |
| --- | --- |
| Tokens claro/escuro e ajustes | `src/frontend/Meio.Web/wwwroot/css/meio.css` (blocos `:root`, `html[data-theme="dark"]` e "Polimento visual") |
| Alternância de tema | `src/frontend/Meio.Web/wwwroot/js/tema.js` |
| Ícones e botão de tema | `src/frontend/Meio.Web/Icones.cs` (`Icones.Svg`, `Icones.BotaoTema`) |
| Botão no painel | `Pages/Shared/_Painel.cshtml` (barra superior, ao lado da conta) |
| Botão na página inicial | `Pages/Inicio.cshtml` (cabeçalho) |
| Botão nas telas de acesso | `RotasAcesso.cs` e `RotasIdentidade.cs` (canto superior direito) |
| Gráfico de faturamento | `js/indicadores-titular.js` lê as cores dos tokens `--grafico-*` e redesenha no evento `meio-tema` |

Para um componente novo, use os papéis (`var(--superficie)`, `var(--texto)`, `var(--linha)`...) em vez de
`white` ou de hexadecimal; assim ele funciona nos dois temas sem regra extra.

## Quebras de texto corrigidas

Levantamento automático (Playwright) em 31 telas do titular, da operação e de acesso, em 1440, 1024 e 390 px:

- **Valores partidos nas tabelas** ("R$ 3.20 / 0,50" na lista de notas): `overflow-wrap: anywhere` nas
  células reduzia a largura mínima da coluna. Agora as células usam `break-word` e valores ficam inteiros.
- **Período da receita no celular** ("10/03/2025 a 31/12/2025") passava 5 px da borda do cartão: no layout de
  cartão (até 600 px) as datas podem quebrar entre início e fim.
- **"Fiscal e documentos" em duas linhas no menu**: menu com 252 px (largura do Gentelella) e um só tamanho
  de texto para grupos, atalhos e subitens.
- **Subtítulo colado na lista** (Resumo da empresa → "Últimas notas autorizadas"): respiro antes de `h3`.
- **Rótulo "Buscar telas" visível dentro da busca**: a classe `visually-hidden` não existe no Gentelella 4;
  passou a existir no `meio.css`.
- Cabeçalhos de tabela sem quebra; situação (`.status`) de 11,5 px para 0,8 rem.

## Verificação

- Contraste de texto medido nas telas principais nos dois temas (mínimo 4,5:1, 3:1 para texto grande): sem
  falhas, exceto o avatar com gradiente, que o medidor não lê (texto branco sobre azul).
- `dotnet format whitespace Meio.slnx --verify-no-changes --no-restore` e suíte completa (94/94).
