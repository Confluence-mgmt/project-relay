import subprocess,re
T='Server/Relay.Server/TeamView.cs'
breaks=[
 ('NOTHING BROKEN',T,'c.State.TimerFor(Team)','c.State.TimerFor(Team)'),
 ('healing',T,'(IsOwnHero(e.UnitId) || Sees(e.OtherId))','true'),
 ('long delta','Server/Relay.Server/Baselines.cs','if (MessageCodec.Fits(delta)) return delta;','return delta;'),
 ('sight of heroes only',T,'if (TeamSight.Sees(world, _sight, Team, place, isRevealed)) return true;','foreach (var h in world.Heroes) if (h.Team == Team && h.IsAlive && _sight.CanSee(new Viewer(h.Position, Vision.HeroRadiusMm), place, isRevealed)) return true;'),
]
for name,f,a,b in breaks:
    s=open(f).read(); assert s.count(a)==1,(name,s.count(a))
    open(f,'w').write(s.replace(a,b))
    r=subprocess.run('timeout 300 dotnet test Tests/Relay.Server.Tests --nologo -v q -p:TreatWarningsAsErrors=false --filter "FullyQualifiedName~UnitVis|FullyQualifiedName~Announce|FullyQualifiedName~SnapshotSize|FullyQualifiedName~FullMatch|FullyQualifiedName~MatchHost"',shell=True,capture_output=True,text=True); r=r.stdout+r.stderr
    open(f,'w').write(s)
    print(name,'->',sorted(set(re.findall(r'Tests\.(\w+\.\w+).*\[FAIL\]',r))) or ('SURVIVED' if 'Passed!' in r else r[-400:]),flush=True)
