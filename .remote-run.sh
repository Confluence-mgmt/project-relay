export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~Nothing_hidden" 2>&1 | grep -A40 "Error Message" | cut -c1-1800
