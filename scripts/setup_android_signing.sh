#!/usr/bin/env bash
# One-time owner-side setup. Never commit the keystore or password.
set -euo pipefail
umask 077
repo="${1:-dikadwi1005-ai/formula-team-manager}"
backup="${2:-$HOME/.gridforge-signing}"
test ! -e "$backup" || { echo "Signing directory already exists; refuse to rotate existing certificate."; exit 1; }
gh auth status
if gh secret list --repo "$repo" | grep -q '^GRIDFORGE_SIGNING_'; then
  echo "Signing secrets already exist; refuse to rotate."; exit 1
fi
mkdir -m 700 "$backup"
openssl rand -hex 24 > "$backup/password.txt"
keytool -genkeypair -storetype PKCS12 -keystore "$backup/gridforge.keystore" -alias gridforge -keyalg RSA -keysize 3072 -validity 10000 -dname "CN=Gridforge Pitwall Release" -storepass:file "$backup/password.txt" -keypass:file "$backup/password.txt"
base64 -w0 "$backup/gridforge.keystore" | gh secret set GRIDFORGE_SIGNING_B64 --repo "$repo"
tr -d "\r\n" < "$backup/password.txt" | gh secret set GRIDFORGE_SIGNING_PASS --repo "$repo"
echo "Configured. Keep a secure offline backup of $backup; losing the key prevents in-place updates."
