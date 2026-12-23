export RELAY_MATCHES=200 RELAY_FROM=83000
dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~BotLevelTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|won |longest|beats|alone|a minute|Passed|Failed|Range|Actual" | cut -c1-420
