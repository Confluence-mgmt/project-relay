set +e
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --filter "BotLevel|BotChoice|BotMode" --logger "console;verbosity=detailed" 2>&1 | grep -vE "xUnit|Relay\..* ->" | tail -60
export RELAY_MATCHES=100
dotnet test Tests/Relay.Sim.Tests --no-build --filter "BotLevel" --logger "console;verbosity=detailed" 2>&1 | grep -vE "xUnit|Relay\..* ->" | tail -40
