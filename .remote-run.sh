export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
sed -i 's/Play("team-beginner", 24)/Play("team-beginner", 160)/; s/beginner.Won >= 12, \$"{beginner}"/beginner.Won > 160, $"{beginner}"/' Tests/Relay.Tools.Tests/Playtest/BotLevelTests.cs
dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~BotLevelTests" 2>&1 | grep -E "^ +\([0-9]+,|error" | cut -c1-200 | head
