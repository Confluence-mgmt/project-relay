T(){ timeout 200 dotnet test Tests/Relay.Service.Tests --nologo -v q --filter "$1" 2>&1 | grep -E "error|FAIL|Passed!|Failed!" | head -4; }
cp Server/Relay.Service/Lobby.cs /tmp/L.cs; T "Broken|Tokens"
echo M1; sed -i 's/match.Port == 0 \&\& now - match.Since/match.Port == 0 \&\& now + match.Since < 0 \&\& now - match.Since/' Server/Relay.Service/Lobby.cs; diff -q /tmp/L.cs Server/Relay.Service/Lobby.cs; T Broken; cp /tmp/L.cs Server/Relay.Service/Lobby.cs
echo M2; sed -i 's/|| SeatIn(match.Plan, player) is not int his) return/|| (int?)(SeatIn(match.Plan, player) ?? 0) is not int his) return/' Server/Relay.Service/Lobby.cs; diff -q /tmp/L.cs Server/Relay.Service/Lobby.cs; T Tokens
