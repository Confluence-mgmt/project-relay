python3 - <<"X"
import subprocess,re
P='Tools/Relay.Tools/Playtest/'
M=[('BASE','Judge.cs','One cause for many','One  cause for many'),
('dead presses always 0','ButtonBench.cs','if (!isAnswered) dead.Add(offset);','if (offset < 0) dead.Add(offset);'),
('fights back always true','ButtonBench.cs','return true;\n            return false;','return true;\n            return true;'),
('body never off','ButtonBench.cs','                        off++;','                        off += 0;'),
('always something to do','FeelMatch.cs','if (TeamSight.Sees(world, _map.Sight, hero.Team, unit)) return true;\n                }\n                return false;','if (TeamSight.Sees(world, _map.Sight, hero.Team, unit)) return true;\n                }\n                return true;'),
('kills to the victim','FeelMatch.cs','Record.Kills[paid.UnitId - EntityIds.FirstHero]++;','Record.Kills[paid.OtherId - EntityIds.FirstHero]++;'),
('dead presses not counted','FeelMatch.cs','if (refusal.Reason != CastRefusalReason.Busy) continue;','if (refusal.Reason != CastRefusalReason.NotReady) continue;'),
('winner of red','MatchBench.cs','p.Record.Winner == Team.Blue) / played.Length','p.Record.Winner == Team.Red) / played.Length'),
('limits turned round','Judge.cs','limit.IsMost ? value > limit.Value : value < limit.Value','limit.IsMost ? value < limit.Value : value > limit.Value'),
('dodger never reacts','Dodge.cs','if (t >= reaction && !isOut)','if (t >= reaction + 99 && !isOut)'),
('person sees at once','Person.cs','_looks[i].Tick <= now - _reactionTicks','_looks[i].Tick <= now'),
('person sees through fog','Person.cs','if (!isOwn && !TeamSight.Sees(world, map.Sight, me.Team, unit)) continue;',''),
('one press at a time off','Person.cs','if (now < _pressedUntil[i]) return false;',''),
('idle counts the dead as busy','FeelMatch.cs','now < StartTicks || hero.IsAlive && HasSomething','now < StartTicks || !hero.IsAlive || HasSomething'),
]
for n,f,a,b in M:
    s=open(P+f).read()
    if s.count(a)!=1: print('MUT',n,'NOT APPLIED',s.count(a)); continue
    open(P+f,'w').write(s.replace(a,b))
    o=subprocess.run(['dotnet','test','Tests/Relay.Tools.Tests','--filter','FullyQualifiedName~Playtests'],capture_output=True,text=True).stdout
    x=[l.strip()[:100] for l in o.splitlines() if l.strip().startswith('Failed ') or 'error CS' in l][:3]
    print('MUT',n,'CAUGHT' if x else 'SURVIVED',x,flush=True); open(P+f,'w').write(s)
X
