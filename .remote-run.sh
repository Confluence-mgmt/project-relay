dotnet test Tests/Relay.Client.Tests --nologo 2>&1 | grep -vE 'Restored|\->' | tail -30
timeout 600 dotnet test Tests/Relay.Server.Tests --nologo --filter "FullyQualifiedName~Nothing_hidden" --logger "console;verbosity=detailed" 2>&1 | grep -vE 'Restored|\->' | cut -c1-1500 | tail -60
