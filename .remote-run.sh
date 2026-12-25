dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep -E "error" | sort -u | head
for p in Sim Client Server Protocol; do dotnet test Tests/Relay.$p.Tests --no-build --nologo 2>&1 | grep -aE "^  Failed |Passed!|Failed!|^   [A-Z0-9(]|Expected:|Actual:" | cut -c1-240 | head -60; done
dotnet test Tests/Relay.Content.Tests --no-build --nologo 2>&1 | grep -aE "Failed|Passed!"; dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --nologo 2>&1 | grep -aE "Failed|Passed!"; dotnet test Tests/Relay.Tools.Tests --no-build --nologo 2>&1 | grep -aE "^  Failed |Passed!|Failed!|^   [A-Z0-9(]"
dotnet run -c Release --project Tools/Relay.Tools -- matrix check 2>&1 | tail -5
