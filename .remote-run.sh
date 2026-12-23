cat > /tmp/b.py <<'E'
import subprocess,sys,time
S='Game/Packages/com.relay.core/Runtime/Sim/'
C=S+'Combat/CombatStage.cs';M=S+'Loop/Stages/Smith/SmithStage.cs';T=S+'Smith/SmithState.cs';K=S+'Smith/SmithClock.cs'
B=[
(K,'StayTicks = 44','StayTicks = 45'),(K,'WindupPeriod = 8','WindupPeriod = 9'),(K,'LastWindup = 36','LastWindup = 28'),
(T,'new[] { 1, 2, 3, 4 }','new[] { 1, 1, 2, 3 }'),
(T,'RamsByVisit[SmithClock.VisitAt(tick)]','1'),
(T,'if ((team == Team.Blue ? blueWon : redWon).HasValue) continue;','if (blueWon.HasValue || redWon.HasValue) continue;'),
(T,'length == shortest ? nearest.Value + offset : offset','length == shortest ? nearest.Value : offset'),
(T,'Gone(blueWon, redWon)','Gone(blueWon, blueWon)'),
(T,'public const int Seals = 2','public const int Seals = 1'),
(T,'if (!IsHere || !WaveIsOpen) return','if (!IsHere) return'),
(C,'if (hit.Wave != WaveKind.Strike && !Angles','if (!Angles'),
(C,'EntityIds.IsHero(hit.SourceId) : hit.Wave == WaveKind.Strike;','EntityIds.IsHero(hit.SourceId) : false;'),
(C,'EntityIds.IsHero(hit.SourceId) : hit.Wave == WaveKind.Strike;','EntityIds.IsHero(hit.SourceId) : true;'),
(C,'hit.Wave == WaveKind.Return ? target.Hp - 1 : target.Hp','target.Hp'),
(C,'if (hit.Wave == WaveKind.Strike) SmithStage.Keep','if (hit.Wave != WaveKind.None) SmithStage.Keep'),
(C,'target.Position, open.Facing));','target.Position, Direction.From(-hit.ToSource)));'),
(C,'tick.Pushed.Add(target.EntityId);',''),
(C,'Direction.From(-hit.ToSource), SmithWaves','Direction.From(hit.ToSource), SmithWaves'),
(C,'DamageFormula.FullBp, takenBp)','DamageFormula.FullBp, DamageFormula.FullBp)'),
(M,'if (hero.IsBlocking) Blocks.End(world, tick, hero);','if (hero.IsBlocking) continue;'),
(M,'                RecallStage.Stop(world, tick, hero);\n',''),
(M,'                hero.MoveGoal = null;\n',''),
(M,'                hero.Order = OrderKind.None;\n',''),
(M,'                hero.BufferedCast = null;\n',''),
(M,'hero.Has(StatusKind.Stun) || ',''),
(M,'stamped.Command.Sequence > sequence && ',''),
(M,'            if (!Ranges.InRange(SmithState.Place, hero.Position, SmithState.ClaimReachMm)) return false;\n',''),
(M,'if (!world.SmithMemory.IsKneeling) return;\n            foreach','foreach'),
(M,'source.Team != hero.Team) return','true) return'),
(M,'done.Kind == SimEventKind.Damage || done.Kind == SimEventKind.ShieldDamaged','done.Kind == SimEventKind.Damage'),
(M,'if (tick.Pushed.Contains(hero.EntityId)) return ClaimBreak.Displaced;',''),
(M,' || hero.RecallStartTick.HasValue) return',') return'),
(M,'!tick.Claiming.Contains(hero.EntityId) && HasToWalk','HasToWalk'),
(M,'SmithOrderKind.PingUpper => SmithLane.Upper','SmithOrderKind.PingUpper => SmithLane.Lower'),
(M,'&& world.Structures[i].IsAlive) end','&& true) end'),
(M,'rest < left','rest > left'),
(M,'minion.Team != team || ',''),
(M,'world.FindHero(what.HeroId)!.Team == Team.Blue ? Team.Red : Team.Blue, SmithWaves.Return','null, SmithWaves.Return'),
(S+'Smith/SmithWaves.cs','15_000, 20_000, pierces: true','15_000, 20_000, pierces: false'),
(S+'Smith/SmithWaves.cs','ReturnBp = 1_200','ReturnBp = 1_250'),
(S+'Smith/SmithWaves.cs','2_000, 12_000, 18_000','2_000, 12_000, 20_000'),
(S+'Smith/SmithWaves.cs','2_000, 12_000, 18_000','2_000, 10_000, 18_000'),
(S+'Smith/SmithWaves.cs','2_000, 12_000, 18_000','2_400, 12_000, 18_000'),
(S+'Smith/SmithWaves.cs','2_000, 15_000','2_000, 14_000'),
(S+'Smith/SmithWaves.cs','2_000, 15_000','1_600, 15_000'),
(S+'Smith/SmithWaves.cs','PushMm = 1_500','PushMm = 1_400'),
(S+'Loop/Stages/Lanes/LaneStage.cs',' + world.SmithMemory.ExtraRams(world.Tick, team, lane)',''),
(S+'Loop/Stages/Recall/RecallStage.cs',' || tick.Pushed.Contains(hero.EntityId)',''),
(S+'World/WorldState.cs','            SmithMemory.WriteTo(hasher);\n',''),
(S+'World/Projectile.cs','            hasher.Add((int)Wave);\n',''),
(S+'Projectiles/ProjectileStage.cs',', wave: shot.Wave',''),
(S+'Projectiles/ProjectileStage.cs','(shot.TargetTeam.HasValue || distance >= nearest)','true'),
]
left=0
for i,(f,a,b) in enumerate(B):
    if i not in (7,14,18,23,28,35,40,41,42,43): continue
    s=open(f).read()
    if s.count(a)!=1: print(i,'NOT FOUND',s.count(a),a[:60],flush=True); continue
    open(f,'w').write(s.replace(a,b))
    try:
        r=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','--nologo','-v','q','--filter','FullyQualifiedName~Smith|FullyQualifiedName~Projectile'],capture_output=True,text=True,timeout=300)
        o=r.stdout
        if i<2: print(r.returncode,o[-900:],r.stderr[-500:])
        fails=[l.split('.')[-1].split(' ')[0] for l in o.splitlines() if '[FAIL]' in l] or (['exit %d'%r.returncode] if r.returncode and 'error' not in o else [])
        st='caught '+','.join(fails[:4]) if fails else ('COMPILE '+o[-300:] if 'error' in o else 'SURVIVED')
    except subprocess.TimeoutExpired: st='caught (hang)'
    open(f,'w').write(s)
    print(i,f.split('/')[-1],a.strip()[:50],'->',b[:30],':',st,flush=True)
E
timeout 2600 python3 /tmp/b.py
