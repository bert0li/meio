# Primeira entrega web do Meio

A página pública abre em `/`, a entrada em `/acesso`, o painel do titular em `/painel` e o painel do operador em `/operacao`. As páginas funcionam no navegador de desktop e celular. O Swagger continua em `/swagger` no HTTPS local de desenvolvimento.

## Teste no Mac

Abra a pasta raiz do repositório no VS Code, com a extensão C# instalada, e pressione **F5**. A configuração **Meio Desenvolvimento** compila a API e usa o perfil local definido no projeto. As mensagens da aplicação aparecem no terminal integrado.

1. Inicie o MySQL local, confirme a conexão no User Secrets e rode `dotnet run --project src/backend/Meio.Api --launch-profile "Meio Desenvolvimento"`. Esse perfil aplica as migrações automaticamente.
2. Configure o SMTP de desenvolvimento. Abra `https://localhost:5080` e use **Entrar o sistema**. Crie uma conta de titular e outra para o operador, confirme os e-mails e aceite os termos. [Guia de autenticação](autenticacao-meio-operacao.md#smtp-de-desenvolvimento)
3. Em uma **base descartável**, use uma sessão administrativa do MySQL para conceder o papel de operador à conta de teste. Substitua o e-mail antes de executar e confirme que a alteração afetou somente essa conta.

   ```sql
   UPDATE usuarios
   SET OperadorMei = 1
   WHERE Email = 'operador@example.test'
     AND EmailConfirmadoEm IS NOT NULL
     AND DesativadoEm IS NULL;
   ```

4. Use perfis de navegador separados para titular e operador. Pelo painel do titular, envie os dados fictícios da empresa. Pela operação, solicite um ajuste, corrija pelo titular e depois aprove. A aprovação registra a referência da conferência de titularidade.
5. Emita e aceite um convite para uma empresa de teste. Use outra empresa fictícia para testar a assinatura. Depois da ativação, cadastre, consulte e edite um tomador e um serviço. O CNPJ identifica o tomador e permanece fixo na edição.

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

A interface aplica a direção A do estudo de identidade do Meio, com marinho, Azul Meio, Céu e Névoa, fontes locais Manrope e Inter e o selo de confirmação. A página inicial tem composição própria. O painel usa a folha de estilos do Gentelella 4.0.1, servida localmente com sua licença MIT, sem o código de demonstração. [Gentelella](https://github.com/colorlibhq/gentelella)

Geração de DAS e emissão de NFS-e seguem para o fim da implementação. [Plano da primeira entrega](planejamento-frontend-primeira-entrega.md)
