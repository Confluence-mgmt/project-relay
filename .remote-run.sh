python3 - 1 <<"X"
import subprocess,sys
R='Game/Packages/com.relay.core/Runtime/Sim/'
S=R+'Smith/SmithState.cs';G=R+'Loop/Stages/Smith/SmithStage.cs';C=R+'Combat/CombatStage.cs';P=R+'Projectiles/ProjectileStage.cs';K=R+'Smith/SmithClock.cs';L=R+'Loop/Stages/Lanes/LaneStage.cs';W=R+'Smith/SmithWaves.cs';Y=R+'Loop/Stages/Recall/RecallStage.cs'
M=[('BASE',G,'The Smith on the map.','The Smith on  the map.'),
('return kills',C,'hit.Wave == WaveKind.Return ? target.Hp - 1 : target.Hp','target.Hp'),
('strike only from front',C,'hit.Wave != WaveKind.Strike && !Angles','!Angles'),
('blocked return is rewarded',C,'hit.Wave == WaveKind.None ? EntityIds.IsHero(hit.SourceId) : hit.Wave == WaveKind.Strike','EntityIds.IsHero(hit.SourceId) || hit.Wave == WaveKind.Strike'),
('blocked return breaks a seal',C,'if (hit.Wave == WaveKind.Strike) SmithStage.Keep','if (hit.Wave != WaveKind.None) SmithStage.Keep'),
('push not noted',C,'            tick.Pushed.Add(target.EntityId);\n',''),
('nearest only for nobody',P,'(shot.TargetTeam.HasValue || distance >= nearest)','true'),
('nearest for team shots too',P,'(shot.TargetTeam.HasValue || distance >= nearest)','distance >= nearest'),
('recall does not end a claim',G,'HasCast(tick, hero) || hero.RecallStartTick.HasValue','HasCast(tick, hero)'),
('stun does not stop F',G,'hero.Has(StatusKind.Stun) || ',''),
('F keeps the buffered cast',G,'                hero.BufferedCast = null;\n',''),
('F keeps the lost target',G,'                hero.LostTargetId = EntityIds.None;\n',''),
('own team hurts the claim',G,' && source.Team != hero.Team',''),
('return to all teams',G,'world.FindHero(what.HeroId)!.Team == Team.Blue ? Team.Red : Team.Blue','(Team?)null'),
('visit by claim off',K,'- FirstSpawnTick) / PeriodTicks;\n\n        public static bool IsWarning','- FirstSpawnTick + 600) / PeriodTicks;\n\n        public static bool IsWarning'),
('stay one tick longer',K,'44 * Simulation.TicksPerSecond','44 * Simulation.TicksPerSecond + 1'),
('red claim lost in tie',S,'else redWon = won;','else if (!blueWon.HasValue) redWon = won;'),
('aim at lowest id',S,'nearest != null && length == shortest ? nearest.Value + offset : offset','nearest != null && length == shortest ? nearest.Value : offset'),
('kneel keeps the wave open',S,'broken == Seals ? null : Aim, false, pending','broken == Seals ? null : Aim, true, pending'),
('road to core always',G,'world.Structures[i].Lane == lane && world.Structures[i].IsAlive','world.Structures[i].Lane == lane && false'),
('recall ignores pushes',Y,' || tick.Pushed.Contains(hero.EntityId)',''),
('shield does not count',G,'(done.Kind == SimEventKind.Damage || done.Kind == SimEventKind.ShieldDamaged)','done.Kind == SimEventKind.Damage'),
]
p=int(sys.argv[1])
for n,(name,f,a,b) in enumerate(M):
    if n%2!=p: continue
    s=open(f).read()
    if s.count(a)!=1: print('MUT',name,'NOT APPLIED',s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b))
    o=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~Smith|FullyQualifiedName~Projectiles|FullyQualifiedName~Recall|FullyQualifiedName~Combat'],capture_output=True,text=True).stdout
    x=[l.strip()[:100].replace('Relay.Sim.Tests.','') for l in o.splitlines() if l.strip().startswith('Failed ') or 'error ' in l][:3]
    print('MUT',name,'CAUGHT' if x else 'SURVIVED',x,flush=True); open(f,'w').write(s)
X
