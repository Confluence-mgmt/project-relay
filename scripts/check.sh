#!/usr/bin/env bash
# The one command that proves the work: project rules, build, tests, release safety.
# Fresh machine: run scripts/setup.sh once first.
set -euo pipefail
cd "$(dirname "$0")/.."
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
command -v dotnet >/dev/null || { echo "check: .NET is missing. Run scripts/setup.sh first."; exit 1; }

# Several agents share one small machine. Full checks take turns, because five at once are slower for
# everyone and make timing tests fail for no reason. "flock -o" keeps the lock out of the programs started
# below: .NET leaves helper processes running, and one that inherited the lock would hold it for ever.
if [ -z "${RELAY_CHECK_TURN:-}" ] && command -v flock >/dev/null; then
  RELAY_CHECK_TURN=1 exec flock -o "${TMPDIR:-/tmp}/relay-check-turn.lock" bash scripts/check.sh "$@"
fi

echo "== 1/4 project rules (tickets, secrets)"
python3 -I scripts/lint_project.py
python3 scripts/count_tests.py scripts/tests

echo "== 2/4 build"
# Optimised, because whole matches are played in the tests: 22 s instead of nearly two minutes. It is still the debug build with the local network.
dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true

echo "== 3/4 tests"
log=$(mktemp); trap 'rm -f "$log"' EXIT
dotnet test Relay.slnx --no-build --nologo > "$log" 2>&1 || { cat "$log"; echo "check: FAILED (tests)"; exit 1; }
grep -E "^(Passed|Skipped)!" "$log" || { cat "$log"; echo "check: FAILED (no test ran)"; exit 1; }
if grep -E "Skipped: +[1-9]" "$log"; then echo "check: FAILED (a test is skipped)"; exit 1; fi
python3 scripts/count_tests.py dotnet "$log" || { echo "check: FAILED (tests that should be there did not run)"; exit 1; }

echo "== 4/4 release server leaves out the local-only network"
out=$(mktemp -d); trap 'rm -rf "$log" "$out"' EXIT
dotnet publish Server/Relay.Server -c Release -r linux-x64 --self-contained false -o "$out" --nologo -v quiet
if [ -e "$out/Relay.DevNet.dll" ]; then echo "check: FAILED (Relay.DevNet is in the release server)"; exit 1; fi
dotnet publish Server/Relay.Service -c Release -r linux-x64 --self-contained false -o "$out/service" --nologo -v quiet
if [ -e "$out/service/Relay.DevNet.dll" ]; then echo "check: FAILED (Relay.DevNet is in the release room service)"; exit 1; fi
dotnet publish Server/Relay.Steam -c Release -r linux-x64 --self-contained false -o "$out/steam" --nologo -v quiet
if [ -e "$out/steam/Relay.DevNet.dll" ]; then echo "check: FAILED (Relay.DevNet is in the release service with Steam)"; exit 1; fi
# It believes everyone about who they are, so a release may neither start with it nor even hold it.
if grep -q StandInIdentity "$out/service/Relay.Service.dll"; then echo "check: FAILED (the stand-in for identities is in the release room service)"; exit 1; fi
if grep -q StandInIdentity "$out/steam/Relay.Service.dll" "$out/steam/Relay.Steam.Server.dll"; then echo "check: FAILED (the stand-in for identities is in the release service with Steam)"; exit 1; fi
code=0; timeout 20 dotnet "$out/service/Relay.Service.dll" --identity stand-in --port 0 > "$log" 2>&1 || code=$?
if [ $code != 2 ]; then cat "$log"; echo "check: FAILED (the release room service starts with the stand-in for identities)"; exit 1; fi

echo "check: PASSED"
