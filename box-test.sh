set -uo pipefail
export PATH="$HOME/.dotnet:$PATH"; bad=0
ok() { if "${@:2}"; then echo "OK    $1"; else echo "WRONG $1"; bad=1; fi; }
echo "#### build"; time docker build -q -f deploy/Dockerfile -t relay . ; time docker build -q -f deploy/Dockerfile -t relay-dev --build-arg CONFIGURATION=Debug .
docker images | grep relay
echo "#### the release image refuses"
docker run --rm relay; ok "without a word about who a player is it ends with 2" [ $? = 2 ]
docker run --rm relay --identity stand-in --port 47700; ok "and with the stand-in too" [ $? = 2 ]
ok "no local network in it" bash -c '! docker run --rm --entrypoint ls relay /app | grep -i devnet'
echo "#### the box"
dotnet build Tools/Relay.Load -c Debug -p:Optimize=true --nologo -v quiet || exit 1
box() { docker run -d --name "$1" --read-only --tmpfs /tmp:size=64m,noexec,nosuid --cap-drop ALL --security-opt no-new-privileges:true --pids-limit 1000 -p 47700:47700 relay-dev --identity stand-in --port 47700; }
box one
for i in $(seq 60); do h=$(docker inspect -f '{{.State.Health.Status}}' one); [ "$h" = healthy ] && break; sleep 1; done; ok "healthy after $i s" [ "$h" = healthy ]
docker exec one id; ok "not root" [ "$(docker exec one id -u)" != 0 ]
ok "cannot write into the program" bash -c '! docker exec one touch /app/x 2>/dev/null'
ok "nobody outside of the box can reach it, though the port is open" bash -c '! curl -sf -m 3 -o /dev/null -w "%{http_code}" http://127.0.0.1:47700/v1/room | grep -q "[1-5]"'
friends() { docker run --rm --network "container:$1" -v "$PWD:/src:ro" mcr.microsoft.com/dotnet/runtime:10.0 dotnet /src/Tools/Relay.Load/bin/Debug/net10.0/Relay.Load.dll friends http://127.0.0.1:47700 "${@:2}"; }
friends one 6 > six.txt 2>&1 & six=$!
for i in $(seq 90); do grep -q "in the match" six.txt && break; sleep 1; done; grep -v secret six.txt
sleep 60; docker stats --no-stream one; docker exec one bash -c 'for f in /proc/[0-9]*; do tr "\\0" " " < $f/cmdline; echo; done' | grep -i relay
echo "#### told to end in the middle of the match"
began=$SECONDS; docker stop -t 1500 one > /dev/null & stop=$!
sleep 5; friends one 1 Late > late.txt 2>&1; grep -o "503.*" late.txt | head -1; ok "a new room is refused, with the reason" grep -q "503.*ServiceIsEnding" late.txt
ok "still running" [ "$(docker inspect -f '{{.State.Running}}' one)" = true ]; ok "still healthy" [ "$(docker inspect -f '{{.State.Health.Status}}' one)" = healthy ]
wait $six; code=$?; grep -v secret six.txt; timeout 5 true; ok "six friends played to the end and got their result" [ $code = 0 ]
wait $stop; echo "the box took $((SECONDS - began)) s to end"; ok "it ended by itself with 0" [ "$(docker inspect -f '{{.State.ExitCode}}' one)" = 0 ]
docker logs one > log.txt 2>&1; echo "---- log"; cat log.txt; echo "----"
n=0; for s in $(sed -n 's/^secret //p' six.txt); do n=$((n+1)); grep -qF "$s" log.txt && { echo "WRONG a secret is in the log"; bad=1; }; done; ok "none of $n secrets is in the log" [ $n = 13 ]
echo "#### a second signal ends it at once"
box two; sleep 8; friends two 1 > one.txt 2>&1 & p=$!
for i in $(seq 90); do grep -q "in the match" one.txt && break; sleep 1; done; sleep 5
docker kill -s TERM two; sleep 3; docker kill -s TERM two; began=$SECONDS; timeout 60 docker wait two; echo "ended after $((SECONDS - began)) s"; ok "within ten seconds" [ $((SECONDS - began)) -lt 10 ]; docker logs two | tail -6; wait $p; tail -2 one.txt | cut -c1-200
echo "#### the time is over"
docker run -d --name limit -e RELAY_LAST_MINUTES=1 relay-dev --identity stand-in --port 47700; sleep 8; friends limit 1 > lim.txt 2>&1 &
for i in $(seq 90); do grep -q "in the match" lim.txt 2>/dev/null && break; sleep 1; done; sleep 5
docker kill -s TERM limit; began=$SECONDS; timeout 100 docker wait limit; t=$((SECONDS - began)); echo "$t s"; ok "after a minute" [ $t -ge 55 -a $t -le 75 ]; docker logs limit | tail -5
echo "#### a service that dies"
box three; sleep 8; docker exec three bash -c 'for f in /proc/[0-9]*/status; do grep -q "^PPid:.1$" $f 2>/dev/null && { f=${f#/proc/}; kill -9 ${f%/status}; }; done; true'; timeout 60 docker wait three; docker logs three | tail -2
ok "the box ends and says so" bash -c 'docker logs three 2>&1 | grep -q "ended by itself"'
echo "#### no matches: ends at once"; box four; sleep 8; began=$SECONDS; docker stop -t 60 four > /dev/null; echo "$((SECONDS - began)) s"; ok "at once" [ $((SECONDS - began)) -lt 8 ]
docker compose -f deploy/compose.yml config -q 2>&1; RELAY_IMAGE=relay docker compose -f deploy/compose.yml config -q; ok "the compose file is right" [ $? = 0 ]
exit $bad
