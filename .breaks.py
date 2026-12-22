import subprocess,re
T='Server/Relay.Server/TeamView.cs'
breaks=[
 ('real ids','Server/Relay.Server/UnitNames.cs','if (!EntityIds.IsMinion(id)) return id;','return id;'),
 ('deaths told to all',T,'if (death.Team != Team && !SeesPlace(world, death.Place, false)) continue;',''),
 ('camps shown to all',T,'if (!camp.State.IsHere || !_seen.Contains(camp.Id)) continue;','if (!camp.State.IsHere) continue;'),
 ('minions shown to all',T,'if (!_seen.Contains(minion.Id)) continue;',''),
 ('orders by hidden id',T,'return Sees(id) ? id : EntityIds.None;','return id;'),
 ('gold told to team',T,'return e.UnitId == seat + EntityIds.FirstHero && ','return Sees(e.UnitId) && '),
 ('attack names hidden',T,'new UnitAttack(Name(attack.TargetId)','new UnitAttack(attack.TargetId'),
 ('other teams timer',T,'c.State.TimerFor(Team)','c.State.TimerFor(Team.Red)'),
 ('no corpses',T,'CorpseTicks = Simulation.TicksPerSecond / 2','CorpseTicks = 0'),
 ('sight of heroes only',T,'if (TeamSight.Sees(world, _sight, Team, place, isRevealed)) return true;','foreach (var h in world.Heroes) if (h.Team == Team && h.IsAlive && _sight.CanSee(new Viewer(h.Position, Vision.HeroRadiusMm), place, isRevealed)) return true;'),
 ('never made',"Server/Relay.Server/MatchHost.cs",'if (Map?.Map.Field != null) Map.Map.MakeAll();',''),
 ('dead heroes end it',"Server/Relay.Server/MatchHost.cs",'!_hasUnits && HasLost(Team.Blue)','HasLost(Team.Blue)'),
 ('events counted',T,'++_lastAnnouncement[seat], e.Kind','++_lastEventNumber, e.Kind'),
 ('nothing left out',T,'return MessageCodec.Fits(all) ? all : With(','return all; _ = With('),
 ('long delta','Server/Relay.Server/Baselines.cs','if (MessageCodec.Fits(delta)) return delta;','return delta;'),
]
for name,f,a,b in breaks:
    s=open(f).read(); assert s.count(a)==1,(name,s.count(a))
    open(f,'w').write(s.replace(a,b))
    r=subprocess.run('timeout 300 dotnet test Tests/Relay.Server.Tests --nologo -v q -p:TreatWarningsAsErrors=false --filter "FullyQualifiedName~UnitVis|FullyQualifiedName~Announce|FullyQualifiedName~SnapshotSize|FullyQualifiedName~FullMatch|FullyQualifiedName~MatchHost"',shell=True,capture_output=True,text=True).stdout
    open(f,'w').write(s)
    print(name,'->',sorted(set(re.findall(r'\[xUnit.*Tests\.(\w+\.\w+).*\[FAIL\]',r))) or ('SURVIVED' if 'Passed!' in r else r[-400:]),flush=True)
