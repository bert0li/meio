# Manuais do Meio

Nas telas públicas e nos painéis, use **Ajuda desta tela** para ver o passo a passo daquela tarefa. Quando um formulário já está aberto, a ajuda aparece dentro da mesma janela e mantém os dados preenchidos. Nos painéis, **Central de ajuda** reúne os manuais da conta. A busca aceita palavras sem acento e encontra termos dos títulos e dos passos.

## Disponibilidade

| Acesso | Manuais que a Central pode mostrar |
| --- | --- |
| Visitante | Ajuda contextual nas telas públicas. |
| Titular sem empresa ativa | Acesso e solicitação da empresa. A contratação aparece quando a empresa tem checkout disponível. |
| Titular com empresa ativa | Guias das ferramentas da empresa vinculada. As instruções de simulação de NFS-e e DAS e do Trial seguem as mesmas configurações das respectivas telas. |
| Operador | Acesso e rotinas de operação. **Regras** e **Usuários operadores** também aparecem para administradores. |

Guias de testes são identificados como **Somente para teste**. O servidor seleciona os manuais com base no papel, na empresa e na configuração do ambiente. As rotas internas verificam a sessão e os termos vigentes. A ajuda pública não disponibiliza guias internos.

## Atualizar um manual

1. Consulte o [catálogo versionado](../src/backend/Meio.Api/Ajuda/Manuais.json) e encontre o manual pela chave estável `id`.
2. Revise a tela antes de editar os passos. Use os rótulos que aparecem ao usuário, inclua um exemplo fictício e descreva o resultado esperado.
3. Em uma tela nova, use a mesma chave de tela adotada na navegação. Cadastre o guia na audiência correta. Para uma ação exclusiva de teste, vincule a audiência à mesma condição usada pela tela.
4. Confira a ajuda contextual e a Central. Verifique também a busca, os acessos diretos à API com e sem permissão e, para testes exclusivos, o comportamento com a opção desabilitada. [Plano e roteiro de verificação](planejamento-manuais.md)

Os manuais são texto estruturado do próprio projeto. Os componentes compartilhados de leitura usam a folha de estilos local do Meio e os cartões do painel.

## Verificação

- No Chrome, a ajuda de recuperação abriu antes do login. Em 390 × 844, o guia público de cadastro pôde ser aberto pelo teclado e o manual de chamados do operador foi encontrado e aberto pela Central.
- Como titular, a tecla Esc fechou a ajuda de Minha empresa e devolveu o foco ao botão. A busca da Central encontrou o passo a passo do DAS. A ajuda dentro do formulário de Tomadores preservou o nome digitado.
- O catálogo autenticado mostrou os exemplos fiscais com as simulações habilitadas e retirou esses exemplos em outra instância, com as simulações desabilitadas. Os testes de integração verificam o acesso do visitante, o vínculo e a ativação da empresa, e a ausência de guias administrativos para o operador comum.
