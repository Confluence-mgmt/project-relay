export DOTNET_NOLOGO=1
f(){ grep -E " error |\[FAIL\]|Expected|Actual|Assert|Passed!|Failed!|Tests\.cs:line" | cut -c1-300 | awk '!s[$0]++' | head -${1:-60}; }
K=Tests/Relay.Sim.Tests/Heroes/Kite/KiteTests.cs
echo "== kite, braum"; dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~KiteTests|FullyQualifiedName~BraumTests|FullyQualifiedName~BotLevel|FullyQualifiedName~HeroRoute" 2>&1 | f
for s in 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 24 25; do sed -i -E "s/RandomWithCasts\([0-9]+, ticks, AllSeats\)\)\$/RandomWithCasts($s, ticks, AllSeats))/" $K; o=$(dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~KiteTests.Random_play_replays" 2>&1 | grep -E "Actual:|Filter not|KiteTests.cs:line" | tr '\n' ' ' | cut -c1-200); echo "seed $s $o"; done
git diff --stat 2>/dev/null
echo "== stuck, 40 matches"; RELAY_MATCHES=40 dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName~No_level_ever" --logger "console;verbosity=detailed" 2>&1 | grep -E "longest stand|Actual|Passed|Failed" | head -20
sed -i 's/controlTick: 15, walkingBp: 10_000,/controlTick: 0,/; s/windowTicks: 15, halfAngleDegrees: 180/windowTicks: 6, halfAngleDegrees: 60/' Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs
echo "== the old turn"; RELAY_MATCHES=40 dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName~No_level_ever" --logger "console;verbosity=detailed" 2>&1 | grep -E "longest stand|Actual|Passed|Failed" | head -20
