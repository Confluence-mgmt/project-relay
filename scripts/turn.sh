#!/usr/bin/env bash
# Runs one heavy command at a time on this small machine. Everyone else waits in line.
#   scripts/turn.sh dotnet test Tests/Relay.Sim.Tests --filter ...
# 22 December: five reviewers testing at once pushed the load to 55 on 2 cores, and nobody finished for 45 minutes.
set -euo pipefail
[ $# -gt 0 ] || { echo "turn: which command?"; exit 2; }
exec 9>/tmp/relay-turn.lock
flock -w 1800 9 || { echo "turn: waited 30 minutes, gave up"; exit 75; }
# The command must not inherit the lock: the .NET compiler server lives on after it.
code=0; "$@" 9>&- || code=$?
exit $code
