#!/usr/bin/env bash
# Percorre o fluxo principal por HTTP contra uma API em execução e grava o dossiê gerado.
# Uso: scripts/smoke-test.sh [url-base] [arquivo-pdf]
set -euo pipefail

base="${1:-http://localhost:8080}/api/v1"
dossier="${2:-dossie.pdf}"
workdir="$(mktemp -d)"
trap 'rm -rf "$workdir"' EXIT

call() { curl --silent --show-error --fail-with-body --max-time 20 "$@"; }
post() { call -H "Authorization: Bearer $token" -H 'Content-Type: application/json' -d "$2" "$base/$1"; }

yesterday="$(jq -rn 'now - 86400 | todate')"
email="smoke-$(openssl rand -hex 6)@example.com"
password="$(openssl rand -hex 12)"

echo "1. Cadastro"
token="$(jq -n --arg email "$email" --arg password "$password" '{name: "Consumidor de Teste", $email, $password}' |
  call -H 'Content-Type: application/json' -d @- "$base/users" | jq -er .accessToken)"

echo "2. Reclamação"
complaint="$(post complaints "$(jq -n --arg at "$yesterday" '{
  companyName: "Operadora Exemplo", sector: "FederallyRegulated", category: "UndueCharge",
  subject: "Cobrança em dobro", description: "A fatura foi cobrada duas vezes.", registeredAt: $at}')" | jq -er .id)"

echo "3. Contato"
post "complaints/$complaint/contacts" "$(jq -n --arg at "$yesterday" '{
  channel: "Phone", occurredAt: $at, protocolNumber: "2026000123", notes: "Prometeram estorno."}')" >/dev/null

echo "4. Prova"
printf '%%PDF-1.7\nfatura de teste\n' > "$workdir/fatura.pdf"
evidence="$(call -H "Authorization: Bearer $token" -F "file=@$workdir/fatura.pdf" -F 'description=Fatura' \
  "$base/complaints/$complaint/evidences" | jq -er .id)"
call -H "Authorization: Bearer $token" "$base/complaints/$complaint/evidences/$evidence/content" |
  cmp - "$workdir/fatura.pdf"

echo "5. Prazos"
call -H "Authorization: Bearer $token" "$base/deadlines?withinDays=30" |
  jq -er 'if length > 0 then .[] | "   \(.deadline.kind): \(.deadline.dueAt) (\(.deadline.legalBasis))" else error("agenda vazia") end'

echo "6. Dossiê"
call -H "Authorization: Bearer $token" -o "$dossier" "$base/complaints/$complaint/dossier"
[[ "$(head -c 5 "$dossier")" == "%PDF-" ]]

echo "7. Exclusão da conta"
jq -n --arg password "$password" '{$password}' |
  call -X DELETE -H "Authorization: Bearer $token" -H 'Content-Type: application/json' -d @- "$base/users/me"

echo "Fluxo completo. Dossiê em $dossier"
