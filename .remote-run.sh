export DOTNET_NOLOGO=1
S=Game/Packages/com.relay.core/Runtime/Sim; M=Tools/Relay.Tools/Matrix
rm -f Tests/Relay.Tools.Tests/Matrix/ProbeTests.cs
git config user.email a@b.c; git config user.name x; git add -A; git commit -qm base
r(){ sed -i -E "$3" $2; if git diff --quiet; then echo "NOT APPLIED | $1"; return; fi
 o=$(dotnet run -c Release --project Tools/Relay.Tools -- matrix check 2>&1); echo "### $1: pairs changed $(echo "$o"|grep -c '^before')"; echo "$o" | grep -E "error|no verdict|goes beyond|goes further|does not happen" | cut -c1-260 | awk '{c++; if(c<=4)print} END{print "  verdict lines:",c+0}'; git checkout -q .; }
r baseline $M/Pairs.cs '$ a // x'
r "dead may still release" $S/Casting/CastingStage.cs 's/if \(!hero.IsAlive \|\| !\(hero.Cast is ActiveCast cast\)\) continue;/if (!(hero.Cast is ActiveCast cast)) continue;/'
r "stun does not stop a cast" $S/Casting/CastingStage.cs 's/else if \(hero.Has\(StatusKind.Stun\) \&\& castTick/else if (castTick < 0 \&\& castTick/'
r "stun one tick longer" $S/Combat/CombatStage.cs 's/world.Tick \+ status.Ticks\)/world.Tick + status.Ticks + 1)/'
r "guard ignores where from" $S/Combat/CombatStage.cs 's/if \(!Angles.WithinHalfAngle\(open.Facing, hit.ToSource, guard.HalfAngleDegrees\)\) return false;//'
r "guard of one tick" $S/Heroes/Braum/BraumKit.cs 's/windowTicks: 6/windowTicks: 1/'
r "Shoulder stuns 90" $S/Heroes/Braum/BraumKit.cs 's/Stun, 0, ticks: 15/Stun, 0, ticks: 90/'
r "Shoulder stuns 10" $S/Heroes/Braum/BraumKit.cs 's/Stun, 0, ticks: 15/Stun, 0, ticks: 10/'
r "Rail slower" $S/Heroes/Kite/KiteKit.cs '/releaseTick: 24/s/speedMmPerSec: 20_000/speedMmPerSec: 15_000/'
r "arrow slower" $S/Heroes/Kite/KiteKit.cs 's/22_000/18_000/'
r "sweep 500" $S/Heroes/Braum/BraumKit.cs 's/damage: 155/damage: 500/'
echo "===== mutants of the tool, all matrix tests"
t(){ sed -i -E "$3" $M/$2; if git diff --quiet; then echo "NOT APPLIED | $1"; return; fi
 o=$(dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~MatrixTests&FullyQualifiedName!~Ready_for_six" 2>&1); echo "### $1: $(echo "$o" | grep -E '^(Passed|Failed)!|error CS' | head -1 | cut -c1-120) $(echo "$o" | grep -oE 'MatrixTests\.[A-Za-z_]+' | sort -u | tr '\n' ' ')"; git checkout -q .; }
t baseline Pairs.cs '$ a // x'
t "no cap of one whole button" Causes.cs 's/isBeside \&\& swing <= Math.Max\(All\(here, 0\), All\(here, 1\)\)/isBeside/'
t "together without same tick of death" Causes.cs 's/here.DeathOf\(0\) == here.DeathOf\(1\) \&\& here.DeathOf\(0\)/here.DeathOf(0)/'
t "stun counts as together by one side" Causes.cs 's/StunOf\(here, 0\) == StunOf\(here, 1\) \&\& //'
t "short stun threshold 12 to 7" Flags.cs 's/< 2 \* FeltTicks/< FeltTicks + 1/'
t "less is worse not for StunLeadsNowhere" Flags.cs 's/ or FlagKind.StunLeadsNowhere;/;/'
t "less is worse not for HitWithoutWarning" Flags.cs 's/kind is FlagKind.HitWithoutWarning or /kind is /'
t "guard cause is the attacker" Flags.cs 's/BlockCostsMore, blocker, m.Tick, worst, blocker/BlockCostsMore, blocker, m.Tick, worst, m.By/'
