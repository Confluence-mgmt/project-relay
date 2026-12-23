dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly || exit 1
RELAY_BOT_MATCHES=20 dotnet test Tests/Relay.Server.Tests --no-build --nologo --filter "BotSeatTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "seed|snapshots|Failed|Passed|rror"
RELAY_MATCHES=200 dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter "WholeMatchTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "Passed|Failed|:|won|%"
