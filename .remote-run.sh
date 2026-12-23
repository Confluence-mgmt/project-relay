dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error " | sort -u | head; T="dotnet run --no-build -c Release --project Tools/Relay.Tools --"
for s in 1 1001 2001; do $T duel --duels 300 --seed $s | grep " ms: guards"; done
$T ping --duels 100 | cut -c1-230 | grep -v "^$" | tail -45
