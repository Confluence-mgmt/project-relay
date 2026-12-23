dotnet test Tests/Unity/Relay.Game.CloudTests --nologo -v q 2>&1 | grep -v "^\s*at \|^$" | tail -60
dotnet build Relay.slnx --nologo -v q 2>&1 | grep -E "error|warn|Elapsed" | sort -u | head -20
