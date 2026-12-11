# Separação entre os painéis de operador e titular

Após entrar no Meio, o operador deve ir à área de operação para administrar as empresas dos clientes. **Minha empresa** e a solicitação de cadastro de empresa pertencem ao titular.

## Origem do problema

O botão **Abrir painel** apontava sempre para `/painel`. O código dessa página carregava as funções do titular para qualquer conta autenticada e acrescentava um atalho para a operação quando a conta é de operador. O menu de operação também oferecia um link de volta para a área do titular. [Página de acesso](../src/backend/Meio.Api/Rotas/Acesso/RotasAcesso.cs) · [Menu dos painéis](../src/frontend/Meio.Web/Pages/Shared/_Painel.cshtml)

## Correção aprovada

1. Usar o perfil confirmado em `/api/acesso/conta` para definir o destino de **Abrir painel**. Operador vai para `/operacao` e titular vai para `/painel`.
2. Se o operador abrir `/painel` diretamente, redirecionar para `/operacao` antes de mostrar o formulário ou consultar a empresa. Titular que abrir `/operacao` volta ao próprio painel. Remover os atalhos entre os dois menus.
3. Aplicar uma política de titular nas rotas de solicitação, cadastro, ativação e demais funções exclusivas da própria empresa. A API responde com acesso negado se um operador chamar essas rotas diretamente. Preservar as ações da equipe em `/api/operacao/mei`, a permissão de **Regras** e **Usuários operadores** e a verificação de vínculo com a empresa para o titular. No cadastro verificado pela operação, aceitar como titular apenas uma conta com perfil de titular.

## Como verificar

| Cenário | Resultado esperado |
| --- | --- |
| Login com operador comum ou administrador | **Abrir painel** leva para a operação e **Minha empresa** fica fora do menu e da busca. |
| Operador abre `/painel` por um favorito | O navegador abre a operação sem carregar a solicitação da própria empresa. |
| Operador tenta consultar ou enviar uma solicitação como titular via API | A API responde com `403`. A fila de solicitações continua acessível na operação. |
| Operador tenta indicar uma conta de operador como titular em um cadastro verificado | A API recusa o vínculo. O cadastro verificado de clientes continua disponível. |
| Login com titular | **Minha empresa** continua disponível e a operação permanece restrita. |
| Sessão expirada ou termos pendentes | O usuário retorna ao fluxo de acesso para recuperar a sessão ou concluir o aceite. |

