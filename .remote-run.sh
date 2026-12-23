export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/b.py <<"EOF"
import subprocess
S='Game/Assets/Relay/Runtime/Sound/';B=S+'SoundBook.cs';P=S+'SoundPlayer.cs';G=S+'SoundSigns.cs'
M=[('own ultimates',G,'|| foe.Team == me.Team) continue;',') continue;'),('no width',G,'aside > shot.WidthMm / 2000f + BodyMetres','aside > 99f'),('behind him',G,'along < 0f || ',''),('any reach',G,'along > reach + BodyMetres || ',''),
('told every frame',G,'            Note(castId);\n',''),('never deadly',G,'canKill ? Sound.DangerDeadly : Sound.DangerAimed','Sound.DangerAimed'),('always deadly',G,'canKill ? Sound.DangerDeadly : Sound.DangerAimed','Sound.DangerDeadly'),
('shots in the air',G,'if (left > 0f && ','if (left > 999f && '),('own seams',G,'seam.Team == me.Team || ',''),('far seams',G,'> wall.HurtsWithinMm / 1000f','> 50f'),('gate at others',G,'if (attack.TargetId != me)','if (attack.TargetId == 0)'),
('gate each shot',G,'if (isNew) Say','Say'),('own gates',G,'unit.Team == own.Team || ',''),('health each frame',G,'part < Little && !isLow','(part < Little || isLow)'),('dead in danger',G,'&& own.Hp > 0 ',''),
('sign pushed down',P,'def.Rank == 0 || ',''),('crit always',B,'row.Crit is Sound crit && WasCrit(hit)','row.Crit is Sound crit'),('item from fog',B,'if (heroes != null && Interpolation.TryFind(heroes, heroId, out HeroPose hero)) Play(Sound.ItemSign, hero.Position','if (heroes != null) Play(Sound.ItemSign, ear'),
('horn for all waves',G,'?.Rams > 0','?.Rams >= 0'),('smith rams forgotten',G,'            smithRams = Math.Max(','            smithRams = -1 + 0 * Math.Max('),('ping of theirs',G,' && LineUp.TeamOf(seat) == mine',''),('ping each frame',G,'now != null && now != pings[seat]','now != null'),('memory',G,'            int me = session.Client.HeroId;\n','            int me = session.Client.HeroId; GC.KeepAlive(new object());\n'),('horn in the middle',G,'newest.Tick < StartTicks','newest.Tick < 99999')]
import sys
k=int(sys.argv[1])
for n,(name,f,a,b) in enumerate(M):
    if n%2!=0 and name!='health each frame': continue
    s=open(f).read()
    if s.count(a)<1: print('BAD',name,flush=True); continue
    open(f,'w').write(s.replace(a,b,1)); o=subprocess.run(['timeout','300','dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','--filter','FullyQualifiedName~SoundTests'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]; x=[l.split('Failed ')[1].split(' [')[0][:60] for l in o.splitlines() if l.startswith('  Failed ')]
    print('COMPILE' if e else 'caught' if x else 'NOT CAUGHT',name,x[:2],(e or [''])[0][-120:],flush=True); open(f,'w').write(s)
EOF
python3 /tmp/b.py 0
