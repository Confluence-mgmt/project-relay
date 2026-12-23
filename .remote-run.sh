export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet build Tests/Relay.Sim.Tests --nologo -v quiet 2>&1 | grep " error " | sort -u | head
dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "AttackReach|ChaseSight|BasicAttack|ShotAndBasic|T19|Random_play" 2>&1 | grep -E "\[FAIL\]|Expected|Actual|Failure|cs:line|^(Passed|Failed)!"
t() { sed -i "s/RandomWithCasts($2, ticks, AllSeats))/RandomWithCasts($3, ticks, AllSeats))/" $1; }
J=Tests/Relay.Sim.Tests/Heroes/Jinwoo/JinwooTests.cs; K=Tests/Relay.Sim.Tests/Heroes/Kite/KiteTests.cs
pj=42; pk=4
for i in 1 2 3 5 6 7 8 9 10 11 12 14; do t $J $pj $((i+100)); t $K $pk $i; pj=$((i+100)); pk=$i; echo "J $pj K $pk"; dotnet build Tests/Relay.Sim.Tests --nologo -v quiet >/dev/null 2>&1; dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "Random_play" 2>&1 | grep -E "\[FAIL\]|Actual: +\"|cs:line"; done
exit 0
