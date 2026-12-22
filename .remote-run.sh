export PATH=$HOME/.dotnet:/opt/dotnet:$PATH
cat > /tmp/m.py <<"Q"
import subprocess
S='Game/Packages/com.relay.core/Runtime/Sim/'; C='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'
M=[
('no distance limit',S+'Movement/Landings.cs','distance > dash.DistanceMm || ',''),
('last charge catches',S+'Casting/Dashes.cs','isPhantom[met] && !(caughtAt[met] <= time)','isPhantom[met]'),
('unit block does not free',S+'Combat/CombatStage.cs','if (target.Cast is ActiveCast cast && cast.Slot','if (EntityIds.IsHero(hit.SourceId) && target.Cast is ActiveCast cast && cast.Slot'),
('no hash of disabled',S+'World/CastState.cs','            hasher.Add(DisabledUntil);\n',''),
('airborne are bodies',S+'Movement/MovementStage.cs','living.FindAll(h => !Dashes.IsInTheAir(h, world.Tick))','living.FindAll(h => true)'),
('root/stun does not land',S+'Casting/Dashes.cs','if (ability.Dash is DashDef dash && !cast.DashStopped && castTick','if (false && ability.Dash is DashDef dash && !cast.DashStopped && castTick'),
('caught does not land',S+'Casting/Dashes.cs','if (!cast.DashStopped && isInTheAir[i]) Land','if (false) Land'),
('wall stop does not land',S+'Casting/Dashes.cs','if (isOver || !isInTheAir[i]) Land','if (!isInTheAir[i]) Land'),
('last step does not land',S+'Casting/Dashes.cs','if (isOver || !isInTheAir[i]) Land','if (isOver) Land'),
('client no slide',C,' ?? SlideOf(hero, way, earlier.Tick, snapshot.Tick)',''),
('stun keeps guard',S+'Casting/CastingStage.cs','if (ability.Guard.HasValue) hero.Guard = null;',';'),
]
subprocess.run('git clean -fdq Tests',shell=True)
D='Tests/Relay.Tools.Tests/Duel/DuelReportTests.cs'; d=open(D).read()
open(D,'w').write(d.replace('seed: 1, isPractice: true);\n            var output','seed: ulong.Parse(Environment.GetEnvironmentVariable("SD") ?? "1"), isPractice: true);\n            text0 = DateTime.Now; var output',1).replace('        [Fact]\n        public void Three','        static DateTime text0;\n        [Fact]\n        public void Three',1).replace('            var again =','            File.AppendAllText("/tmp/duel.txt", text);\n            var again =',1))
print(subprocess.run('dotnet build Tests/Relay.Tools.Tests --nologo -v q | tail -4',shell=True,capture_output=True,text=True).stdout)
for sd in (1,101,201,301,1000,2000,3000,4000):
    r=subprocess.run(f'rm -f /tmp/duel.txt; SD={sd} dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter Three_delays; cat /tmp/duel.txt',shell=True,capture_output=True,text=True).stdout
    print('DUEL100',sd,' | '.join(l.strip() for l in r.split('\n') if '140 ms' in l or 'Passed!' in l or 'Failed!' in l)[:420],flush=True)
open(D,'w').write(d)
for n,f,a,b in M:
    s=open(f).read()
    if s.count(a)!=1: print('SKIP',n,s.count(a)); continue
    open(f,'w').write(s.replace(a,b)); out=''
    for p,flt in (('Relay.Sim.Tests','Casting|FullyQualifiedName~Heroes|FullyQualifiedName~Movement|FullyQualifiedName~Replay'),('Relay.Client.Tests','Client'),('Relay.Tools.Tests','Matrix')):
        t=subprocess.run(f'dotnet test Tests/{p} --nologo --filter "FullyQualifiedName~{flt}"',shell=True,capture_output=True,text=True).stdout
        fl=[l.strip()[7:100] for l in t.split('\n') if l.strip().startswith('Failed Relay')]
        if not fl and 'Passed!' not in t: out+=' BUILD '+''.join([l for l in t.split('\n') if 'error' in l][:1])[-200:]; break
        out+=f' {p}:{len(fl)}{fl[:3]}'
        if fl: break
    open(f,'w').write(s); print('MUT',n,'->',out,flush=True)
Q
python3 /tmp/m.py
