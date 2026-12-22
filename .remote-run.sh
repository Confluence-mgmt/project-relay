export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet build Relay.slnx --nologo -v quiet 2>&1 | grep -E "error|Warn|Error" | sort -u | head -30
dotnet test Tests/Relay.Sim.Tests --no-build --nologo 2>&1 | grep -E "\[FAIL\]|^(Passed|Failed)!|Assert|Expected|Actual|Values|↓|↑|Error Message|Exception" | head -150
