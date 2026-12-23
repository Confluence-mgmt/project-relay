export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep -E "error|Elapsed" | sort -u | head -30
dotnet test Relay.slnx --no-build --nologo > /tmp/l 2>&1
grep -E "\[FAIL\]|^(Passed|Failed)!|Error Message" -A7 /tmp/l | grep -v "^--" | cut -c1-600 | head -230
