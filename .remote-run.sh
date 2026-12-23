RELAY_MATCHES=48 RELAY_FROM=84000 dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~VexMatchTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|matches:" | sort -u
