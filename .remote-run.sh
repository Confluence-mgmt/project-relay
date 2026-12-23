export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/m73.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'
V,F,P,U,H,D,I,S=R+'Match/MatchView.cs',R+'Match/UnitFights.cs',R+'Match/MatchPanel.cs',R+'Match/UnitPose.cs',R+'Draw/MatchHud.cs',R+'Draw/UnitPainter.cs',R+'Duel/DuelInput.cs',R+'Duel/DuelScreen.cs'
M=[('none',V,'',''),
('gates come not back',V,'foreach (GameObject tower in towers) tower.SetActive(true);',''),
('fallen gate stays drawn',V,'towers[structure].SetActive(false);',''),
('fallen gate stops shots',V,'shapes.Fall(structure);',''),
('small map attacks',V,'pressed.RightClick = false;\n            pressed.WalkTo = place;','pressed.Cursor = place;'),
('shot leaves early',F,'now < attack.LandTick) continue','now < attack.LandTick - 3) continue'),
('cancelled attack lands',F,'!StillGoesOn(attack, newest.Match.Find(attack.UnitId))','false'),
('late blow lost',F,'isPast ? attack.IsOut :','isPast ? true :'),
('bolt follows',F,'null, EntityIds.None, unit.Position','null, attack.TargetId, unit.Position'),
('gold is added up',P,'public int Gold => match.Gold;','public int Gold => match.Gold + Gain;'),
('old falls are news',P,'if (hasSeenStructures) Add','if (true) Add'),
('news twice',P,'fallen.Contains(match.Units[i].Id)) continue','false) continue'),
('news newest first',P,'news.Add((line, seconds));','news.Insert(0, (line, seconds));'),
('hp of the old snapshot',U,'facing, now.Hp, now.Mode','facing, unit.Hp, now.Mode'),
('glides over the map',U,'.Length <= LongestStepMetres * (after.Tick - before.Tick)','.Length <= 1000f'),
('gone ones stay',U,'out UnitSnapshot now)) continue;','out UnitSnapshot now)) now = unit;'),
('home goer can be clicked',U,'IsAlive && !IsGoingHome && Team != team','IsAlive && Team != team'),
('friend can be clicked',U,'!IsGoingHome && Team != team','!IsGoingHome'),
('bar for the home goer',D,'if (unit.IsAlive && !unit.IsGoingHome) DrawBar(unit);','if (unit.IsAlive) DrawBar(unit);'),
('slam circle too small',D,'float reach = numbers.ReachMm / 1000f, done','float reach = numbers.ReachMm / 1200f, done'),
('timers on the wrong side',H,'bool isOurs = camp < Camps / 2','bool isOurs = camp >= Camps / 2'),
('no word on recall',S,'hud.Say(NoRecall)','hud.Forget()'),
('map without gates made',R+'Duel/DuelRules.cs','if (isMatch) map.MakeAll();',''),
('text made anew',R+'Match/MatchText.cs','if (number == key) return text;','')]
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
