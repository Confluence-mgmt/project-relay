dotnet build Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -E "error|Warn|Elapsed" | sort -u | head -30
