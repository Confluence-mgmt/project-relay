dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --filter FullyQualifiedName~ZzJungler 2>&1 | grep -E "error|Passed!|Failed" | head -5
grep -E "seat 4|modes|6605" /tmp/jungler.txt
