set +e
for n in 24 16 32; do echo "== $n"; RELAY_MATCHES=$n dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --filter "WholeMatchTests|MatchReportTests" 2>&1 | grep -E "Failed|Passed!|Actual|Error|Range|has |error" | cut -c1-200; done
