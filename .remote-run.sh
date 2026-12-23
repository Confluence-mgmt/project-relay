export DOTNET_NOLOGO=1
dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --filter FullyQualifiedName~ZzProbe 2>&1 | grep -E "error|^ *Failed|want|Passed!|Failed!|Exception" | cut -c1-250 | head -20; cat /tmp/look.txt; rm Tests/Relay.Sim.Tests/Stats/ZzProbe.cs
