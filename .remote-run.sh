export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
dotnet build Tests/Relay.Client.Tests -v quiet --nologo 2>&1 | grep -E "error|Warn|Elapsed" | sort -u | head -30
dotnet test Tests/Relay.Client.Tests --no-build --nologo --filter UnitPredictionTests --logger "console;verbosity=detailed" 2>&1 | grep -vE "^\s+at |Stack Trace" | head -300
dotnet test Tests/Relay.Tools.Tests --nologo --filter Three_delays 2>&1 | tail -3
dotnet run --project Tools/Relay.Tools -- duel --duels 10 2>&1 | tail -8
