dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~PingTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "Passed|Failed|error|Assert|ms |Total|against" | head -60
dotnet run --project Tools/Relay.Tools -c Debug -p:Optimize=true -- ping --duels 1000 --seed 5001
