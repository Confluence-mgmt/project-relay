python3 - 1 <<"X"
import subprocess,sys,re
R='Game/Packages/com.relay.core/Runtime/Sim/'
S=R+'Vision/SightMap.cs';L=R+'Loop/Simulation.cs';T='Server/Relay.Server/TeamView.cs';C='Game/Packages/com.relay.core/Runtime/Content/Map/CrossroadsMap.cs';W=R+'World/TeamSight.cs';E=R+'Loop/Stages/Economy/EconomyStage.cs';B=R+'Combat/CombatStage.cs'
ling="                    if (hero.IsAlive) hero.BrushRevealEndTick = _sight.Linger("
M=[
('BASE',S,'Neither one adds range','Neither  one adds range'),
('linger off',S,"Vision.IsRevealed(currentEnd, tick) ? RevealEnd(place, tick, currentEnd) : currentEnd;","currentEnd;"),
('linger shows everybody in brush',S,"Vision.IsRevealed(currentEnd, tick) ? RevealEnd(place, tick, currentEnd) : currentEnd;","RevealEnd(place, tick, currentEnd);"),
('linger shows once shown forever',S,"Vision.IsRevealed(currentEnd, tick) ? RevealEnd(","currentEnd > 0 ? RevealEnd("),
('linger only blue',L,ling,ling.replace("hero.IsAlive","hero.IsAlive && hero.Team == Team.Blue")),
('linger the dead',L,ling,ling.replace("if (hero.IsAlive) ","")),
('linger before the move',L,"            _casting.MoveDashes(World, tick);\n            _movement.Move(World, tick);","            if (_sight != null) foreach (var hero in World.Heroes) if (hero.IsAlive) hero.BrushRevealEndTick = _sight.Linger(hero.Position, World.Tick, hero.BrushRevealEndTick);\n            _casting.MoveDashes(World, tick);\n            _movement.Move(World, tick);"),
('reveal kept through death',E,"                hero.BrushRevealEndTick = 0;\n",""),
('server ignores brush',T,"Vision.IsRevealed(unit.BrushRevealEndTick, world.Tick - 1)","true"),
('server uses reveal a tick late',T,"world.Tick - 1)","world.Tick - 2)"),
('patch 500 nearer',C,"new Vec2(-20_000, 13_250), UpperBend","new Vec2(-19_500, 13_750), UpperBend"),
('camp sight betrays brush',B,"if (exists && TeamSight.Sees(world, tick.Sight, hero.Team, target))","if (exists && (TeamSight.Sees(world, tick.Sight, hero.Team, target) || hero.LostTargetId == target.Id && Ranges.InRange(hero.Position, target.Place, 6_000)))"),
('lost hunter told of death',B,"                if (!exists) return EndOrder(hero);","                if (!exists || !target.IsAlive) return EndOrder(hero);"),
('lost hunt ends when dead',B,"            else if (hero.Order != OrderKind.Move)","            else if (hero.Order != OrderKind.Move || !target.IsAlive)"),
]
only=sys.argv[1].split(',') if len(sys.argv)>1 else None
for n,(name,f,a,b) in enumerate(M):
    if only and only[0].isdigit() and n%2!=int(only[0]): continue
    s=open(f).read()
    if s.count(a)!=1: print('MUT',name,'NOT APPLIED',s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b)); fails=[]
    for proj in ['Relay.Sim.Tests','Relay.Content.Tests','Relay.Server.Tests']:
        flt={'Relay.Sim.Tests':'FullyQualifiedName~Vision|FullyQualifiedName~Brush|FullyQualifiedName~Sight|FullyQualifiedName~UnitCombat','Relay.Content.Tests':'FullyQualifiedName~Map','Relay.Server.Tests':'FullyQualifiedName~Visib|FullyQualifiedName~HackerProbe|FullyQualifiedName~RecallTests'}[proj]
        o=subprocess.run(['dotnet','test','Tests/'+proj,'--filter',flt,'--logger','console;verbosity=normal'],capture_output=True,text=True).stdout
        fails+=[re.sub(r'.*Relay\.','',l.strip())[:90] for l in o.splitlines() if l.strip().startswith('Failed ') or 'error CS' in l][:6]
        for l in o.splitlines():
            if 'hidden heroes,' in l: print('  ',l.strip(),flush=True)
    print('MUT',name,'CAUGHT' if fails else 'SURVIVED',fails,flush=True)
    open(f,'w').write(s)
X
