B() { dotnet build Tests/Relay.Tools.Tests -v q 2>&1 | grep -E " error |Elapsed" | sort -u | head -5; }
T() { dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter "PingTests" --logger "console;verbosity=normal" 2>&1 | grep -E "^ *(Passed|Failed)|Total time|all pairs|^ *[0-9]+ ms (jin|bra|kit)|Expected|Actual" | grep -v A_switch | cut -c1-200; }
echo "== clean on main"; B; T
echo "== bands, 60 duels"; dotnet run --no-build --project Tools/Relay.Tools -- ping --duels 60 --seed 9000 | grep -E "a minute|all pairs|GAIN|gains"
C=Game/Packages/com.relay.core/Runtime/Sim/Casting/CastingStage.cs; L=Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs; P=Tools/Relay.Tools/Ping/PingBot.cs
M() { echo "== $1"; cp $2 /tmp/keep; sed -i "$3" $2; cmp -s $2 /tmp/keep && echo "NOT CHANGED"; B; T | grep -vE "Passed Relay.*(refuses|same_seed)"; cp /tmp/keep $2; }
M "guard window half as long" $C 's/world.Tick + guard.WindowTicks/world.Tick + guard.WindowTicks - 3/'
M "client clock wrong by 2 ticks" $L 's/Add(_orders, lead);/Add(_orders, lead - 2);/'
M "old mistake: delay always 2 ticks" $P 's/private int Start => .*/private int Start => _now + 2;/'
exit 0
