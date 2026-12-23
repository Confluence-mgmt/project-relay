dotnet build Tests/Relay.Client.Tests --nologo -v q 2>&1 | grep -E "error|Err"
pids=; for i in $(seq $(nproc)); do ( while :; do :; done ) & pids="$pids $!"; done
for i in $(seq 25); do timeout 400 dotnet test Tests/Relay.Client.Tests --no-build --nologo --filter "FullyQualifiedName~Client.Tests.Rooms" > /tmp/o 2>&1; echo "$i $(grep -cE '\[FAIL' /tmp/o)"; grep -E "Failure|Expected|Actual|Too long|Tests.cs:line|Exception :" /tmp/o | cut -c1-330 | sort -u | head -12; done
kill $pids
