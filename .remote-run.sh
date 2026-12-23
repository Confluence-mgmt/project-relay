export DOTNET_NOLOGO=1
for p in Sim Client Protocol Content; do dotnet build Tests/Relay.$p.Tests -p:Optimize=true --nologo -v q 2>&1 | grep "error CS"; done
(while :; do dotnet test Tests/Relay.Content.Tests --no-build --nologo -v q >/dev/null 2>&1; done) & L=$!
sed 's/^/  /' <(for i in $(seq 1 20); do for p in Sim:"PathTests|FullyQualifiedName~Lanes|FullyQualifiedName~HostileReplay|FullyQualifiedName~UnitWorld" Client:"RoomClientTests|FullyQualifiedName~UnitPrediction" Protocol:WireTests; do dotnet test Tests/Relay.${p%%:*}.Tests --no-build --nologo -v q --filter "FullyQualifiedName~${p#*:}" 2>&1 | grep -E "\[FAIL\]|Passed!|Failed!"; done; done) | sed -E 's/Duration.*//' | sort | uniq -c
kill $L
