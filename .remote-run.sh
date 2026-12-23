export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep -E "error" | sort -u | head -30
for t in Relay.Sim.Tests Relay.Tools.Tests Relay.Server.Tests Relay.Client.Tests Relay.Rooms.Tests Relay.Content.Tests Relay.Protocol.Tests Relay.Architecture.Tests; do dotnet test Tests/$t --no-build --nologo; done > /tmp/l 2>&1
grep -E "\[FAIL\]|^(Passed|Failed)!|Error Message" -A5 /tmp/l | grep -v "^--" | cut -c1-500 | head -150
