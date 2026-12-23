dotnet test Tests/Unity/Relay.Game.CloudTests --nologo 2>&1 | grep -A14 "\[FAIL\]\|^  Failed \|error\|^Passed!\|^Failed!\|minions:" | head -90
dotnet build Relay.slnx --nologo -v q 2>&1 | grep -E "error|warn|Elapsed" | sort -u | head -20
python3 - <<"X"
import subprocess,re
G='Game/Assets/Relay/Runtime/'
B=[
('recall rule',G+'Duel/Interpolation.cs','to >= start + RecallStage.ChannelTicks) return false;','to < 0) return false;'),
('recall rule too eager',G+'Duel/Interpolation.cs',' && to >= start + RecallStage.ChannelTicks) return',') return'),
('same start',G+'Duel/Interpolation.cs','next.RecallStartTick != start &&','next.RecallStartTick == null &&'),
('cap away',G+'Duel/Interpolation.cs','LongestWayMetres = 6f','LongestWayMetres = 600f'),
('cap low',G+'Duel/Interpolation.cs','LongestWayMetres = 6f','LongestWayMetres = 4f'),
('life',G+'Duel/Interpolation.cs','if (hero.Hp > 0 != next.Hp > 0) return false;',''),
('B in a duel',G+'Duel/DuelInput.cs','pressed.Recall && newest?.Match != null','pressed.Recall'),
('B unsent',G+'Duel/DuelInput.cs','isRunning && client.Recall()','isRunning'),
('skill sign',G+'Duel/WaitingSkill.cs',' || verb == Verb.Recall) return;',') return;'),
('order unheard',G+'Duel/DuelScreen.cs','if (mark.IsTaken) match.Recall.Ordered(mark.Verb);',''),
('end unsaid',G+'Duel/DuelScreen.cs','if (match.Recall.TryTakeEnd(out string end)) hud.Say(end);',''),
('all recalls mine',G+'Match/RecallShow.cs',' || told.UnitId != ownHeroId) return;',') return;'),
('any blow',G+'Match/RecallShow.cs','hurtOn == told.Tick ? hurtBy','hurtOn >= 0 ? hurtBy'),
('blow on others',G+'Match/RecallShow.cs','!isHurt || happened.TargetId != ownHeroId','!isHurt'),
('shield',G+'Match/RecallShow.cs','|| happened.Kind == SimEventKind.ShieldDamaged',''),
('refused skill',G+'Match/RecallShow.cs','if (!AbilitySlots.Of(verb).HasValue) order','order'),
('allocates',G+'Match/RecallShow.cs','PartOf(start, now));\n        }','PartOf(start, now)); name.Of(-(long)(now * 1000), s => new string((char)120, 4000));\n        }'),
('fill',G+'Match/RecallShow.cs','(now - startTick) / RecallStage.ChannelTicks','(now - startTick) / 180'),
('no small bar',G+'Draw/DuelHud.cs','bar.RecallStartTick is int start','bar.RecallStartTick is int start && isOwn'),
('gone home',G+'Match/MatchText.cs','told.Amount == 1 && !isMe ?','told.Amount == 1 ?'),
('forget',G+'Match/RecallShow.cs','order = verb == Verb.Recall ? (Verb?)null : verb;','order = verb;'),
('old server','scripts/play-duel.ps1',"-match ([regex]::Escape($Option) + '\\b')","-match [regex]::Escape($Option)"),
]
for name,f,a,b in B:
    s=open(f,newline='').read()
    if s.count(a)!=1: print('NOT FOUND',name,s.count(a)); continue
    open(f,'w',newline='').write(s.replace(a,b))
    r=subprocess.run('dotnet test Tests/Unity/Relay.Game.CloudTests --nologo',shell=True,capture_output=True,text=True).stdout
    open(f,'w',newline='').write(s)
    fails=re.findall(r'^  Failed (.+?) \[',r,re.M)
    print(('CAUGHT ' if fails else 'BUILD? ' if 'Passed!' not in r else 'SURVIVED ')+name,fails[:4],flush=True)
X
