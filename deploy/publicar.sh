#!/usr/bin/env bash
set -euo pipefail
umask 077

cd "$(dirname "$0")/.."

confirmar_recuperacao=false
if [[ ${1:-} == --confirmar-recuperacao ]]; then
    confirmar_recuperacao=true
    shift
fi
if [[ $# != 0 ]]; then
    echo "Uso: deploy/publicar.sh [--confirmar-recuperacao]" >&2
    exit 2
fi

export MEIO_AMBIENTE=${MEIO_AMBIENTE:-producao}
if [[ ! $MEIO_AMBIENTE =~ ^[a-z0-9_-]+$ ]]; then
    echo "Nome de ambiente inválido." >&2
    exit 2
fi

if [[ -n $(git status --porcelain) ]]; then
    echo "Use um checkout limpo da revisão a publicar." >&2
    exit 2
fi
export MEIO_REVISAO
MEIO_REVISAO=$(git rev-parse HEAD)
export MEIO_MIGRACOES_APROVADAS=${MEIO_MIGRACOES_APROVADAS:-}
export MEIO_MANUTENCAO_ATIVA=""

diretorio=.estado-publicacao
mkdir -p "$diretorio"
trava="$diretorio/$MEIO_AMBIENTE.lock"
if ! mkdir "$trava" 2>/dev/null; then
    echo "Já existe uma publicação neste ambiente ou uma trava que precisa ser verificada." >&2
    exit 1
fi
trap 'rmdir "$trava"' EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

estado="$diretorio/$MEIO_AMBIENTE.pendente"
if [[ -e $estado && $confirmar_recuperacao != true ]]; then
    echo "A publicação anterior foi interrompida. Verifique banco e logs antes de confirmar a recuperação." >&2
    exit 1
fi

arquivo_log="$diretorio/$MEIO_AMBIENTE.log"
exec > >(tee -a "$arquivo_log") 2>&1
echo "Publicando $MEIO_REVISAO@$MEIO_AMBIENTE."

docker compose up -d --no-recreate --wait --wait-timeout 90 mysql
docker compose build api

situacao=0
docker compose run --rm -T --no-deps migrador --conferir-migracoes || situacao=$?
if [[ $situacao != 0 && $situacao != 4 ]]; then
    exit "$situacao"
fi

identidade="$MEIO_REVISAO@$MEIO_AMBIENTE"
if [[ $situacao == 4 && ${MEIO_JANELA_AUTORIZADA:-} != "$identidade" ]]; then
    echo "Para executar, autorize a janela e confira o ponto de recuperação de $identidade." >&2
    exit 4
fi

# O usuário dedicado do migrador já existe no Compose anterior. A API recebe uma identidade nova.
senha_api=$(docker compose config --environment | sed -n 's/^MEIO_DB_API_PASSWORD=//p')
if [[ ! $senha_api =~ ^[0-9a-fA-F]{32,}$ ]]; then
    echo "Defina MEIO_DB_API_PASSWORD com pelo menos 32 caracteres hexadecimais." >&2
    exit 1
fi
printf '%s\n' "$senha_api" | docker compose exec -T mysql sh -eu -c '
    IFS= read -r senha_api
    export MYSQL_PWD="$MYSQL_ROOT_PASSWORD"
    mysql --user=root <<SQL
CREATE USER IF NOT EXISTS "meio_api"@"%" IDENTIFIED BY "$senha_api";
GRANT SELECT, INSERT, UPDATE, DELETE ON meio.* TO "meio_api"@"%";
SQL
    MYSQL_PWD="$senha_api" mysql --protocol=TCP --host=127.0.0.1 --user=meio_api meio -e "SELECT 1" >/dev/null
'
unset senha_api

printf '%s\n' "$identidade" > "$estado"
if [[ $situacao == 4 ]]; then
    docker compose stop api
    export MEIO_MANUTENCAO_ATIVA="$identidade"
fi
docker compose run --rm -T --no-deps migrador --aplicar-migracoes
docker compose up -d --no-deps --no-build api

endereco=$(docker compose port api 8080)
for tentativa in {1..30}; do
    if curl --fail --silent --max-time 3 "http://$endereco/health/ready" >/dev/null; then
        rm -- "$estado"
        echo "Publicação concluída. API pronta em $identidade."
        exit 0
    fi
    sleep 2
done

echo "A API não ficou pronta. Consulte os logs antes de continuar." >&2
docker compose stop api
exit 1
