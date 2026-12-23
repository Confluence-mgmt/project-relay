export DOTNET_NOLOGO=1; dotnet test Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -E "error|^  Failed|Expected|But was|Passed!|Failed!|[0-9]+x[0-9]+ at" -A1 | cut -c1-220 | head -60
