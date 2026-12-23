dotnet build Tests/Relay.Service.Tests --nologo -v q 2>&1 | tail -3
pids=; for i in $(seq $(( $(nproc) * 2 ))); do ( while :; do :; done ) & pids="$pids $!"; done
ok=0; bad=0
for i in $(seq 200); do
 if timeout 120 dotnet test Tests/Relay.Service.Tests --no-build --nologo --filter "FullyQualifiedName~Old_results_go_when_there_are_too_many" > /tmp/o 2>&1 && grep -q "Passed:     1" /tmp/o; then ok=$((ok+1)); else bad=$((bad+1)); grep -E "Expected|Actual|line" /tmp/o | head -5; fi
done
kill $pids; echo "cores $(nproc), passed $ok, failed $bad"
