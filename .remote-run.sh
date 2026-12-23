export PATH=/opt/dotnet:$PATH
dotnet test Tests/Relay.Sim.Tests --nologo --filter "FullyQualifiedName~AttackPace|FullyQualifiedName~Random_play|FullyQualifiedName~T19|FullyQualifiedName~World|FullyQualifiedName~BasicAttack" > /tmp/o 2>&1
dotnet test Tests/Relay.Client.Tests --nologo --filter "FullyQualifiedName~PredictionTests" >> /tmp/o 2>&1
dotnet test Tests/Relay.Protocol.Tests --nologo >> /tmp/o 2>&1
grep -E "error|^(Passed|Failed)!" /tmp/o | sort -u | cut -c1-260|head -20; awk '/^  Failed /{p=13} p-->0' /tmp/o | cut -c1-260 | head -150
