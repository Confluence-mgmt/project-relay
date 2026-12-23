export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Unity/Relay.Game.CloudTests --filter "FullyQualifiedName~Shop" 2>&1 | grep -E "error|^  Failed|Expected|But was|Passed!|Failed!|cs:line| \| " | cut -c1-400 | awk '!a[$0]++'
dotnet test Tests/Relay.Protocol.Tests 2>&1 | grep -E "error|^  Failed|Expected|Actual|Passed!|Failed!|cs:line" | cut -c1-300 | awk '!a[$0]++'
dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~BotSeat|FullyQualifiedName~Bounty|FullyQualifiedName~Secrecy" 2>&1 | grep -E "error|^  Failed|Expected|Actual|Passed!|Failed!|cs:line" | cut -c1-300 | awk '!a[$0]++'
