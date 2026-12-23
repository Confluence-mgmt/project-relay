#!/usr/bin/env bash
# Runs at most two heavy commands at a time on this small machine. Everyone else waits in line.
#   scripts/turn.sh dotnet test Tests/Relay.Sim.Tests --filter ...     a normal run
#   scripts/turn.sh --long python3 batch.py                            more than two minutes: only ever one of these
# 22 December: five reviewers testing at once pushed the load to 55 on 2 cores, and nobody finished for 45 minutes. With one
# lane, half the machine stood idle while eleven waited. So there are two lanes, and long batches keep to one of them.
# 23 December: eighteen agents, load 130, one whole test project held a lane for 20 minutes. So a normal run here ends after
# 3 minutes. Whole projects, breaks and series go to GitHub's machines: scripts/remote.sh <script>.
set -euo pipefail
long=0; [ "${1:-}" = --long ] && { long=1; shift; }
[ $# -gt 0 ] || { echo "turn: which command?"; exit 2; }
exec 8>/tmp/relay-turn-2.lock 9>/tmp/relay-turn.lock
got=0
for _ in $(seq 1 1800); do
  if flock -n 9; then got=9; break; fi
  if [ $long = 0 ] && flock -n 8; then got=8; break; fi
  sleep 1
done
[ $got != 0 ] || { echo "turn: waited 30 minutes, gave up"; exit 75; }
# The command must not inherit the locks: the .NET compiler server lives on after it.
code=0
if [ $long = 1 ]; then "$@" 8>&- 9>&- || code=$?
else timeout "${RELAY_TURN_SECONDS:-180}" "$@" 8>&- 9>&- || code=$?
  [ $code != 124 ] || echo "turn: stopped after 3 minutes. Run it on GitHub's machine: scripts/remote.sh <script>" >&2
fi
exit $code
