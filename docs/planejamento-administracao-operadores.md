# Administração de operadores do Meio

O Meio deve criar um único administrador na inicialização e oferecer a ele uma tela para administrar as demais contas de operador. Isso permite manter a equipe de operação pelo painel.

## Escopo

- Substituir a criação automática de duas contas pela criação de uma nova conta de operador administrador, com `ehAdm = 1`. A criação de novos operadores e administradores passa pela tela.
- Gravar em `Usuario` se o operador é administrador, com a coluna MySQL `ehAdm` do tipo `BIT(1)`.
- Permitir listar, incluir, editar e inativar operadores na área de operação. O formulário terá a opção **Administrador?**.
- Permitir editar o nome e a permissão de administrador. O e-mail de login permanece fixo após a criação da conta.
- Exigir que o usuário seja um operador administrador ativo para visualizar e usar **Usuários operadores** e **Regras**.

## Situação atual

O painel já tem a seção **Usuários internos**, que lista operadores, e a API usa a configuração `Operacao:Administradores` para controlar o acesso à lista e à tela **Regras**. A proposta é reaproveitar a seção para a gestão de operadores, com autorização verificada pela API a partir do perfil atual. [Painel da operação](../src/backend/Meio.Api/Rotas/Mei/RotasPainelMei.cs)

## Permissões do painel

A nova permissão exige operador ativo com `EhAdm = true`, e-mail confirmado e aceite dos termos vigentes. A API e a navegação do painel usarão essa permissão para **Usuários operadores** e **Regras**. A configuração `Operacao:Administradores` deixa de conceder acesso a essas áreas. A edição da opção **Administrador?** será refletida na próxima requisição.

## Transição das contas existentes

A conta criada automaticamente pela API será a primeira com o novo papel de administração. A proposta é usar um e-mail novo na configuração, preservar as contas operadoras já cadastradas e iniciar a nova coluna em `0` para elas. Depois de ativado, o administrador inicial poderá cadastrar outros operadores e conceder a permissão administrativa pela tela.

## Continuidade do acesso

Só é possível inativar um administrador ou retirar sua permissão quando existe outro administrador ativo com acesso confirmado. Uma conta que ainda aguarda ativação não conta como substituta. A API aplica essa regra dentro da operação de escrita e impede que duas alterações simultâneas deixem a tela sem administrador.

## Primeiro acesso

Operadores cadastrados pela tela, administradores ou não, recebem um link para confirmar o e-mail e definir a senha. Em desenvolvimento, o link chega no Mailpit. O fluxo existente de **Reenviar confirmação** atende contas que ainda aguardam ativação. A senha inicial de desenvolvimento da configuração continua reservada ao administrador criado pela API. Em produção, o administrador inicial também recebe um link de ativação.

## Implementação proposta

1. **Migrar o perfil e a inicialização.** Adicionar a propriedade booleana `EhAdm` e mapear a coluna `ehAdm` como `BIT(1) NOT NULL DEFAULT 0`. Configurar uma conta inicial com e-mail novo e migrar as instruções de configuração que hoje indicam duas contas. Preservar as contas existentes e a opção explícita de habilitação. Após as migrações, criar a conta inicial como operador administrador apenas se estiver ausente. Registrar conflitos de e-mail sem alterar a conta existente. Reinícios preservam quaisquer alterações de senha, permissão e inativação feitas depois da criação.
2. **Unificar a autorização.** Verificar o papel de operador, `EhAdm`, a situação da conta, a confirmação de acesso e os termos vigentes no servidor. Aplicar a mesma política aos endpoints de **Usuários operadores** e **Regras** e refletir a permissão no menu. Substituir o uso de `Operacao:Administradores` nessas duas áreas.
3. **Evoluir a tela de operadores.** Reaproveitar a seção, a paginação e os componentes do painel. Listar operadores com nome, e-mail, indicação de administrador e situação, incluindo os inativos e os que aguardam ativação. No cadastro, solicitar nome, e-mail e **Administrador?**. Na edição, permitir apenas nome e **Administrador?**. Reutilizar o envio e o reenvio existentes para o primeiro acesso.
4. **Inativar e proteger o acesso.** Gravar a inativação com `DesativadoEm`, revogar sessões da conta e preservar o histórico. Aplicar a proteção do último administrador no banco em uma operação atômica. Registrar quem criou, editou, alterou a permissão ou inativou uma conta, sem gravar credenciais.

## Como verificar

| Cenário | Resultado esperado |
| --- | --- |
| Inicialização habilitada em banco vazio | Um operador administrador é criado. Reiniciar a API não cria um segundo operador nem restaura uma permissão retirada. |
| Atualização de banco com operadores existentes | As contas são preservadas e o novo papel é concedido à conta criada pela API. |
| Operador comum ou conta inativa | O acesso administrativo é bloqueado, inclusive ao chamar a API diretamente. |
| Operador incluído pela tela | Recebe o link, define a senha e ganha os acessos correspondentes à opção **Administrador?**. |
| Alteração de nome e administrador | O e-mail permanece fixo. As permissões novas são aplicadas na próxima requisição. |
| Inativação ou retirada da permissão do último administrador | A API bloqueia a ação, inclusive quando duas alterações concorrentes poderiam deixar a equipe sem administração. Um substituto pendente não libera a operação. |
| Inativação permitida | A conta permanece no histórico e as sessões abertas deixam de funcionar. |

Verificar a migração e as regras em MySQL descartável. No Chrome, conferir cadastro, ativação pelo Mailpit, edição e inativação com uma conta de administrador e outra de operador comum.
