# usage: match.sh <server program...> -- <name> <server options...>   runs a server and two clients, each a process of its own
set -uo pipefail
server=(); while [ "$1" != -- ]; do server+=("$1"); shift; done; shift
name=$1; shift
"${server[@]}" --port 0 --players 2 --match 1 --replay "$OUT/$name.replay" "$@" > "$OUT/$name.server.log" 2>&1 & s=$!
port=; for _ in $(seq 120); do port=$(sed -n 's/.*listening on 127.0.0.1:\([0-9]*\),.*/\1/p' "$OUT/$name.server.log"); [ -n "$port" ] && break; sleep 1; done
"$PROOF" client "$port" 0 16 "$OUT/$name.blue.txt" & b=$!
"$PROOF" client "$port" 3 16 "$OUT/$name.red.txt" & r=$!
code=0; wait $b || code=1; wait $r || code=1; wait $s || code=1
cat "$OUT/$name.server.log"
"$PROOF" hp "$OUT/$name.replay" "$OUT/$name.blue.txt" "$OUT/$name.red.txt" || code=1
"$PROOF" states "$OUT/$name.replay" "$OUT/$name.states-made.txt" || code=1
echo "$name: exit $code"; exit $code
