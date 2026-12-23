cat > /tmp/m.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'
M=[
('fights kept after rejoin','Match/MatchView.cs','            Fights = new UnitFights();\n            Panel','            Panel'),
('dead heroes on small map','Draw/Minimap.cs','if (!heroes[i].IsAlive) continue;',''),
('dead units on small map','Draw/Minimap.cs','if (!unit.IsAlive) continue;',''),
('small map dots mirrored','Draw/Minimap.cs','box.y + (HalfHeight - metres)','box.y + (HalfHeight + metres)'),
('small map click also attacks','Match/MatchView.cs','            pressed.RightClick = false;\n',''),
('slam stays past its tick','Draw/UnitPainter.cs','if (now > slam.LandTick) return;',''),
('no MakeAll','Duel/DuelRules.cs','if (map.Field != null) map.MakeAll();',''),
('safe ring on everyone','Match/MatchView.cs','&& hero.IsImmune)',')'),
('ring holder wrong','Draw/MatchHud.cs','(int?)panel.Phase.RingHolder ?? 2','(int?)panel.Phase.RingHolder + 1 ?? 2'),
('mark does not follow','Match/MatchView.cs','unit.Position, mark.TargetId','mark.At, mark.TargetId'),
('back of bar in front','Draw/UnitPainter.cs','new Vector3(0f, 0.05f, 0f)','new Vector3(0f, -0.05f, 0f)'),
('NEW bolt never waits','Match/UnitFights.cs','if (attack.IsTold && attack.Aimed == null) continue;',''),
('NEW bolt aimed early','Match/UnitFights.cs','newest.Tick > land ? unit','newest.Tick > 0 ? unit'),
('NEW ring ignores minimap','Match/MatchView.cs','|| Panel.IsMatch && Minimap.TryRead(view, mouse.Mouse, out _)',''),
('NEW closed core forever','Match/MatchPanel.cs','&& match.Units[i].Hp == 0) return false;','&& match.Units[i].Hp < 0) return false;'),
('NEW join without a map','Duel/DuelScreen.cs','if (hasFailed) return;',''),
]
def t():
    p=subprocess.run(['dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','-v','q','--filter','FullyQualifiedName~Match|FullyQualifiedName~Window'],capture_output=True,text=True)
    o=p.stdout+p.stderr
    f=re.findall(r'Failed (\w+)',o)
    if 'error CS' in o: return 'BUILD '+re.search(r'error CS.*',o).group(0)[:150]
    return 'SURVIVED' if p.returncode==0 else 'killed by '+','.join(f[:4])
print('base',t(),flush=True)
for n,f,a,b in M:
    s=open(R+f).read()
    if s.count(a)<1: print(n,'NOT FOUND');continue
    open(R+f,'w').write(s.replace(a,b,1))
    print(n,'->',t(),flush=True)
    open(R+f,'w').write(s)
P
python3 /tmp/m.py
