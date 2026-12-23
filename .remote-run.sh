export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
rm -f Tests/Relay.Sim.Tests/Combat/StepReview.cs
mkdir -p /tmp/dr; cat > Tests/Relay.Tools.Tests/Duel/ZzNumbers.cs <<'X'
using Relay.Tools; using Xunit; using Xunit.Abstractions;
namespace Relay.Tools.Tests { public class ZzNumbers { readonly ITestOutputHelper _o; public ZzNumbers(ITestOutputHelper o) => _o = o;
 [Theory] [InlineData(1)] [InlineData(4711)] [InlineData(90210)] public void N(int seed) { foreach (var x in DuelReport.Play(duels: 100, seed: (ulong)seed, isPractice: true)) _o.WriteLine($"DR seed {seed} {x} | seconds per large {x.PlayerSeconds / System.Math.Max(1, x.Large)} per snap {x.PlayerSeconds / System.Math.Max(1, x.Snaps)}"); } } }
X
nums(){ dotnet test Tests/Relay.Tools.Tests -c Release --logger "console;verbosity=detailed" --filter "FullyQualifiedName~ZzNumbers" 2>&1 | grep -E "DR |error CS" | sort -u | sed 's/^/  /'; }
echo "== now"; nums
python3 - <<"P"
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs';O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs';U='Game/Packages/com.relay.client/Runtime/Client/ShownUnits.cs'
muts=[
('archers step',C,'hero.Def.Basic.ProjectileSpeedMmPerSec > 0 || EntityIds.IsMinion(targetId)','EntityIds.IsMinion(targetId)'),
('after minions',C,'EntityIds.IsMinion(targetId) || EntityIds.IsCamp','EntityIds.IsCamp'),
('after camps',C,'EntityIds.IsCamp(targetId) || ',''),
('into bodies',C,'WouldTouch(now, next, other.Position, hero.Def.RadiusMm + other.Def.RadiusMm)) return null;','false) return null;'),
('dashers block',C,'!Dashes.IsInTheAir(other, world.Tick) && WouldTouch','WouldTouch'),
('dead block',C,'other != hero && other.IsAlive && !Dashes','other != hero && !Dashes'),
('touch away',C,'Separation.Overlap(next, body, reachMm) && (next - body).LengthSquared < (now - body).LengthSquared','Separation.Overlap(next, body, reachMm)'),
('gate ignored',C,'if (!Ranges.InRange(now, structure.Place, reach) && Ranges','if (false && Ranges'),
('own gate counts',C,'if (!structure.IsAlive || structure.Team == hero.Team) continue;','if (!structure.IsAlive) continue;'),
('fallen gate counts',C,'if (!structure.IsAlive || structure.Team == hero.Team) continue;','if (structure.Team == hero.Team) continue;'),
('inside ring stuck',C,'!Ranges.InRange(now, structure.Place, reach) && Ranges.InRange(next','Ranges.InRange(next'),
('corner search',C,'                place = next = tick.Terrain.SlideTo(now, next, hero.Def.RadiusMm);\n                if (next == now) return null;\n',''),
('corner stands',C,'place = next = tick.Terrain.SlideTo(now, next, hero.Def.RadiusMm);','return null;'),
('step in reach too',C,'inRange ? (Vec2?)null : hero.Windup.HasValue','inRange && !hero.Windup.HasValue ? (Vec2?)null : hero.Windup.HasValue'),
('lost: no step',C,'hero.Windup.HasValue ? StepAfter(world, tick, hero, id, hero.TargetSeenAt) : hero.TargetSeenAt','hero.Windup.HasValue ? (Vec2?)null : hero.TargetSeenAt'),
('lost: ends on arrival',C,'if (!hero.Windup.HasValue)\n                {','if (true)\n                {'),
('grace 349',C,'HeroReleaseGraceMm = 350','HeroReleaseGraceMm = 349'),
('no slow in step',C,'HeroEffects.WalkingSpeed(hero) / Simulation','hero.Def.MoveSpeedMmPerSec / Simulation'),
('client: old lost rule',O,'(own.MoveGoal == null || seen.Windup.HasValue)','own.MoveGoal == null'),
('client: always hero',O,'EntityIds.IsHero(_targetId) ? ShownUnits.Gone : ShownUnits.GoneUnit','ShownUnits.Gone'),
('client: old seen place',O,'own.MoveGoal ?? _targetSeenAt','_targetSeenAt'),
('client: name of gone unit',U,'id == GoneUnit ? EntityIds.None : ',''),
]
def run(p,f):
    q=subprocess.run(['dotnet','test',p,'-c','Release','--filter',f],capture_output=True,text=True); return q.returncode,q.stdout+q.stderr
for n,f,a,b in muts:
    raw=open(f,'rb').read(); s=raw.decode('utf-8-sig').replace('\r\n','\n')
    if s.count(a)<1: print('NOT FOUND',n,flush=True);continue
    open(f,'w').write(s.replace(a,b,1)); res=[]
    for p,flt in [('Tests/Relay.Sim.Tests','FullyQualifiedName~Tests.Combat|FullyQualifiedName~Tests.Heroes|FullyQualifiedName~Tests.Loop|FullyQualifiedName~Tests.Casting'),('Tests/Relay.Client.Tests','FullyQualifiedName~Tests')]:
        c,o=run(p,flt)
        if 'error CS' in o: res.append('BUILD '+re.findall(r'error CS\d+[^\[]*',o)[0][:120]); break
        if c: res+=sorted({x.split('.')[-1].split('(')[0] for x in re.findall(r'Failed ([\w.]+)',o)}-{''})
    print('caught' if res else 'SURVIVED',n,'|',', '.join(res)[:170],flush=True)
    open(f,'wb').write(raw)
P
F=Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs; cp $F /tmp/O
echo "== client with the old lost rule"; sed -i 's/(own.MoveGoal == null || seen.Windup.HasValue)/own.MoveGoal == null/' $F; nums; cp /tmp/O $F
echo "== old replay seeds with the new rules"
sed -i 's/RandomWithCasts(105, /RandomWithCasts(42, /' Tests/Relay.Sim.Tests/Heroes/Jinwoo/JinwooTests.cs; sed -i 's/RandomWithCasts(5, /RandomWithCasts(4, /' Tests/Relay.Sim.Tests/Heroes/Kite/KiteTests.cs
dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName~andom_play" 2>&1 | grep -E "Failed |Assert|Expected|Actual|Not found|Error Message|Tests.cs:line|error CS" | cut -c1-260 | head -24
echo "== before the ticket"
git fetch -q --depth=1 https://github.com/Confluence-mgmt/project-relay e20e7cc0424a6bc944b85ae2a91320096be06ef8
for f in Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs Game/Packages/com.relay.client/Runtime/Client/ShownUnits.cs; do git show FETCH_HEAD:$f > $f; done; nums
