cat > /tmp/b.py <<'E'
import subprocess
S='Game/Packages/com.relay.core/Runtime/Sim/'; P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'; U='Game/Assets/Relay/Runtime/'
sim=('Tests/Relay.Sim.Tests','MiraTests|WorldStateTests'); net=('Tests/Relay.Protocol.Tests','Mystic'); srv=('Tests/Relay.Server.Tests','Mystic'); cl=('Tests/Relay.Client.Tests','MysticPrediction'); ui=('Tests/Unity/Relay.Game.CloudTests','MysticWindow')
B=[
('bolt heals through walls',sim,S+'Projectiles/HealingShots.cs',' || time > wall',''),
('stands on him',sim,S+'Casting/Beacons.cs','beside && IsTaken(at)','beside && IsTaken(at) && at.X > 99_999_999'),
('no flash',ui,U+'Draw/MysticPainter.cs','bool isThere = false;','bool isThere = true;'),
('client draws the way',cl,C+'OwnHero.cs','            if (!Ranges.InRange(_before, Me.Position, TickData.TeleportMm)) _before = Me.Position;\n',''),
('bots stay in it',('Tests/Relay.Tools.Tests','MiraBot'),S+'Bots/Whole/BotMystic.cs','if (!scene.Memory.LeavesField) continue;','if (scene.Memory.LeavesField || !scene.Memory.LeavesField) continue;'),
('bots never jump',('Tests/Relay.Tools.Tests','MiraBot'),S+'Bots/Whole/BotMystic.cs','(place - foe.Place).Length < ','(place - foe.Place).Length + 99_999_999 > '),
('attack over after the jump',sim,S+'Casting/Beacons.cs','if (hero.Order == OrderKind.Move)','if (hero.Order != OrderKind.None)'),
]
for n,(t,flt),f,a,b in B:
    s=open(f,newline='').read()
    if s.count(a)!=1: print('BREAK',n,'NOT APPLIED',s.count(a),flush=True); continue
    open(f,'w',newline='').write(s.replace(a,b))
    p=subprocess.run(['dotnet','test',t,'--filter',flt],capture_output=True,text=True)
    open(f,'w',newline='').write(s)
    k=[l.strip()[7:].split('.')[-1][:60] for l in p.stdout.splitlines() if l.startswith('  Failed ')]
    print('BREAK',n,'caught' if k else ('BUILD ERROR' if 'error CS' in p.stdout else 'SURVIVED'),k[:4],flush=True)
E
python3 -I /tmp/b.py
