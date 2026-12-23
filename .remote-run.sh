dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~BotLevelTests" 2>&1 | grep -A4 "Failed \|Passed!\|Failed!" | cut -c1-200
