import subprocess,sys
S='Game/Assets/Relay/Runtime/Sound/';B=S+'SoundBook.cs';P=S+'SoundPlayer.cs';X=S+'SoundMix.cs';H='Game/Assets/Relay/Runtime/Heroes/HeroStage.cs';D='Game/Assets/Relay/Runtime/Duel/DuelScreen.cs'
M=[('BASE',B,'Another match.','Another  match.'),
('hits before the word',B,'if (row.Hit > 0) continue;','if (false && row.Hit > 0) continue;'),
('break off does nothing',B,'            player.Stop(OwnerOf(heroId, false));\n',''),('flight not taken back',B,'            player.Stop(OwnerOf(heroId, true), isPlayingToo: false);\n',''),
('stand-in break off',B,'if (book.TimeOf(act.HeroId, now) < act.End) BreakOff(act.HeroId);',''),
('unseen target sounds at ear',B,'if (!TryPlace(e.TargetId, out MapPoint place)) return;','if (!TryPlace(e.TargetId, out MapPoint place)) place = ear;'),
('gold of others',B,'told.UnitId == me && told.Tick != lastCoin','told.Tick != lastCoin'),('takedown for anybody',B,'told.OtherId == me && told.UnitId != me','told.UnitId != me'),
('old gates sound',B,'if (isKnown) Play(Sound.GateFall','if (true) Play(Sound.GateFall'),('end again',B,'            isOver = true;\n',''),('win and lose swapped',B,'? Sound.Victory : Sound.Defeat','? Sound.Defeat : Sound.Victory'),
('many minions many sounds',B,'                old.IsLast = isLast;\n                return;','                old.IsLast = isLast;\n                continue;'),
('dragon goes on',B,'if (isFlying[seat] && !flies) player.Stop','if (false) player.Stop'),('late not dropped',P,'if (now <= order.Moment + LatestSeconds) Begin(order);','Begin(order);'),
('same take',P,': (lastTake[sound] + 1 + chance.Next(takes - 1)) % takes',': chance.Next(takes)'),('forget keeps sound',B,'            player.Silence();\n',''),
('no per-kind cap',P,'if (same >= def.Most) free = oldest;\n            else if','if'),('rank ignored',P,'|| Rank(free) >= def.Rank','|| true'),('most important goes',P,'Rank(i) > Rank(free)','Rank(i) < Rank(free)'),
('no slider',P,' * Loudness(def.Group)',''),('no duck',P,'? 1f : left)','? 1f : 1f)'),('others as loud',X,'Math.Pow(10, decibels / 20.0)','1'),('no distance',X,'Math.Pow(1 - Part(metres), Bend)','1'),
('fault ends match',D,'                DropSound(e);\n            }\n            if (match.Recall','                throw;\n            }\n            if (match.Recall'),
('stun of nobody',B,'(StatusKind)e.Amount == StatusKind.Stun && ',''),('smith to all',B,'SmithEventKind.Warned => Sound.SmithWarn','SmithEventKind.Warned => Sound.SmithStrike'),('memory',B,'            frame++;\n','            frame++; new object().GetHashCode();\n'),
('stun again',H,'if (end <= shown) return;',''),('early end forgotten',H,'shownStun[heroId - EntityIds.FirstHero] = Math.Min(shownStun[heroId - EntityIds.FirstHero], newest.Tick);',';'),
('stale cues',B,'if (isWord && IsStale(stage.Now - cue.Late)) return;',''),('stale events',B,'if (IsStale(e.Tick)) return;',''),('stale news',B,'if (IsStale(told.Tick)) continue;',''),('stale Smith',B,'if (!IsStale(match.SmithSaid[i].Tick)) Say','Say'),
('counts from the frame before',B,'            player.Tell(seconds);\n',''),('looks half a hang ahead',P,'Math.Min(frame, LongestFrame) / 2','frame / 2'),
('turn answered twice',B,'pressedAt = -PressSeconds; // this is the answer to it\n                return;','pressedAt = -PressSeconds;'),('turn also when not ready',B,'!now.Own.Buttons[(int)slot].IsReady || ',''),('turn in a cast',B,' || now.Client.Own?.Cast != null',''),
('turn while stunned',B,'newest.Own.Statuses[i].Kind == StatusKind.Stun && ','newest.Own.Statuses[i].Kind == (StatusKind)99 && '),('all buttons on the press',B,'?.ControlTick != 0','?.ControlTick < 0'),('forget keeps stun',H,'stunnedUntil[seat] = shownStun[seat] = -1;','stunnedUntil[seat] = -1;'),
]
p,q=int(sys.argv[1]),int(sys.argv[2])
for n,(name,f,a,b) in enumerate(M):
    if n%q!=p: continue
    s=open(f).read()
    if a not in s: print('MUT',name,'NOT APPLIED',flush=True); continue
    open(f,'w').write(s.replace(a,b,1))
    o=subprocess.run(['timeout','-k','5','240','dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','--filter','FullyQualifiedName~SoundTests'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]; x=[l.split('Failed ')[1].split(' [')[0][:70] for l in o.splitlines() if l.startswith('  Failed ')]
    print('MUT',name,'COMPILE '+e[0][-140:] if e else 'CAUGHT' if x else 'SURVIVED' if 'Passed!' in o else 'TIMEOUT',x[:2],flush=True); open(f,'w').write(s)
