#!/usr/bin/env bash
# Starts a debug server for one match on this machine (127.0.0.1) and waits for clients. Ctrl+C stops it.
# Options: --port 47600 --players 2 --ticks <limit> --match 1 --seed 1 --replay artifacts/server.replay
#   --map duel|full  --kit real|practice  --heroes jinwoo,braum,kite (both teams, or six names)  --bots beginner|regular|strong
# A whole match, alone against five bots: scripts/server.sh --map full --bots regular
# Fresh machine: run scripts/setup.sh once first.
set -euo pipefail
cd "$(dirname "$0")/.."
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
command -v dotnet >/dev/null || { echo "server: .NET is missing. Run scripts/setup.sh first."; exit 1; }
dotnet build Server/Relay.Server -c Debug --nologo -v quiet -clp:ErrorsOnly
# exec: this script becomes the server, so stopping one stops the other.
exec dotnet Server/Relay.Server/bin/Debug/net10.0/Relay.Server.dll --replay artifacts/server.replay "$@"
