#!/bin/bash
# Menjalankan API dan Blazor dengan database asli. Password ditanyakan di sini
# dan hanya hidup di memori proses; tidak ditulis ke file mana pun.
set -euo pipefail
cd "$(dirname "$0")"

read -rp "Server MySQL [192.168.64.10]: " host
read -rp "Database [Dbnjalocal]: " database
read -rp "User MySQL [root]: " user
read -rsp "Password: " password; echo
quoted=${password//\'/\'\'}

[ -f src/TokoProBlaze.Blazor/wwwroot/report-designer/designer.js ] || (cd report-designer && bun install && bun run build)
dotnet build src/TokoProBlaze.Api
dotnet build src/TokoProBlaze.Blazor

# DLL dijalankan langsung supaya launchSettings.json tidak menimpa koneksi di bawah.
export ASPNETCORE_ENVIRONMENT=Development
(cd src/TokoProBlaze.Api &&
  TOKOPRO_LEGACY_MYSQL="Server=${host:-192.168.64.10};Port=3306;Database=${database:-Dbnjalocal};User Id=${user:-root};Password='$quoted';SslMode=None;Allow User Variables=True;Convert Zero DateTime=True" \
  ASPNETCORE_URLS=http://localhost:5252 exec dotnet bin/Debug/net10.0/TokoProBlaze.Api.dll) &
api=$!
trap 'kill $api 2>/dev/null' EXIT

echo "Buka http://localhost:5102/perancang/faktur-jual  (Ctrl+C untuk berhenti)"
cd src/TokoProBlaze.Blazor
ASPNETCORE_URLS=http://localhost:5102 dotnet bin/Debug/net10.0/TokoProBlaze.Blazor.dll
