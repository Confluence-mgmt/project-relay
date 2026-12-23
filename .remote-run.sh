RELAY_MATCHES=200 dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~BotLevelTests" --logger "console;verbosity=detailed" 2>&1 | grep -vE "^ *(at |$)" | tail -60
