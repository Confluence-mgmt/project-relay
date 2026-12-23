export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/b.py <<'P'
import subprocess,re
b='Game/Packages/com.relay.core/Runtime/Sim/'
D=b+'Casting/Dashes.cs'; L=b+'Movement/Landings.cs'; M=b+'Movement/MovementStage.cs'; P=b+'Projectiles/ProjectileStage.cs'
C='Tests/Relay.Sim.Tests/Casting/CastingTests.cs'
F='FullyQualifiedName~CastingTests|FullyQualifiedName~DashTests|FullyQualifiedName~KiteTests|FullyQualifiedName~BraumTests|FullyQualifiedName~JinwooTests'
def run(f):
    o=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','--filter',f],capture_output=True,text=True).stdout
    return ('BUILD' if 'error CS' in o else '')+' '.join(sorted(set(x.split('.')[-1] for x in re.findall(r'^  Failed (\S+)',o,re.M)))), re.search(r'Passed:\s+\d+',o)
print('FULL',run('FullyQualifiedName~Relay'),flush=True)
o=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~Random_play|FullyQualifiedName~SimulationTests|FullyQualifiedName~A_charge_in'],capture_output=True,text=True).stdout
print('\n'.join(l for l in o.split('\n') if re.search(r'^  Failed|Expected|Actual|gap',l)),flush=True)
for seed in range(1,9):
    s=open(C).read(); open(C,'w').write(s.replace('RandomStream(83,',f'RandomStream({seed},'))
    o=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~Nobody_jumps'],capture_output=True,text=True).stdout
    open(C,'w').write(s); i=o.find('jumps:'); print('SEED',seed,'ok' if 'Passed!' in o else o[i-6:i+900],flush=True)
B=[('hasLeft always',D,'bool hasLeft = !isFirstStep || hero.Position != starts[i];','bool hasLeft = true;'),
('hasLeft only moved',D,'bool hasLeft = !isFirstStep || hero.Position != starts[i];','bool hasLeft = hero.Position != starts[i];'),
('charge minds foes',L,'dash.Hit.HasValue ? standing.FindAll(h => h.Team == hero.Team) : standing','standing'),
('charge minds nobody',L,'dash.Hit.HasValue ? standing.FindAll(h => h.Team == hero.Team) : standing','dash.Hit.HasValue ? new List<HeroState>() : standing'),
('no sides',L,'            if (place != end) return place;','            return place;'),
('sides longest',L,'wayAcross <= wayUpright','wayAcross > wayUpright'),
('upright down',L,'new Vec2(0, 1)','new Vec2(0, -1)'),
('across same for both',L,'hero.Team == Team.Blue ? 1 : -1','1'),
('charging ignored',L,'var inTheWay = charging.FindAll(h => h.Team != hero.Team);','var inTheWay = new List<HeroState>();'),
('charging friends too',L,'var inTheWay = charging.FindAll(h => h.Team != hero.Team);','var inTheWay = charging.FindAll(h => h != hero);'),
('time default',D,'ends[met], time), time, status','ends[met], time), default, status'),
('own move of units ignored',P,'Vec2 start = tick.SweptFrom(unit);','Vec2 start = unit.IsHero ? tick.SweptFrom(unit) : unit.Place;'),
]
for n,f,a,c in B:
    s=open(f).read(); assert s.count(a)==1,(n,s.count(a))
    open(f,'w').write(s.replace(a,c)); print(n,'->',run(F),flush=True); open(f,'w').write(s)
s=open(M).read(); l='            Landings.Resolve(tick.Landing, bodies, living.FindAll(h => Dashes.IsCharging(h, world.Tick)), terrain);\n'; assert l in s
q='            var places = Separation'
open(M,'w').write(s.replace(l,'').replace(q,l+q)); print('after the walk ->',run(F),flush=True); open(M,'w').write(s)
P
python3 /tmp/b.py
