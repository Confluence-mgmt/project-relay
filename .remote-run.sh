export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/br.py <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/'
R=C+'Casting/Ramparts.cs'; T=C+'Navigation/RampartTerrain.cs'; W=C+'World/WorldState.cs'; A=C+'World/Rampart.cs'; S=C+'World/TeamSight.cs'; M=C+'Movement/MovementStage.cs'
B_=C+'Casting/Blocks.cs'; CB=C+'Combat/CombatStage.cs'; G=C+'Casting/CastingStage.cs'; L=C+'Loop/Stages/Lanes/LaneMarch.cs'; P=C+'Projectiles/ProjectileStage.cs'; SM=C+'Loop/Stages/Smith/SmithStage.cs'
V='Server/Relay.Server/TeamView.cs'; O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; Q='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; K=C+'Casting/KeptCasts.cs'
SIM=('Tests/Relay.Sim.Tests','Rampart|BraumTests|Smith|WorldState|KeptCast|CastingTests|LaneMarch|Visibility'); CL=('Tests/Relay.Client.Tests','rampart'); SV=('Tests/Relay.Server.Tests','Visibility'); PR=('Tests/Relay.Protocol.Tests','')
X=[
('fountain forgotten',R,'Covers(field.Fountain(Team.Red), FountainRules.RadiusMm)','false',SIM),
('waves leave the road',L,'p => LaneGround.Allows(field, road, p)','null',SIM),
('everybody knows of it',T,'(team == Team.Blue ? _blueSees : _redSees)[i]','true',SIM),
('the other team knows',T,'(team == Team.Blue ? _blueSees : _redSees)[i]','(team == Team.Red ? _blueSees : _redSees)[i]',SIM),
('blue fountain',R,'Covers(field.Fountain(Team.Blue), FountainRules.RadiusMm)','false',SIM),
]
for name,f,a,b,(proj,flt) in X:
    s=open(f).read()
    if s.count(a)!=1: print('BAD',s.count(a),name,flush=True); continue
    open(f,'w').write(s.replace(a,b))
    cmd=['dotnet','test',proj]+(['--filter','|'.join('FullyQualifiedName~'+x for x in flt.split('|'))] if flt else [])
    try: o=subprocess.run(cmd,capture_output=True,text=True,timeout=400).stdout
    except subprocess.TimeoutExpired: o='  Failed TIMEOUT ['
    open(f,'w').write(s)
    fails=sorted(set(re.findall(r'^  Failed (?:\S+\.)?(\w+)',o,re.M)))
    print(name,'->','COMPILE '+re.search(r'error CS.*',o).group(0)[:120] if 'error CS' in o else (', '.join(fails[:5])+f' ({len(fails)})' if fails else 'SURVIVES'),flush=True)
P
python3 /tmp/br.py
