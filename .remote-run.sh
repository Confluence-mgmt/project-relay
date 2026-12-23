dotnet build Tests/Relay.Steam.Tests --nologo -v q | grep error
pids=; for i in $(seq $(( $(nproc) * 2 ))); do ( while :; do :; done ) & pids="$pids $!"; done
ok=0; for i in $(seq 25); do timeout 300 dotnet test Tests/Relay.Steam.Tests --no-build --nologo > /tmp/o 2>&1 && ok=$((ok+1)) || grep -E "\[FAIL|cs:line|Waited|FAIL" /tmp/o | head -8 | cut -c1-250; done
kill $pids; echo "under load: $ok of 25"
