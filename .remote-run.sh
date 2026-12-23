export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
RELAY_MATCHES=200 dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~WholeMatchTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "Failed|Passed|winner|Actual|Range|error|cs:line" | cut -c1-200 | awk '!a[$0]++'
sed -i 's/Play("team-beginner", 24)/Play("team-beginner", 160)/; s/beginner.Won >= 12, \$"{beginner}"/false, $"{beginner}"/' Tests/Relay.Tools.Tests/Playtest/BotLevelTests.cs
dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~BotLevelTests" 2>&1 | grep -E "Failed|\(|error" | cut -c1-200 | head
