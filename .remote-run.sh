export PATH=$HOME/.dotnet:/opt/dotnet:$PATH
cat > /tmp/m.py <<'Q'
import subprocess,sys
S='Game/Packages/com.relay.core/Runtime/Sim/'
C='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'
M=[
('landing ignores walls',S+'Movement/Landings.cs',' && terrain.FitsAlong(end, place, hero.Def.RadiusMm)',''),
('tie the other way',S+'Movement/Landings.cs','way < best)))','way > best)))'),
('no distance limit',S+'Movement/Landings.cs','distance > dash.DistanceMm || ',''),
('spare 0',S+'Movement/Landings.cs','SpareMm = 2','SpareMm = 0'),
('remainder kept',S+'Movement/Landings.cs','                hero.MoveRemainder = default;\n',''),
('charge does not count for the others',S+'Movement/Landings.cs','if (dash.Hit.HasValue) standing.Add(hero);',';'),
('stunned dash does not land',S+'Casting/CastingStage.cs','if (ability.Dash is DashDef dash && !dash.StopsAtBodies','if (false && ability.Dash is DashDef dash && !dash.StopsAtBodies'),
('stunned slide lands too',S+'Casting/CastingStage.cs','!dash.StopsAtBodies && !cast.DashStopped && castTick','!cast.DashStopped && castTick'),
('falling sees dashers',S+'Casting/CastingStage.cs','h.IsAlive && !Dashes.IsInTheAir(h, world.Tick)','h.IsAlive'),
('charge does not catch',S+'Casting/Dashes.cs','if (!(caughtAt[i] is ImpactTime time)) continue;','continue;\n#pragma warning disable\nImpactTime time = default;'),
('last charge catches',S+'Casting/Dashes.cs','isPhantom[met] && !(caughtAt[met] <= time)','isPhantom[met]'),
('slide stops at dashers',S+'Casting/Dashes.cs',': isPassing[i])) continue;',': false)) continue;'),
('recovery not from contact',S+'World/CastState.cs','StartTick is','StartTick is') ,
('recovery not from contact',S+'World/CastState.cs','Slot, now - dash.LastTick, Aim','Slot, StartTick, Aim'),
('attack keeps brace',S+'Combat/CombatStage.cs','            hero.Cast = null; // an attack','            // an attack'),
('minion block does not free',S+'Combat/CombatStage.cs','if (target.Cast is ActiveCast cast && cast.Slot','if (EntityIds.IsHero(hit.SourceId) && target.Cast is ActiveCast cast && cast.Slot'),
('kept without charge check',S+'Casting/CastingStage.cs','(disabledUntil > 0 && state.Charges > 0)','(disabledUntil > 0)'),
('kept 5 ticks',S+'Casting/CastingStage.cs',': world.Tick + BufferTicks))',': world.Tick + BufferTicks + 1))'),
('no hash of disabled',S+'World/CastState.cs','            hasher.Add(DisabledUntil);\n',''),
('no hash of slide',S+'World/AbilityDef.cs','            hasher.Add(StopsAtBodies);\n',''),
('client root forgotten',C,' || (status == StatusKind.Root && slot == AbilitySlot.E);',';'),
('client disabledUntil 0',C,'kept.Order.Aim, disabledUntil)','kept.Order.Aim, 0)'),
]
subprocess.run('rm -f Tests/Relay.Sim.Tests/Casting/RevProbe.cs Tests/Relay.Tools.Tests/Duel/RevSnaps.cs',shell=True)
seen=set()
for n,f,a,b in M:
    s=open(f).read()
    if a==b: continue
    if s.count(a)!=1: print('SKIP',n,s.count(a)); continue
    open(f,'w').write(s.replace(a,b))
    out=''
    for p,flt in (('Relay.Sim.Tests','Casting|FullyQualifiedName~Heroes|FullyQualifiedName~Movement|FullyQualifiedName~Replay'),('Relay.Client.Tests','Client'),('Relay.Tools.Tests','Matrix')):
        r=subprocess.run(f'dotnet test Tests/{p} --nologo --filter "FullyQualifiedName~{flt}"',shell=True,capture_output=True,text=True)
        t=r.stdout
        if ' error ' in t and 'Failed' not in t: out+=' BUILD '+[l for l in t.split('\n') if ' error ' in l][0][-150:]; break
        fl=[l.strip()[7:90] for l in t.split('\n') if l.strip().startswith('Failed Relay')]
        out+=f' {p}:{len(fl)}{fl[:4]}'
        if fl: break
    open(f,'w').write(s)
    print('MUT',n,'->',out,flush=True)
Q
python3 /tmp/m.py
