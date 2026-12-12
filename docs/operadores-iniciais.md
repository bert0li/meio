# Administração de operadores

A API pode criar um único administrador durante a inicialização. Depois, quem tem a opção **Administrador?** ativa e aceitou os termos vigentes pode acessar **Usuários operadores** e **Regras**.

## Primeiro administrador no Mac

Execute os comandos na raiz do repositório, no terminal do Mac. Os User Secrets guardam a configuração local do projeto `Meio.Api`. A conta fica no MySQL e é criada quando a API inicia com o provisionamento habilitado.

### Conferir se o administrador está configurado

Este comando mostra o nome, o e-mail e se o provisionamento está habilitado. Para a senha, mostra apenas se a chave está presente.

```zsh
dotnet user-secrets list --project src/backend/Meio.Api |
  awk '/^OperadoresIniciais:(Administrador:(Nome|Email)|Habilitado) = / { print }
       /^OperadoresIniciais:SenhaDesenvolvimento = / { print "Senha inicial configurada" }'
```

Se aparecerem o nome, o e-mail, a senha configurada e `OperadoresIniciais:Habilitado` com valor `True` ou `true`, a configuração local está pronta. Para confirmar que a conta existe no banco, entre no Meio com o e-mail exibido e procure a conta em **Usuários operadores**. Ela deve aparecer como **Ativo**, com **Sim** na coluna **Administrador**.

### Configurar quando faltar

Se a configuração estiver incompleta, preencha apenas as chaves que faltam. Para criar o primeiro administrador, use um e-mail de teste que ainda esteja livre no Meio. Use uma senha de 12 a 128 caracteres, com maiúscula, minúscula, número e símbolo. O prompt do zsh oculta a digitação.

```zsh
dotnet user-secrets set 'OperadoresIniciais:Administrador:Nome' 'Administrador local' --project src/backend/Meio.Api
dotnet user-secrets set 'OperadoresIniciais:Administrador:Email' 'admin-local@meio.test' --project src/backend/Meio.Api
read -rs 'meio_senha_administrador?Senha inicial do administrador: ' &&
  dotnet user-secrets set 'OperadoresIniciais:SenhaDesenvolvimento' "$meio_senha_administrador" --project src/backend/Meio.Api
unset meio_senha_administrador
```

Depois de confirmar as três chaves acima, habilite o provisionamento.

```zsh
dotnet user-secrets set 'OperadoresIniciais:Habilitado' 'true' --project src/backend/Meio.Api
```

Inicie a API com **F5** no perfil **Meio Desenvolvimento**. Após as migrações locais, a API cria a conta com o e-mail confirmado. Entre com o e-mail configurado e a senha inicial, aceite os termos de desenvolvimento e abra o painel. [Acesso ao Meio](https://localhost:5080/acesso)

### Consultar a senha inicial

O comando abaixo exibe apenas a senha inicial, em texto aberto no terminal local.

```zsh
dotnet user-secrets list --project src/backend/Meio.Api |
  sed -n 's/^OperadoresIniciais:SenhaDesenvolvimento = //p'
```

Se a saída estiver vazia, configure a chave de senha conforme o passo anterior. Se a senha já tiver sido alterada no Meio, use a senha atual ou a opção **Esqueci a senha** na tela de acesso. A API usa o segredo apenas para criar a conta e preserva a senha atual nos reinícios.

## Primeiro administrador na VPS

Depois de aplicar as migrações, configure o SMTP, a origem pública HTTPS e a persistência das chaves de Data Protection. [Guia de autenticação e SMTP](autenticacao-meio-operacao.md#publicar-na-vps)

```dotenv
OperadoresIniciais__Administrador__Nome=Nome do administrador
OperadoresIniciais__Administrador__Email=administrador@example.com
OperadoresIniciais__Habilitado=true
```

O administrador recebe por e-mail o link para confirmar o endereço e definir sua senha. Depois da ativação, pode desabilitar o provisionamento na configuração. A conta continua disponível.

### Transição da configuração anterior

Substitua as chaves `OperadoresIniciais:Contas:0` e `Contas:1` pela seção `OperadoresIniciais:Administrador`. A migração preserva as contas existentes e define `ehAdm` como `0` para elas. O acesso antes concedido por `Operacao:Administradores` passa a depender da permissão do perfil. Se o e-mail configurado já estiver em uso, a API preserva a conta existente. Reinícios também preservam senhas, inativações e alterações de permissão.

## Cadastrar e administrar pela tela

1. No painel [Operação](https://localhost:5080/operacao), abra **Usuários operadores** e clique em **Novo operador**.
2. Informe o nome e o e-mail. Marque **Administrador?** quando a pessoa também precisar administrar a equipe e consultar **Regras**.
3. Clique em **Enviar link de ativação**. No desenvolvimento, abra o [smtp4dev](http://localhost:8025). Em produção, o operador recebe o e-mail na própria caixa.
4. Abra **Ative sua conta de operador do Meio**, defina a senha e faça login. O link vale por uma hora. Se expirar ou a mensagem não chegar, use **Reenviar confirmação** na tela de acesso.
5. Em **Usuários operadores**, consulte a conta para editar o nome ou a permissão. O e-mail de login permanece fixo.
6. Use **Inativar operador** para encerrar as sessões e bloquear novos acessos. A conta permanece na lista e no histórico.

A API exige que outro administrador esteja ativo e com o acesso confirmado antes de permitir a inativação ou a retirada da permissão do último administrador confirmado. Alterações de permissão valem na próxima requisição. Criações, edições e inativações geram registros de auditoria.
