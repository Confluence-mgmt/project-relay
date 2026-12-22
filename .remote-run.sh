timeout 600 dotnet test Tests/Relay.Server.Tests --nologo --filter "FullyQualifiedName~FullMatch" --logger "console;verbosity=detailed" --blame-hang-timeout 5m 2>&1 | cut -c1-700 | tail -120
