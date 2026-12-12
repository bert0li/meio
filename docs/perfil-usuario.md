# Perfil do usuário e avatar na barra superior

Entrega de 12/12/2026. O nome do usuário na barra superior virou um avatar com as iniciais. O avatar, o item
"Minha conta" do menu lateral e o botão "Alterar senha ou encerrar sessões" da área Conta abrem a janela
"Minha conta". O layout segue o "Your profile" (`profile.html`) do Gentelella 4.

## 1. Decisões aprovadas

- Só frontend. A API não ganhou rotas. A janela usa `GET /api/acesso/conta`, `POST /api/acesso/alterar-senha` e
  `POST /api/acesso/sair`, que já existiam.
- Nome e e-mail ficam só para leitura. O modelo do tema edita nome, e-mail e telefone, mas o Meio não tem rota para
  isso. Trocar e-mail afeta identidade e confirmação, então fica para uma decisão à parte.
- Ficaram de fora os blocos do tema sem dado no Meio: anel de "completar perfil", conquistas, contas conectadas,
  notificações e lista de dispositivos.
- A página `/acesso` continua igual para login e aceite de termos.

## 2. Regra das iniciais

`obterIniciais(nome, reserva)` em `wwwroot/js/perfil-usuario.js`:

- Usa a primeira letra do primeiro e do último nome. Ignora os conectivos da, das, de, des, di, do, dos, du, e.
- Nome com uma palavra mostra uma letra. Nome vazio usa a primeira letra do e-mail. Sem nenhuma letra, mostra "?".
- Acentos ficam (Érica Ávila → ÉÁ). Pontuação antes da letra é ignorada ((Zé) Carlos → ZC).

| Nome | Iniciais |
| --- | --- |
| Ana Paula de Souza | AS |
| Maria das Graças Oliveira dos Santos Albuquerque | MA |
| Bruno | B |

## 3. Componentes

| Parte | Onde | Base no Gentelella |
| --- | --- | --- |
| Avatar da barra | `#conta-menu` em `_Painel.cshtml` | `.tb-avatar`, com o degradê do Meio (`--azul` → `--marinho`) |
| Resumo (avatar grande, nome, e-mail, papel) | `#modelo-perfil-usuario` | `.avatar.avatar-xxl`, cartão de resumo do `profile.html` |
| Informações pessoais | idem | cartão "Personal information", com a lista `.dados` |
| Alterar senha | idem | formulário do tema, com os campos do Meio |
| Sessões | idem | botão "Sair de todos os dispositivos" |
| Assinatura e cobranças | idem | só para titular com o item Conta liberado no menu |

A janela usa o mesmo `criarJanela` dos outros formulários, em tamanho `ampla`. Ela fica centralizada com fundo
escurecido, Esc fecha e o foco volta para quem abriu. No celular ocupa a tela inteira.

Em telas largas são duas colunas: resumo e Sessões à esquerda, dados e senha à direita. Até 760 px vira uma coluna, na
ordem resumo, dados, senha e Sessões.

## 4. Fluxos

- **Alterar senha:** pede a senha atual e a nova, com no mínimo 12 caracteres (`minlength` no campo e validação na
  API). Se der certo, a API encerra as sessões. O painel limpa a sessão local e volta para `/acesso`, que mostra
  "Senha alterada. Entre novamente com a nova senha." Senha atual errada mostra o erro dentro da janela.
- **Sair de todos os dispositivos:** chama `/api/acesso/sair` e volta para `/acesso` com "Sessões encerradas em
  todos os dispositivos."
- O recado vai pela chave `meio-aviso-acesso` do `sessionStorage`. O `pagina.js` de `/acesso` exibe e apaga.
- **Ajuda desta tela:** dentro da janela, mostra o manual `minha-conta`, que já existia. A janela informa o manual em
  `data-tela-ajuda`. Antes, o `ajuda-painel.js` sempre mostrava o manual da área aberta atrás.

## 5. Acessibilidade

- O avatar é um `<button>` com `aria-haspopup="dialog"`. O `aria-label` e o `title` dizem "Minha conta: <nome>". As
  iniciais têm `aria-hidden`.
- A área de toque tem 40 px na barra e 44 px nos botões e campos. O foco aparece com contorno visível.
- O campo de usuário fica oculto com `autocomplete="username"`, para o gerenciador de senhas associar a troca à conta.
- No celular, abrir "Minha conta" pelo menu lateral fecha o menu. Ao fechar a janela, o foco volta para o botão do
  menu.

## 6. Bugs encontrados e corrigidos nos testes

1. **Menu do celular não abria até 768 px (já existia antes).** O Gentelella tira `.sidebar` da tela com
   `transform: translate(-100%)` e só traz de volta com `.open`. O Meio usa `.aberto`, então só o fundo escuro aparecia.
   Correção: `.meio-menu.sidebar.aberto { transform: none; }` em `meio.css`.
2. **A janela mostrava a ajuda da área de trás**, como "Minha empresa". Correção: `data-tela-ajuda` (seção 4).
3. **"Ver assinatura" devolvia o foco ao avatar** em vez do título da área Conta, porque o `close` do `<dialog>` chega
   depois de `fechar()`. Correção: a navegação roda no evento `close`.
4. O botão "Sair de todos os dispositivos" quebrava em duas linhas na coluna estreita. A coluna e o espaçamento foram
   ajustados.

## 7. Testes realizados

- `dotnet format whitespace Meio.slnx --verify-no-changes --no-restore`: sem pendências. Build sem avisos.
- Suíte com MySQL 8.4 descartável: 65 aprovados e 2 falhas que já existiam antes da mudança
  (`DasSimuladoPreservaGuiasEConfirmaSomenteDepoisDaConsulta` e
  `EmiteAvulsaEAgendadaSemDuplicarEExigeConfirmacaoParaNotaRetida`). A mesma suíte, rodada no código anterior, falha
  nos mesmos dois testes.
- Navegador (Chromium com Playwright), com base local descartável e contas fictícias (nunca produção). Titulares
  "Ana Paula de Souza" e "Maria das Graças Oliveira dos Santos Albuquerque", operador "Bruno". Larguras: 1920, 1366,
  820 e 390 px (iPhone 13).
  - Iniciais e rótulo acessível corretos. Sem rolagem horizontal na página nem na janela. Janela centralizada no
    desktop e em tela cheia no celular.
  - Aberturas testadas: avatar, menu lateral (também no celular) e Esc. Foco inicial no botão fechar, com retorno
    correto.
  - Senha curta é barrada pelo navegador. Senha atual errada mostra o erro na janela. Ao reabrir, o formulário vem
    limpo.
  - Troca de senha encerra a sessão, mostra o recado e o login com a nova senha funciona.
  - "Sair de todos os dispositivos" encerra a sessão e mostra o recado.
  - Nenhuma violação de CSP. Os únicos erros de console são o 401 de `/acesso` antes do login (já existia) e o 400
    esperado da senha errada.

## 8. Limitações

- O atalho "Ver assinatura" foi testado com o item Conta liberado à mão no navegador. A mudança efetiva de área
  depende de empresa ativa, que a massa fictícia não tinha.
- Não há edição de nome ou e-mail pelo próprio usuário.
- No Chromium usado nos testes, a mensagem nativa de "mínimo de 12 caracteres" saiu em inglês, porque segue o idioma
  do navegador. Em navegador em português ela sai em português.
