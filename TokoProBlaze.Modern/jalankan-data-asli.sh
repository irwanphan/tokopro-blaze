#!/bin/bash
# Menjalankan API dan Blazor dengan database asli. Koneksi dibaca dari ../.env
# (diabaikan git); nilai yang tidak ada di sana ditanyakan.
set -euo pipefail
cd "$(dirname "$0")"

env_file=../.env

# Dibaca sebagai teks, bukan di-source, supaya karakter seperti $ atau spasi di password tetap utuh.
from_env() {
  [ -f "$env_file" ] || return 0
  local value
  value=$(sed -n "s/^[[:space:]]*\(export[[:space:]]\{1,\}\)\{0,1\}$1[[:space:]]*=[[:space:]]*//p" "$env_file" | tail -n 1 | tr -d '\r')
  value="${value%"${value##*[![:space:]]}"}"
  case $value in
    \"*\") value=${value#\"}; value=${value%\"} ;;
    \'*\') value=${value#\'}; value=${value%\'} ;;
  esac
  printf '%s' "$value"
}

host=$(from_env SERVER_ADDRESS)
port=$(from_env SERVER_PORT)
database=$(from_env SERVER_DATABASE)
user=$(from_env SERVER_USER)
password=$(from_env SERVER_PASSWORD)

# Kunci enkripsi password TokoPro (opsional), dipakai menu User & Hak Akses.
# Kunci halaman /setup (pendaftaran database), juga opsional.
for name in TOKOPRO_PASSWD_PASSPHRASE TOKOPRO_PASSWD_SALT TOKOPRO_PASSWD_IV TOKOPRO_SETUP_KEY; do
  value=$(from_env "$name")
  [ -z "$value" ] || export "$name=$value"
done

[ -n "$host" ] || read -rp "Server MySQL: " host
[ -n "$database" ] || read -rp "Database: " database
[ -n "$user" ] || read -rp "User MySQL: " user
if [ -z "$password" ]; then read -rsp "Password: " password; echo; fi
port=${port:-3306}
quoted=${password//\'/\'\'}

echo "Database: $database di $host:$port (user $user)"

[ -f src/TokoProBlaze.Blazor/wwwroot/report-designer/designer.js ] || (cd report-designer && bun install && bun run build)
dotnet build src/TokoProBlaze.Api
dotnet build src/TokoProBlaze.Blazor

# DLL dijalankan langsung supaya launchSettings.json tidak menimpa koneksi di bawah.
export ASPNETCORE_ENVIRONMENT=Development
(cd src/TokoProBlaze.Api &&
  TOKOPRO_LEGACY_MYSQL="Server=$host;Port=$port;Database=$database;User Id=$user;Password='$quoted';SslMode=None;Allow User Variables=True;Convert Zero DateTime=True" \
  ASPNETCORE_URLS=http://localhost:5252 exec dotnet bin/Debug/net10.0/TokoProBlaze.Api.dll) &
api=$!
trap 'kill $api 2>/dev/null' EXIT

echo "Buka http://localhost:5102  (Ctrl+C untuk berhenti)"
cd src/TokoProBlaze.Blazor
ASPNETCORE_URLS=http://localhost:5102 dotnet bin/Debug/net10.0/TokoProBlaze.Blazor.dll
