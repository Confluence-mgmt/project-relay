#!/usr/bin/env bash
# Tries the box with everything that can happen to it, and a whole match of six friends. Takes about 22 minutes. Needs Docker with compose, and .NET (scripts/setup.sh).
# From anywhere in the repo:   bash deploy/box-test.sh
# Exit code 0: all is well. 1: a line says WRONG.
set -uo pipefail
cd "$(dirname "$0")/.."
export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
name=relay-box-test
made=$(mktemp -d); bad=0
clean() { docker ps -aq --filter "name=^$name" | xargs -r docker rm -f > /dev/null 2>&1; docker image rm -f "$name-release" "$name-debug" > /dev/null 2>&1; rm -rf "$made"; }
trap clean EXIT
ok() { if "${@:2}"; then echo "OK    $1"; else echo "WRONG $1"; bad=1; fi; }

echo "== build"
docker build -q -f deploy/Dockerfile -t $name-release . || exit 1
docker build -q -f deploy/Dockerfile -t $name-debug --build-arg CONFIGURATION=Debug . || exit 1
dotnet build Tools/Relay.Load -c Debug -p:Optimize=true --nologo -v quiet -clp:ErrorsOnly || exit 1
players=$PWD/Tools/Relay.Load/bin/Debug/net10.0

# box <name> [docker options]: the debug build, with the same limits as compose.yml. A port is opened, to see that it leads nowhere.
box() { docker run -d --name "$name-$1" --read-only --tmpfs /tmp:size=64m,noexec,nosuid --cap-drop ALL --security-opt no-new-privileges:true --pids-limit 1000 -p 127.0.0.1::47700 "${@:2}" $name-debug --identity stand-in --port 47700 > /dev/null; }
is() { [ "$(docker inspect -f "$2" "$name-$1")" = "$3" ]; }
healthy() { for _ in $(seq 60); do is "$1" '{{.State.Health.Status}}' healthy && return 0; sleep 1; done; return 1; }
# friends <name> <how many> [<what they are called>]: play a match, inside of the box's network, because it answers nowhere else.
friends() { docker run --rm --name "$name-players-$RANDOM" --network "container:$name-$1" -v "$players:/players:ro" --entrypoint dotnet $name-debug /players/Relay.Load.dll friends http://127.0.0.1:47700 "${@:2}"; }
plays() { for _ in $(seq 90); do grep -q "in the match" "$1" 2>/dev/null && return 0; sleep 1; done; return 1; }

echo "== a release refuses"
docker run --rm --name $name-r1 $name-release; ok "without a word about who a player is" [ $? = 2 ]
docker run --rm --name $name-r2 $name-release --identity stand-in --port 47700; ok "with the stand-in" [ $? = 2 ]
ok "and has no local network in it" bash -c "! docker run --rm --name $name-r3 --entrypoint ls $name-release /app | grep -i devnet"
for minutes in 0 08 -1 5m "1 2" 1000 'x[$(id)]'; do
  docker run --rm --name $name-n -e "RELAY_LAST_MINUTES=$minutes" $name-debug --identity stand-in --port 47700; ok "RELAY_LAST_MINUTES=$minutes is nonsense" [ $? = 2 ]
done

echo "== the box"
box one; ok "healthy" healthy one
ok "not root" [ "$(docker exec $name-one id -u)" != 0 ]
ok "cannot write into the program" bash -c "! docker exec $name-one touch /app/x 2>/dev/null"
ok "nobody outside of it gets an answer, though a port is open" bash -c "! curl -s -m 3 -o /dev/null http://$(docker port $name-one 47700/tcp | head -1)/v1/room"
friends one 6 > "$made/six" 2>&1 & six=$!
ok "six friends are in a match" plays "$made/six"
sleep 60; docker stats --no-stream --format "a match in it: {{.CPUPerc}} of a core, {{.MemUsage}}" $name-one

echo "== told to end in the middle of the match"
began=$SECONDS; docker stop -t 1500 $name-one > /dev/null & stop=$!
sleep 5; friends one 1 Late > "$made/late" 2>&1; ok "a new room is refused, with the reason" grep -q "503.*ServiceIsEnding" "$made/late"
ok "still running" is one '{{.State.Running}}' true
ok "still healthy" is one '{{.State.Health.Status}}' healthy
wait $six; code=$?; grep -v secret "$made/six"; ok "the six played to the end and got their result" [ $code = 0 ]
wait $stop; echo "it took $((SECONDS - began)) s to end"; ok "it ended by itself with 0" is one '{{.State.ExitCode}}' 0
docker logs $name-one > "$made/log" 2>&1; cat "$made/log"
count=0; for secret in $(sed -n 's/^secret //p' "$made/six"); do count=$((count + 1)); grep -qF "$secret" "$made/log" && { echo "WRONG a secret is in the log"; bad=1; }; done
ok "none of $count secrets is in the log" [ $count = 13 ]

echo "== a second signal"
box two; healthy two; friends two 1 > "$made/two" 2>&1 & plays "$made/two"
docker kill -s TERM $name-two > /dev/null; sleep 3; docker kill -s TERM $name-two > /dev/null; began=$SECONDS
timeout 60 docker wait $name-two; ok "ends it at once" [ $((SECONDS - began)) -lt 10 ]; docker logs $name-two 2>&1 | tail -4

echo "== the time is over"
box limit -e RELAY_LAST_MINUTES=1; healthy limit; friends limit 1 > "$made/limit" 2>&1 & plays "$made/limit"
docker kill -s TERM $name-limit > /dev/null; began=$SECONDS; timeout 100 docker wait $name-limit; took=$((SECONDS - began))
ok "it ends after a minute ($took s)" [ $took -ge 55 -a $took -le 75 ]; docker logs $name-limit 2>&1 | tail -4

echo "== the service dies"
box dead; healthy dead
docker exec $name-dead bash -c 'for f in /proc/[0-9]*/status; do grep -q "^PPid:.1$" "$f" 2>/dev/null && { f=${f#/proc/}; kill -9 "${f%/status}"; }; done; true'
timeout 60 docker wait $name-dead; ok "the box ends and says so" bash -c "docker logs $name-dead 2>&1 | grep -q 'ended by itself'"

echo "== nobody plays"
box empty; healthy empty; began=$SECONDS; docker stop -t 60 $name-empty > /dev/null; ok "it ends at once" [ $((SECONDS - began)) -lt 8 ]

echo "== compose.yml"
compose() { docker compose -p "$name-$1" -f deploy/compose.yml "${@:2}"; }
printf 'services:\n  relay:\n    command: ["--identity", "stand-in", "--port", "47700"]\n' > "$made/try.yml"
export RELAY_IMAGE=$name-debug
compose up -f "$made/try.yml" up -d --quiet-pull 2>&1 | tail -1; ok "it starts and is healthy" healthy up-relay-1
ok "read-only and without rights" is up-relay-1 '{{.HostConfig.ReadonlyRootfs}} {{.HostConfig.CapDrop}}' 'true [ALL]'
compose up -f "$made/try.yml" down 2>&1 | tail -1
export RELAY_IMAGE=$name-release
compose no up -d --quiet-pull 2>&1 | tail -1; sleep 25
ok "a release that refuses is tried five times and then left alone" is no-relay-1 '{{.RestartCount}} {{.State.Status}}' '5 exited'
compose no down 2>&1 | tail -1

[ $bad = 0 ] && echo "box-test: PASSED" || echo "box-test: FAILED"
exit $bad
