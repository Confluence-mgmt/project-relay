for p in Client Protocol Content; do dotnet build Tests/Relay.$p.Tests -p:Optimize=true --nologo 2>&1 | grep -E "error" | sort -u; done
for i in 1 2 3; do (while [ ! -f /tmp/stop ]; do :; done) & done; T0=$SECONDS
declare -A ok; n=0
for i in $(seq 20); do [ $((SECONDS-T0)) -gt 380 ] && break; n=$i; for p in Client:UnitPrediction Protocol:WireTests Content:MatchMapTests; do dotnet test Tests/Relay.${p%:*}.Tests --no-build --nologo --filter "FullyQualifiedName~${p#*:}" > /tmp/r.txt 2>&1 && ok[$p]=$((${ok[$p]:-0}+1)) || grep -aE "FAIL|bytes" /tmp/r.txt; done; done
for p in "${!ok[@]}"; do echo "$p ${ok[$p]} of $n"; done; touch /tmp/stop
