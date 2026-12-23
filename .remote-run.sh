export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~Random_play|FullyQualifiedName~T19|FullyQualifiedName~Buying|FullyQualifiedName~Items|FullyQualifiedName~BotShopping" 2>&1 | grep -E "^  Failed|Expected|Actual|error|Passed!|Failed!|cs:line" | awk '!a[$0]++' | cut -c1-230
