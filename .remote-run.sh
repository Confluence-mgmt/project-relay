export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep -E "error|Elapsed" | sort -u | head -30
for t in Relay.Protocol.Tests Relay.Client.Tests; do dotnet test Tests/$t --no-build --nologo; done > /tmp/l 2>&1
dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~Smith|FullyQualifiedName~Replay|FullyQualifiedName~Economy|FullyQualifiedName~Command|FullyQualifiedName~Simulation" >> /tmp/l 2>&1
dotnet test Tests/Relay.Server.Tests --no-build --nologo >> /tmp/l 2>&1
grep -E "\[FAIL\]|^(Passed|Failed)!|Error Message" -A7 /tmp/l | grep -v "^--" | cut -c1-600 | head -230
