export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~BotLevel|FullyQualifiedName~Playtest|FullyQualifiedName~Person" 2>&1 | grep -E "^  Failed|error|Passed!|Failed!|^   [A-Za-z(]|cs:line" | awk '!a[$0]++' | cut -c1-250
