cat > /tmp/b.py <<'E'
import subprocess
P='Game/Packages/com.relay.core/Runtime/Sim/'; Q='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'
S='Tests/Relay.Sim.Tests'; F='Sable|AreaAndShield|GroundAnswer|WorldStateTests'
A=P+'World/GroundArea.cs'; G=P+'Casting/GroundAreas.cs'; W=P+'World/WorldState.cs'; K=P+'Heroes/Sable/SableKit.cs'
CL=('Tests/Relay.Client.Tests','PredictionTests'); SV=('Tests/Relay.Server.Tests','VisibilityTests'); PR=('Tests/Relay.Protocol.Tests','MessageTests'); SI=(S,F)
M=[
('works before release',A,'IsReleased && Def.WorksOn','Def.WorksOn',SI),
('off the map',G,'while (far > 0 && !Crossroads','while (false && !Crossroads',SI),
('camp share forgotten',G,', campBp: area.Def.CampBp','',SI),
('stays after a stun in the windup',W,'return area.IsReleased || area.CastId == 0 || owner?.Cast?.CastId == area.CastId;','return true;',SI),
('shield without power',P+'Combat/CombatStage.cs','target.AmountOf(shield.AmountId, shield.Amount)','shield.Amount',SI),
('who stands in it is not told',P+'World/TeamSight.cs','hero.IsAlive && area.Contains(hero.Position)) return true;','false) return true;',SV),
('own team is not told',P+'World/TeamSight.cs','if (area.Team == team) return true;','',SV),
('client: never lets go',G,'Release(world, hero, cast.CastId);\n            foreach','                    ;\n            foreach',CL),
('kit order: E uses echo first',P+'Replay/ReplayFile.cs','writer.Flag(guard.Shield.HasValue);','writer.Flag(false);',SI),
]
for name,f,a,b,(proj,flt) in M:
    s=open(f).read()
    if s.count(a)<1: print('NOT FOUND',name,flush=True); continue
    open(f,'w').write(s.replace(a,b,1))
    r=subprocess.run(['dotnet','test',proj,'--filter','|'.join('FullyQualifiedName~'+x for x in flt.split('|'))],capture_output=True,text=True)
    out=r.stdout+r.stderr
    fails=[l.strip().split(' [')[0].split('.')[-1] for l in out.split('\n') if l.strip().startswith('Failed ')]
    if 'error CS' in out: print('NO BUILD',name,[l for l in out.split('\n') if 'error CS' in l][0][:200],flush=True)
    else: print('SURVIVED' if not fails else 'caught',name,fails[:4],flush=True)
    open(f,'w').write(s)
E
python3 /tmp/b.py
