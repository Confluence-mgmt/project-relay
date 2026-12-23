time dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~PingTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "Passed|Failed|error|Assert|ms |Total|against" | head -90
dotnet run --project Tools/Relay.Tools -c Debug -p:Optimize=true -- ping --duels 200 | tail -32
