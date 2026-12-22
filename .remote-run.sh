dotnet test Tests/Relay.Client.Tests --nologo 2>&1 | grep -vE 'Restored|\->' | tail -30
dotnet test Tests/Relay.Protocol.Tests --nologo 2>&1 | grep -vE 'Restored|\->' | tail -20
timeout 600 dotnet test Tests/Relay.Server.Tests --nologo --logger "console;verbosity=detailed" 2>&1 | grep -vE 'Restored|\->' | cut -c1-900 | tail -130
