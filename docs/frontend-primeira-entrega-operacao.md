# Primeira entrega web do Meio

A página pública abre em `/`, a entrada em `/acesso`, o painel do titular em `/painel` e o painel do operador em `/operacao`. As páginas funcionam no navegador de desktop e celular. O Swagger continua em `/swagger` no HTTPS local de desenvolvimento.

Depois do aceite dos termos, **Abrir painel** leva cada conta à área do seu perfil. Links diretos para o outro painel são redirecionados. **Minha empresa** é exclusiva do titular. A equipe gerencia empresas pela área de operação e só pode indicar contas de titular no cadastro verificado. A API aplica essa separação também a chamadas diretas. [Separação entre os painéis](planejamento-separacao-paineis.md)

## Teste no Mac

Abra a pasta raiz do repositório no VS Code, com a extensão C# instalada, e pressione **F5**. A configuração **Meio Desenvolvimento** compila a API e usa o perfil local definido no projeto. As mensagens da aplicação aparecem no terminal integrado.

1. Inicie o MySQL local, confirme a conexão no User Secrets e rode `dotnet run --project src/backend/Meio.Api --launch-profile "Meio Desenvolvimento"`. Esse perfil aplica as migrações automaticamente.
2. Configure o SMTP de desenvolvimento. Abra `https://localhost:5080` e use **Entrar o sistema**. Crie uma conta de titular, confirme o e-mail e aceite os termos. [Guia de autenticação](autenticacao-meio-operacao.md#smtp-de-desenvolvimento)
3. Configure os dois [operadores iniciais](operadores-iniciais.md) nos User Secrets e reinicie a API. Se você já criou uma conta comum para o operador, escolha outro e-mail para a conta provisionada.
4. Use perfis de navegador separados para titular e operador. Mantenha aberto o painel do titular que enviou os dados fictícios. Em outro perfil, entre com o operador e abra [Operação](https://localhost:5080/operacao). Em **Solicitações de empresa → Em análise**, localize a empresa pelo CNPJ e clique em **Abrir**. Escolha **Aprovar**, preencha **Referência da verificação de titularidade** com um identificador de teste, como `CONFERENCIA-LOCAL-001`, e clique em **Registrar decisão**. Para testar uma solicitação com pendências, use **Solicitar ajuste**, corrija no painel do titular e retome a análise.
5. Com a solicitação **Aprovada** aberta, clique em **Emitir convite gratuito**. Volte ao [painel do titular](https://localhost:5080/painel), recarregue a página e clique em **Aceitar convite gratuito** na seção **Ativação do acesso**. Confira a mensagem **Acesso ativo** e verifique após recarregar se **Tomadores** e **Serviços** continuam disponíveis.
6. Use outra empresa fictícia para testar a assinatura. Depois da ativação, cadastre, consulte e edite um tomador e um serviço. O CNPJ identifica o tomador e permanece fixo na edição.

### Cadastrar um tomador e um serviço no Chrome

1. Entre como titular da empresa ativa e abra o [painel](https://localhost:5080/painel). Em **Tomadores → Novo tomador**, informe o CNPJ fictício `TESTETOMADOR44` e o nome `Tomador de teste`. O código IBGE, e-mail, telefone, endereço e observação são opcionais. Clique em **Salvar tomador**.
2. Em **Serviços → Novo serviço**, informe o nome `Serviço de teste`, o código de tributação nacional `010101` e o código IBGE `3550308`. Para testar os campos opcionais, use `Serviço fictício para teste` como descrição e `120,00` como valor padrão. Clique em **Salvar serviço**. Os códigos deste exemplo servem para validar o formulário local.
3. Confira a mensagem **Cadastro salvo** e o novo registro na lista após cada ação. Recarregue o painel, volte aos dois menus e use **Consultar ou editar** para verificar os dados salvos.

## Homologação do Asaas

Configure um ambiente de testes com domínio HTTPS acessível ao Asaas. O mesmo domínio serve o painel, a API e o callback do checkout. Use credenciais do Sandbox e dados fictícios.

| Configuração | Uso |
| --- | --- |
| `PlanoMensal__ValorMensal` | Valor do cartão de plano e da cobrança no servidor. Padrão ilustrativo de R$ 39,90. |
| `Asaas__Sandbox` | Mantenha `true` na homologação. |
| `Asaas__ChaveApi` | Chave da conta Asaas Sandbox. |
| `Asaas__TokenWebhook` | Segredo de 32 caracteres ou mais, igual ao definido no webhook cadastrado no Asaas. |
| `Asaas__OrigemRetorno` | Origem pública HTTPS do Meio no ambiente de testes, sem caminho. |

No Asaas, cadastre `https://<dominio-do-meio>/api/integracoes/asaas/eventos` e habilite `CHECKOUT_CREATED`, `CHECKOUT_PAID`, `CHECKOUT_CANCELED`, `CHECKOUT_EXPIRED`, `PAYMENT_CONFIRMED` e `PAYMENT_RECEIVED`. Guarde segredos no User Secrets do ambiente local ou na configuração protegida da VPS.

Após aprovar a segunda empresa, entre como titular, escolha o plano mensal e conclua o pagamento com o cartão fictício indicado pelo Sandbox. O painel retorna com o estado atual e consulta enquanto aguarda confirmação. Se o checkout for cancelado ou expirar, a notificação correspondente permite iniciar outro. Se a criação ficar sem resposta, reconcilie a referência do checkout no Asaas antes de permitir uma nova tentativa. O Meio mantém uma reserva local nesse caso para evitar cobranças duplicadas. [Asaas Sandbox](https://docs.asaas.com/docs/sandbox) · [Eventos de checkout](https://docs.asaas.com/docs/checkout-events)

## Marca e recursos visuais

A interface aplica a direção A do estudo de identidade do Meio, com marinho, Azul Meio, Céu e Névoa, fontes locais Manrope e Inter e o selo de confirmação. A página inicial tem composição própria. O painel usa a folha de estilos do Gentelella (4.2.2 desde 20/12/2026, ver [tema-visual.md](tema-visual.md)), servida localmente com sua licença MIT, sem o código de demonstração. [Gentelella](https://github.com/colorlibhq/gentelella)

Geração de DAS e emissão de NFS-e seguem para o fim da implementação. [Plano da primeira entrega](planejamento-frontend-primeira-entrega.md)
