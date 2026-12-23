export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/m73.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'
V,F,P,U,H,D,I,S=R+'Match/MatchView.cs',R+'Match/UnitFights.cs',R+'Match/MatchPanel.cs',R+'Match/UnitPose.cs',R+'Draw/MatchHud.cs',R+'Draw/UnitPainter.cs',R+'Duel/DuelInput.cs',R+'Duel/DuelScreen.cs'
M=[('none',V,'',''),
('bolt from the drawn camp',F,'if (attack.Aimed is UnitSnapshot aimed)','if (attack.IsTold && DrawnUnits.TryFind(units, attack.UnitId, out UnitPose old) && attack.Aimed is UnitSnapshot aimed && (aimed = new UnitSnapshot(old.Id, old.Kind, null, old.Position.ToMap(), Direction.From(old.Facing.ToWay()), 1, null, old.Camp)).Id > 0)'),
('bolt starts late at its origin',F,'TryFly(shot, (float)(now - attack.LandTick)','TryFly(shot, 0f'),
('bolt long after',F,'attack.IsOut || attack.IsTold && attack.Aimed == null : ','attack.IsOut : '),
('slam where it is drawn',D,'MapPoint.From(told.Value.Position), slam','unit.Position, slam'),
('slam past its tick',D,'if (now > slam.LandTick) return;',''),
('core never closed',P,'if (unit.Kind != UnitKind.Core) return false;','return false;'),
('core always closed',P,'&& match.Units[i].Hp == 0) return false;','&& match.Units[i].Hp < 0) return false;'),
('other team opens it',P,'match.Units[i].Kind == UnitKind.Gate && match.Units[i].Team == unit.Team && match.Units[i].Hp == 0','match.Units[i].Kind == UnitKind.Gate && match.Units[i].Hp == 0'),
('dots mirrored',R+'Draw/Minimap.cs','(HalfHeight - metres) / (2f * HalfHeight)','(HalfHeight + metres) / (2f * HalfHeight)'),
('dead units on the map',R+'Draw/Minimap.cs','if (!unit.IsAlive) continue;',''),
('dead heroes on the map',R+'Draw/Minimap.cs','if (!heroes[i].IsAlive) continue;',''),
('small map also attacks',V,'pressed.RightClick = false;\n',''),
('fights kept',V,'            Fights = new UnitFights();\n            Panel','            Panel'),
('map without its ways',R+'Duel/DuelRules.cs','if (map.Field != null) map.MakeAll();',''),
('ring on another one',V,'mouse.Cursor, units);','mouse.Cursor + new MapPoint(0.4f, 0f), units);'),
('ring under the small map',V,' || Panel.IsMatch && Minimap.TryRead(view, mouse.Mouse, out _)',''),
('failure thrown for ever',S,'                loading = null;\n',''),
('join after a failure',S,'            if (hasFailed) return;\n','')]
for name,f,a,b in M:
    src=open(f).read()
    if a and src.count(a)!=1: print('BAD',name,src.count(a)); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --logger "console;verbosity=normal"',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    fails=sorted(set(re.findall(r'^\s+Failed (\w+)',r,re.M)))
    print(name,'->',fails or re.findall(r'error CS\d+[^\n]*',r)[:1] or ('SURVIVED' if p.returncode==0 else r[-200:]),flush=True)
    if name=='none': print(re.findall(r'no minions:[^\n]*',r)[:1])
    open(f,'w').write(src)
P
python3 -I /tmp/m73.py
