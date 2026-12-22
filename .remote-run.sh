#!/usr/bin/env bash
export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/mut.py <<'XEOF'
import subprocess,sys,re,os
R='Game/Packages/com.relay.core/Runtime/Sim/'
P,C,E,H,K,A,F,CA=[R+x for x in('Projectiles/ProjectileStage.cs','Combat/CombatStage.cs','Combat/HeroEffects.cs','World/HeroState.cs','Heroes/Kite/KiteKit.cs','World/AbilityDef.cs','Replay/ReplayFile.cs','Casting/CastingStage.cs')]
D=R+'Casting/Dashes.cs'; Q=R+'Loop/Stages/Economy/EconomyStage.cs'
M=[
('shots hit structures',P,'!unit.IsAlive || unit.IsStructure ||','!unit.IsAlive ||'),
('camp share lost',P,', campBp: shot.Shot.CampBp',''),
('own move of units ignored',P,'Vec2 start = tick.SweptFrom(unit);','Vec2 start = unit.IsHero ? tick.SweptFrom(unit) : unit.Place;'),
('W clears next basic',CA,'                hero.Guard = new GuardWindow','                hero.NextBasic = null;\n                hero.Guard = new GuardWindow'),
('charge at wall lands',D,' && hasLeft)',')'),
('caught does not land',D,'if (!cast.DashStopped && isInTheAir[i]) Land','if (false) Land'),
('return keeps speed',Q,'                hero.SpeedBuff = null;\n',''),
('return keeps next',Q,'                hero.NextBasic = null;\n',''),
('replay without stopsAtBodies',F,'ReadDashHit(reader), reader.Flag())','ReadDashHit(reader), reader.Flag() && false)'),
None]
part,parts=int(sys.argv[1]),int(sys.argv[2])
def run():
    b=subprocess.run('dotnet build Tests/Relay.Sim.Tests -v q --nologo',shell=True,capture_output=True,text=True)
    if b.returncode: return 'BUILD '+' '.join(sorted(set(re.findall(r'error [^\[]*',b.stdout)))[:2])
    t=subprocess.run('timeout 400 dotnet test Tests/Relay.Sim.Tests --no-build --nologo',shell=True,capture_output=True,text=True).stdout
    f=sorted(set(re.findall(r'^\s*(?:Failed|\[FAIL\]) (?:Relay\.Sim\.Tests\.)?(\S+)',t,re.M)))
    return (f'{len(f)} failed: '+', '.join(f[:14])) if f else 'SURVIVED '+t.strip().split('\n')[-1]
if part==0: print('BASE',run(),flush=True)
for i,(n,file,a,b) in enumerate(M[:-1]):
    if i%parts!=part: continue
    s=open(file,newline='').read(); crlf='\r\n' in s; u=s.replace('\r\n','\n')
    if u.count(a)!=1: print('NOMATCH',n,u.count(a),flush=True); continue
    open(file,'w',newline='').write(u.replace(a,b)); print(f'MUT {n}:',run(),flush=True); open(file,'w',newline='').write(s)
XEOF
python3 /tmp/mut.py 0 1
