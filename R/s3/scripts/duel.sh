#!/usr/bin/env bash
# A server and two bot clients, three processes, play each other on this machine. All must end with the same HP.
# The replay goes to artifacts/duel.replay. Options: --ticks <limit> --replay <file>
# Fresh machine: run scripts/setup.sh once first.
set -euo pipefail
cd "$(dirname "$0")/.."
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
command -v dotnet >/dev/null || { echo "duel: .NET is missing. Run scripts/setup.sh first."; exit 1; }
dotnet build Tools/Relay.Tools -c Debug --nologo -v quiet -clp:ErrorsOnly
# exec: stopping this script stops the duel, and the three processes end with it.
exec dotnet Tools/Relay.Tools/bin/Debug/net10.0/Relay.Tools.dll duel "$@"
