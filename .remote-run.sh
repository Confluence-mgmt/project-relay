export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly | tail -4
RELAY_BOT_MATCHES=4 dotnet test Tests/Relay.Server.Tests --no-build --nologo --filter BotSeatTests --logger "console;verbosity=detailed" | cut -c1-260 | grep -v xUnit
dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~Bots" | tail -15
