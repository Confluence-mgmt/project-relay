export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/m.py <<'X'
import subprocess,re
P='Game/Packages/com.relay.core/Runtime/Sim/'
C=P+'Casting/CastingStage.cs';D=P+'Casting/Dashes.cs';K=P+'Combat/CombatStage.cs';A=P+'World/AbilityDef.cs'
M=[('guard stays open after a stun',C,'if (ability.Guard.HasValue) hero.Guard = null;',''),
('stun closes any guard',C,'if (ability.Guard.HasValue) hero.Guard = null;','hero.Guard = null;'),
('lowest id instead of first met',D,'if (found.HasValue && time >= first) continue;','if (found.HasValue) continue;'),
('last met wins',D,'if (found.HasValue && time >= first) continue;','if (found.HasValue && time < first) continue;'),
('dash hit without bonus',D,'hit.Damage, hero.AttackerBp,','hit.Damage, DamageFormula.FullBp,'),
('dash hit without rank',D,'attackerRank: hero.Rank','attackerRank: 0'),
('dash hit does not reveal',D,'CastingStage.AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);',''),
('no refusal',A,'if (dash is DashDef way && way.Hit.HasValue','if (dash is DashDef way && way.Hit.HasValue && cooldownTicks < 0'),
('refusal forgets the finisher',A,' || finisher?.LandsWithin(way.FirstTick, way.LastTick) == true',''),
('refusal without a dash hit',A,'if (dash is DashDef way && way.Hit.HasValue','if (dash is DashDef way && way.Ticks > 0'),
('LandsWithin rounds down',A,'FirstTick + EveryTicks - 1) / EveryTicks','FirstTick) / EveryTicks'),
('LandsWithin end open',A,'return next <= to;','return next < to;'),
('unstable sort',K,'            Sort(tick.Hits);','            tick.Hits.Sort((a, b) => Compare(a, b));'),
('equal ones swap',K,'Compare(hits[place - 1], hit) > 0','Compare(hits[place - 1], hit) >= 0'),
('brace only against heroes',K,'Braces.TakenBp(target, hit.ToSource, world.Tick)','(EntityIds.IsHero(hit.SourceId) ? Braces.TakenBp(target, hit.ToSource, world.Tick) : DamageFormula.FullBp)'),
('brace not against gates',K,'Braces.TakenBp(target, hit.ToSource, world.Tick)','(hit.CanBeBlocked ? Braces.TakenBp(target, hit.ToSource, world.Tick) : DamageFormula.FullBp)'),
('brace not against minions',K,'Braces.TakenBp(target, hit.ToSource, world.Tick)','(!EntityIds.IsMinion(hit.SourceId) ? Braces.TakenBp(target, hit.ToSource, world.Tick) : DamageFormula.FullBp)'),
('brace not against camps',K,'Braces.TakenBp(target, hit.ToSource, world.Tick)','(!EntityIds.IsCamp(hit.SourceId) ? Braces.TakenBp(target, hit.ToSource, world.Tick) : DamageFormula.FullBp)'),
]
def run(name):
    r=subprocess.run('dotnet test Tests/Relay.Sim.Tests --nologo',shell=True,capture_output=True,text=True); o=r.stdout+r.stderr
    fails=sorted(set(re.findall(r'Relay\.Sim\.Tests\.(\S+?)(?:\(.*?\))? \[FAIL\]',o)))
    print('##',name,'->',fails or re.findall(r'error .*|Passed!.*',o)[:2],flush=True); return o
o=run('CLEAN'); print('\n'.join(l for l in o.splitlines() if re.search(r'Expected:|Actual:|Exception',l)))
for n,f,a,b in M:
    s=open(f).read(); assert s.count(a)==1,(n,s.count(a))
    open(f,'w').write(s.replace(a,b)); run(n); open(f,'w').write(s)
X
python3 /tmp/m.py
