export PATH="$HOME/.dotnet:$PATH"
dotnet run -c Release --project Tools/Relay.Tools -- match --count 200 | head -24
time dotnet test Tests/Relay.Tools.Tests --nologo --filter "FullyQualifiedName~Matches" | tail -4
