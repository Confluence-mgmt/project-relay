F="DisplayName~minions|DisplayName~Starts"
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
dotnet build Tests/Relay.Client.Tests -v quiet --nologo 2>&1 | grep -E "error|Warn|Elapsed" | sort -u | head -30
dotnet test Tests/Relay.Client.Tests --no-build --nologo --filter "${F:-UnitPredictionTests}" --logger "console;verbosity=detailed" > /tmp/o 2>&1
grep -E "^  (Failed|Passed) |^   ?(Assert|System|Expected|Actual)|Expected:|Actual:|hits, corr|^Total|Passed:|Failed:|cost|frame" /tmp/o | grep -v xUnit.net | cut -c1-400 | head -150
[ -z "$DUEL" ] || dotnet run --project Tools/Relay.Tools -- duel --duels 10 2>&1 | tail -4
