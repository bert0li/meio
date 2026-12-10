# Primeira entrega do frontend do Meio

Entregar uma aplicação web responsiva para prestadores de serviço MEI. A equipe vai usar dados fictícios para testar o mesmo fluxo de cadastro, revisão e ativação previsto para produção, pelo navegador de um computador ou celular.

## Página pública e acesso

- Usar a identidade visual do Meio, com uma apresentação breve para o público MEI, os recursos disponíveis nesta etapa e um cartão para o plano mensal. Mostrar inicialmente **R$ 39,90 por mês** como valor ilustrativo, configurável no servidor. O valor definitivo será definido depois.
- Usar a estrutura geral de uma página comercial como referência, com apresentação, benefícios, plano e acesso. A URL do Sav+ foi informada como referência visual, mas a página inicial não abriu na consulta. A proposta usa texto, imagens e identidade próprios do Meio. [Sav+](https://savmais.com.br/)
- Colocar o botão **Entrar o sistema** em destaque e direcioná-lo a `/acesso`, com opções de entrar, criar conta e recuperar senha. Reaproveitar confirmação por e-mail, termos e sessão JWT. [Autenticação do Meio](autenticacao-meio-operacao.md)

## Jornada do titular e do operador

1. **Conta.** O titular cria a conta, confirma o e-mail e aceita os termos vigentes.
2. **Solicitação.** O titular informa os dados da empresa e da triagem dentro do Meio. O painel mostra a situação da solicitação.
3. **Análise.** O operador revisa a solicitação no painel de operação e registra a referência da verificação de titularidade. A proposta de estados é **em análise**, **ajuste solicitado**, **aprovada** e **recusada**, com motivo quando o titular precisar corrigir dados ou receber orientação. A aprovação cria a empresa e o vínculo do titular. A verificação é manual nesta etapa. A API já tem triagem e criação por operador, mas precisa ligar a solicitação a essas operações. [Rotas MEI](../src/backend/Meio.Api/Rotas/Mei/RotasMei.cs)
4. **Ativação.** Após aprovar a empresa, o operador pode emitir um convite gratuito para o titular aceitar. Na modalidade paga, o titular contrata o plano mensal no checkout hospedado do Asaas. O teste usa o Sandbox e cartão fictício. O backend libera o acesso após confirmar o pagamento associado à empresa. O retorno do checkout mostra o estado registrado no Meio. [Asaas Sandbox](https://docs.asaas.com/docs/sandbox) · [Checkout recorrente](https://docs.asaas.com/docs/checkout-com-assinatura-recorrente)
5. **Cadastros básicos.** Com o acesso ativo, o titular pode cadastrar, consultar e editar tomadores com CNPJ e serviços da empresa. A API já oferece criação e consulta. A primeira entrega acrescenta atualização, validação e auditoria, com o mesmo controle de acesso por empresa. [Rotas MEI](../src/backend/Meio.Api/Rotas/Mei/RotasMei.cs)

A ativação após a aprovação da empresa altera a ordem da jornada atual no documento de regras. A documentação de regras foi atualizada após a aprovação do plano. [Regras de negócio](regras-de-negocio.md)

## Proposta técnica

- Servir a página pública, os painéis em Gentelella e a API na mesma origem. Manter a recomendação de Razor Pages para a página pública e os layouts. Usuários autenticados carregam dados e enviam formulários pelo JavaScript usando o JWT existente no cabeçalho `Authorization`. A API aplica vínculo, papel de operador e situação de acesso a cada operação protegida. [Planejamento web](planejamento-frontend-web.md) · [Autenticação do Meio](autenticacao-meio-operacao.md)
- Usar os componentes necessários do Gentelella v4 para menus, formulários, tabelas e indicadores de situação. No celular, o menu é recolhível, os formulários usam uma coluna e as ações principais ficam visíveis. A raiz `/` passa a servir a página pública. A documentação da API continua em `/swagger` no desenvolvimento. [Gentelella](https://github.com/colorlibhq/gentelella)
- Criar o checkout no backend a partir do plano configurado. Associar checkout, assinatura e cobrança à empresa. Validar as notificações do Asaas e tratar entregas repetidas ou fora de ordem. O status exibido ao titular vem do backend. O cartão é informado na página do Asaas. [Checkout recorrente do Asaas](https://docs.asaas.com/docs/checkout-com-assinatura-recorrente)
- Hospedar a homologação de pagamentos em ambiente que receba notificações HTTPS do Sandbox, com chaves separadas dos dados e das credenciais de produção. [Asaas Sandbox](https://docs.asaas.com/docs/sandbox)

## Sequência e critérios de aceite

| Etapa | Entrega | Como verificar |
| --- | --- | --- |
| 1. Página pública e acesso | Página inicial responsiva e telas de entrada com a identidade do Meio. | Abrir no computador e no celular, seguir o botão de entrada, criar conta, confirmar e-mail, aceitar os termos e entrar novamente. |
| 2. Solicitação e análise | Formulário e acompanhamento do titular. Lista de solicitações e ações de análise para o operador. | Enviar uma solicitação fictícia, solicitar ajuste, reenviar e aprovar. Conferir o vínculo e a referência da verificação. Um titular não consegue acessar solicitações de outra conta. |
| 3. Ativação | Convite gratuito e plano mensal no Sandbox. | Ativar uma empresa pelo convite e outra pelo pagamento confirmado. Verificar que o acesso permanece bloqueado com pagamento pendente ou cancelado e que uma notificação repetida não duplica a ativação. |
| 4. Cadastros básicos | Listagem, detalhe, inclusão e edição de tomadores CNPJ e serviços. | Criar, editar, recarregar e conferir os dados salvos nas duas modalidades. Verificar mensagens de validação e tentativas de acesso a dados de outra empresa. |

## Fora desta entrega

Geração de DAS e emissão de NFS-e ficam para o fim da implementação. A primeira entrega também adia inativação de tomadores e serviços, integrações fiscais, Pix Automático e a política operacional de atraso e suspensão da assinatura.
