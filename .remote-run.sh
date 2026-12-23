export PATH="$HOME/.dotnet:$PATH"
dotnet test Tests/Relay.Client.Tests --nologo --filter "FullyQualifiedName~Probe143" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|Passed|Failed|changes|Message|Too long" | cut -c1-600
