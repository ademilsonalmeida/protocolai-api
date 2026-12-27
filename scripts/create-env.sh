#!/usr/bin/env bash
# Cria o .env local com segredos aleatórios. Nunca sobrescreve um arquivo existente.
set -euo pipefail
cd "$(dirname "$0")/.."

if [[ -e .env ]]; then
  echo ".env já existe; nada foi alterado."
  exit 0
fi

umask 077
sed -e "s/^POSTGRES_PASSWORD=$/POSTGRES_PASSWORD=$(openssl rand -hex 24)/" \
    -e "s/^JWT_SIGNING_KEY=$/JWT_SIGNING_KEY=$(openssl rand -hex 32)/" \
    .env.example > .env
echo ".env criado."
