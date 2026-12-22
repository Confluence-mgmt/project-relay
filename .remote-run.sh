export PATH="$HOME/.dotnet:$PATH"
RELAY_MATCHES=200 dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~Matches" --logger "console;verbosity=detailed" | grep -vE "\->|restore" | tail -60
