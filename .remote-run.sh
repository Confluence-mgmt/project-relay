G() { grep -E "error|matches:|beats| won |foes died|longest|Failed|Assert" | sort -u; }
RELAY_MATCHES=200 RELAY_FROM=86000 dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~VexMatchTests.Bots_play" --logger "console;verbosity=detailed" 2>&1 | G
