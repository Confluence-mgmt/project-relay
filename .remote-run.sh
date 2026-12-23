export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet build Tests/Relay.Client.Tests --nologo -v quiet -p:Optimize=true 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -30
dotnet test Tests/Relay.Sim.Tests --nologo -p:Optimize=true > /tmp/l 2>&1
grep -E "error|\[FAIL\]|^(Passed|Failed)!|Error Message" -A6 /tmp/l | grep -v "^--\|Reflection\|RuntimeMethod" | cut -c1-330 | head -250
