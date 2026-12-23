dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly || exit 1
dotnet test Tests/Relay.Server.Tests --no-build --nologo --filter BotSeatTests --logger "console;verbosity=detailed" 2>&1 | grep -v "^  *at Xunit"
dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~Bots" --logger "console;verbosity=normal"
