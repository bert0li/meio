# Homologação de NFS-e na SEFIN Nacional

O comando `homologar-nfse` executa a primeira etapa do plano. Ele assina e valida uma DPS 1.02 preparada para um MEI de referência, permite enviá-la à Produção Restrita e confere se a mesma nota é recuperada pelo identificador da DPS e pela chave de acesso. O comando roda fora da API web e não precisa subir o MySQL para essa prova. [Plano de emissão de NFS-e](planejamento-emissao-nfse.md)

## Preparação

1. Providencie o e-CNPJ do Meio em arquivo PFX com chave privada. O MEI de referência deve conceder ao Meio a procuração eletrônica específica da NFS-e no Portal de Serviços da Receita Federal. A procuração precisa estar vigente. [Perguntas frequentes da NFS-e, seção 17.7](https://www.gov.br/nfse/pt-br/perguntas-frequentes/teste-do-perguntas)
2. Baixe o pacote oficial **Esquemas XSD Produção Restrita 20261208** e extraia os arquivos da pasta `1.02`. Use a pasta que contém `DPS_v1.02.xsd` e os esquemas que ele inclui. [Documentação oficial de homologação](https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/producao-restrita)
3. Prepare com a contabilidade uma DPS sem assinatura, com `tpAmb=2`, versão `1.02`, CNPJ do MEI no grupo `prest` e tomador com CNPJ. Confira o município de emissão, o município da prestação, a data da prestação, o código de serviço e os campos fiscais do caso escolhido. Reserve série e número próprios para a prova. Guarde a DPS e os resultados em uma pasta privada e mantenha a mesma pasta em todas as tentativas e consultas.

No Mac ou Linux, a pasta local de trabalho pode ser preparada com `mkdir -m 700 .nfse-homologacao`. Git ignora essa pasta. O PFX e sua senha devem permanecer fora do repositório.

| Configuração | Valor |
| --- | --- |
| `Nfse__Homologacao__Certificado` | Caminho absoluto do PFX do Meio. |
| `Nfse__Homologacao__SenhaCertificado` | Senha fornecida pelo armazenamento de segredos local. |
| `Nfse__Homologacao__CnpjEmitente` | CNPJ do MEI de referência, sem máscara. |
| `Nfse__Homologacao__PastaEsquemas` | Caminho da pasta dos XSD extraídos. |
| `Nfse__Homologacao__PastaSaida` | Caminho de uma pasta privada existente, usada para o XML autorizado e o registro local de tentativa. |
| `Nfse__Homologacao__Endereco` | Opcional. Base HTTPS da API no host oficial de Produção Restrita, com barra no final. O padrão usa a base indicada pelo caminho do índice oficial, cuja rota de dados deve ser confirmada no primeiro teste autenticado. |

Use variáveis de ambiente ou User Secrets em Development. Em User Secrets, escreva chaves com `:` no lugar de `__`. Evite passar senhas em argumentos do terminal e evite publicar o XML ou o identificador da DPS em chamados, commits e logs.

## Executar a prova

A partir da raiz do projeto:

```sh
dotnet run --project src/backend/Meio.Api --no-launch-profile -- \
  homologar-nfse validar .nfse-homologacao/dps.xml

dotnet run --project src/backend/Meio.Api --no-launch-profile -- \
  homologar-nfse emitir .nfse-homologacao/dps.xml

dotnet run --project src/backend/Meio.Api --no-launch-profile -- \
  homologar-nfse conciliar IDENTIFICADOR_DA_DPS
```

Com User Secrets, defina `DOTNET_ENVIRONMENT=Development` para o comando. `validar` fica local. `emitir` registra a tentativa no disco antes do POST e consulta a nota autorizada pelo identificador original e pela chave devolvida. Para uma resposta ambígua, use `conciliar` com o mesmo identificador. O bloqueio de repetição depende da pasta privada de saída permanecer a mesma. Preserve o registro e investigue a SEFIN antes de decidir qualquer nova transmissão.

Para aceitar a primeira etapa, registre o resultado de uma autorização em Produção Restrita e confirme que as duas consultas devolvem a mesma chave. Use outra DPS, com identificador reservado para o cenário negativo, para confirmar a rejeição quando faltar procuração. Mantenha os dados da evidência em local privado e registre apenas o resultado e os códigos oficiais no acompanhamento. [Endereços oficiais da SEFIN](https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/apis-prod-restrita-e-producao)

## Situação

A prova local usou uma DPS de teste, um certificado temporário e os XSD oficiais 1.02. Também confirmou o bloqueio de uma DPS marcada como produção. O índice público respondeu HTTP 403 na consulta sem certificado de cliente. A prova autenticada depende do e-CNPJ do Meio, de uma procuração vigente e da DPS preparada para o MEI de referência. As etapas seguintes do plano ligam a integração à tela T2 e à fila de emissão avulsa e mensal.
