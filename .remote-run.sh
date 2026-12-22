export PATH="$HOME/.dotnet:$PATH"
RELAY_MATCHES=200 dotnet test Tests/Relay.Tools.Tests -c Release --nologo --filter "FullyQualifiedName~Matches" --logger "console;verbosity=detailed" | grep -vE "\->|restore" | tail -60
