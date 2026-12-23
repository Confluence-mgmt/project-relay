cat > /tmp/m.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/'
M=[
('hp from the old snapshot','Match/UnitPose.cs','facing, now.Hp, now.Mode','facing, unit.Hp, now.Mode'),
('units out of sight stay','Match/UnitPose.cs','out UnitSnapshot now)) continue;','out UnitSnapshot now)) now = unit;'),
('homebound camp can be clicked','Match/UnitPose.cs','IsAlive && !IsGoingHome && Team','IsAlive && Team'),
('cancelled attack lands','Match/UnitFights.cs','attack.IsOut : !StillGoesOn(attack, newest.Match.Find(attack.UnitId))','attack.IsOut : false'),
('fights kept after rejoin','Match/MatchView.cs','            Fights = new UnitFights();\n            Panel','            Panel'),
('panel kept after rejoin','Match/MatchView.cs','            Panel.Forget();\n',''),
('ground of gate stays fallen','Match/MatchView.cs','            shapes.StandAll();\n',''),
('minimap y flipped','Draw/Minimap.cs','HalfHeight - (at.y - box.y)','-HalfHeight + (at.y - box.y)'),
('dead heroes on small map','Draw/Minimap.cs','if (!heroes[i].IsAlive) continue;',''),
('dead units on small map','Draw/Minimap.cs','if (!unit.IsAlive) continue;',''),
('small map dots mirrored','Draw/Minimap.cs','box.y + (HalfHeight - metres)','box.y + (HalfHeight + metres)'),
('small map click also attacks','Match/MatchView.cs','            pressed.RightClick = false;\n',''),
('old news for late joiner','Match/MatchPanel.cs','if (hasSeenStructures) Add','Add'),
('return stays after respawn','Match/MatchPanel.cs','            OwnReturn = null;\n            for','            for'),
('timer sides','Draw/MatchHud.cs','camp < Camps / 2 == (mine','camp >= Camps / 2 == (mine'),
('slam stays past its tick','Draw/UnitPainter.cs','if (now > slam.LandTick) return;',''),
('no MakeAll','Duel/DuelRules.cs','if (isMatch) map.MakeAll();',''),
('hero always beats unit','Duel/DuelInput.cs','if (units == null) return best;','if (units == null || best != EntityIds.None) return best;'),
('red minion drawn blue','Draw/UnitPainter.cs','own == Team.Blue ? roundRing','own == Team.Red ? roundRing'),
('camp jumps glide','Match/UnitPose.cs','LongestStepMetres = 0.6f','LongestStepMetres = 60f'),
('gate rubble missing: tower stays','Match/MatchView.cs','towers[structure].SetActive(false);',''),
('safe ring on everyone','Match/MatchView.cs','&& hero.IsImmune)',')'),
('shots never end','Match/UnitFights.cs','if (left.Length <= radius + step) return false;',''),
('bolt twice as fast','Match/UnitFights.cs','PerTick(camp.BoltMmPerSec)','PerTick(2 * camp.BoltMmPerSec)'),
('ring holder wrong','Draw/MatchHud.cs','(int?)panel.Phase.RingHolder ?? 2','(int?)panel.Phase.RingHolder + 1 ?? 2'),
('mark does not follow','Match/MatchView.cs','unit.Position, mark.TargetId','mark.At, mark.TargetId'),
('bar at full','Draw/UnitPainter.cs','width * left, 1f','width, 1f'),
('back of bar in front','Draw/UnitPainter.cs','new Vector3(0f, 0.05f, 0f)','new Vector3(0f, -0.05f, 0f)'),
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
