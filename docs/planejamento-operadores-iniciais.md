# Criação automática dos operadores iniciais

> Este plano foi substituído pela [administração de operadores com um administrador inicial](operadores-iniciais.md).

O Meio deve disponibilizar duas contas de operador na inicialização da API para que a equipe possa usar o painel de operação sem cadastrar um titular e alterar seu perfil diretamente no MySQL.

## Escopo

- Verificar as duas contas ao iniciar a API e criar as que estiverem faltando.
- Manter as contas já configuradas em reinicializações.
- Executar a criação automática em desenvolvimento e em produção, mediante habilitação explícita e configuração própria de cada ambiente. A opção fica desligada por padrão.

## Primeiro acesso em desenvolvimento

As duas contas de teste ficam prontas para login com uma senha inicial padrão. O operador pode alterá-la posteriormente pela opção de troca de senha do Meio. A próxima inicialização preserva a senha em uso.

A proposta técnica é ler a senha inicial dos User Secrets e aplicar a validação de senha do Meio. A rotina confirma os e-mails fictícios durante a criação exclusivamente em desenvolvimento. O aceite dos termos de desenvolvimento continua disponível no primeiro acesso ao painel.

## Primeiro acesso em produção

O Meio cria as duas contas de operador e envia um link de ativação individual para cada e-mail configurado. Cada operador confirma seu endereço e escolhe a própria senha. A conta aguarda a ativação antes de permitir login. O aceite dos termos continua fazendo parte do primeiro acesso ao painel.

A proposta técnica é usar um link com prazo de validade e uso único, consumido na confirmação do formulário. A implantação informa nome e e-mail de cada operador.

**Reenvio solicitado pelo operador.** Se o primeiro envio falhar, o Meio registra a falha e mantém a conta pendente. Se a mensagem não chegar ou o link expirar, o operador usa **Reenviar confirmação** na tela de acesso. O Meio envia um novo link de ativação para aquela conta pendente. Reiniciar a API não dispara novos e-mails para uma conta já criada.

## Contas existentes

Se um e-mail de operador já estiver em uso por um titular, a API preserva a conta e as permissões do titular, registra o conflito e continua o provisionamento da outra conta. Uma conta de operador existente preserva sua senha. A proposta é tratar uma conta desativada como conflito que exige revisão operacional.

## Proposta de implementação

1. **Configurar a inicialização.** Ler a habilitação explícita e dois e-mails distintos em cada ambiente. Executar o serviço de inicialização quando o banco estiver atualizado. Em desenvolvimento, ele roda depois das migrações locais. Em produção, o deploy aplica as migrações antes de subir a API.
2. **Criar conta e perfil juntos.** Reaproveitar a infraestrutura de identidade e gravar o perfil com papel de operador na mesma operação. Usar a unicidade do e-mail normalizado no banco e reconsultar em caso de corrida entre duas instâncias. Só a instância que efetivamente criou a conta tenta o primeiro envio. Se uma conta estiver em conflito, tratar a outra separadamente. Preservar contas existentes, inclusive operadores desativados.
3. **Ativar a conta de produção.** Criar a conta pendente e enviar o e-mail após confirmar a gravação. Validar o link e gravar a senha e a confirmação do e-mail juntas, no envio do formulário. Reutilizar a proteção de tokens, o limite do reenvio e a resposta pública genérica da tela atual. Registrar falhas de envio em log protegido, sem gravar senhas nem links de ativação.
4. **Atualizar o guia de operação.** Documentar a configuração local nos User Secrets, a configuração própria da VPS e o teste de primeiro acesso no Chrome. Indicar como reconhecer um conflito e como solicitar o reenvio.

## Critérios de aceite

| Cenário | Resultado esperado |
| --- | --- |
| API sem habilitação explícita | Nenhuma conta é criada. |
| Desenvolvimento com banco vazio | Dois operadores conseguem entrar com a senha configurada, sem confirmação manual pelo Mailpit. |
| Operador alterou a senha | A nova senha funciona depois de reiniciar a API. |
| Produção com dois nomes e e-mails configurados | Duas contas pendentes recebem a tentativa inicial de envio. Cada operador define a senha pelo próprio link e depois entra e aceita os termos. |
| Link expirado, usado ou envio inicial indisponível | Um link inválido fica bloqueado. **Reenviar confirmação** recupera a ativação da conta pendente. Reiniciar a API preserva o estado da conta e evita reenvios. |
| E-mail ocupado por titular ou conta desativada | A conta existente e suas permissões são preservadas. O conflito é registrado e o outro operador pode ser criado. |
| Reinicializações e instâncias concorrentes | Existe um único perfil de operador para cada e-mail provisionado. Apenas a criação efetiva dispara o e-mail inicial. |

Os cenários serão verificados com testes de integração em MySQL descartável. O SMTP será simulado para validar o fluxo de produção, as falhas de entrega e o reenvio.

## Contexto e operação

O provisionamento substitui a atribuição manual do papel pelo banco para as contas iniciais. Ele reutiliza a criação conjunta da identidade e do perfil. [Configuração dos operadores iniciais](operadores-iniciais.md)

O acesso de operador exige confirmação do e-mail e aceite dos termos vigentes. A aplicação controla a permissão administrativa separadamente. O fluxo proposto reaproveita as validações e a gravação conjunta da identidade e do perfil. [Guia de autenticação](autenticacao-meio-operacao.md)
