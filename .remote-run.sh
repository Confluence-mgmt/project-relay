export PATH=/opt/dotnet:$PATH; mv R /tmp/Rx
dotnet test Tests/Unity/Relay.Game.CloudTests --nologo 2>&1 | grep -E "error|^(Passed|Failed)!|^  Failed|Expected|But was|^ +[A-Z]" | sort -u | cut -c1-250 | head -60
dotnet test Tests/Relay.Sim.Tests --nologo -p:Optimize=true --filter "FullyQualifiedName~Items" 2>&1 | grep -E "error|^(Passed|Failed)!|^  Failed" | head
