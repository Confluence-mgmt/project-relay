cat > Tests/Relay.Sim.Tests/Combat/ProbeTests.cs <<'PROBE_END'
using Relay.Sim;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Combat
{
    public class ProbeTests
    {
        private readonly ITestOutputHelper _o;
        public ProbeTests(ITestOutputHelper o) { _o = o; }
        static readonly Vec2[] Spots = { new(-15000,17000), new(-15000,19000), new(-13000,19500), new(-17500,20000), new(-15000,21500), new(-11000,19000), new(-15000,14000), new(-21000,9500), new(-16500,8000), new(-21000,2500), new(-26000,6000), new(-19000,19000)};
        static Vec2 Spot(RandomStream r, bool east) { var s = Spots[r.Next(Spots.Length)]; var p = s + new Vec2(r.Next(1601)-800, r.Next(1601)-800); return east ? new Vec2(-p.X, p.Y) : p; }
        static Vec2 Fit(RandomStream r) { while (true) { var p = Spot(r, false); if (RealMap.Grid.Fits(p) && RealMap.Grid.Fits(new Vec2(-p.X, p.Y))) return p; } }
        static HeroDef Archer => new HeroDef(100_000, 5_000, 500, new BasicAttackDef(76, 7_000, 30, 6, 22_000));
        static WorldState New(ulong seed, bool archers)
        {
            var j = JinwooKit.Practice;
            var jin = new HeroDef(100_000, j.SpeedMmPerSec, j.RadiusMm, j.Basic, j.Q, j.W, j.E, j.R);
            return new WorldState(seed, Enumerable.Range(0, 6).Select(s => archers && s % 3 == 0 ? Archer : jin).ToArray());
        }
        static Command? Draw(RandomStream r, int seat, int seq, bool east, bool chases)
        {
            int k = r.Next(100);
            if (chases ? k < 70 : k < 25) return new Command(seat, seq, 0, Verb.AttackTarget, seat < 3 ? 4 + r.Next(3) : 1 + r.Next(3), 0, 0);
            if (chases ? k < 78 : k < 85) { var p = Spot(r, east); return new Command(seat, seq, 0, Verb.Move, 0, p.X, p.Y); }
            if (k < 97) return new Command(seat, seq, 0, Verb.CastQ + r.Next(4), 0, r.Next(12001)-6000, r.Next(12001)-6000);
            return new Command(seat, seq, 0, r.Next(2)==0?Verb.Stop:Verb.Hold, 0, 0, 0);
        }
        static string View(WorldState w, TickData t)
        {
            bool Sees(int id) => w.TryFind(id, out var u) && TeamSight.Sees(w, t.Sight, Team.Blue, u);
            var s = new List<string>();
            foreach (var h in w.Heroes.Take(3)) s.Add($"{h.Position} {h.MoveRemainder} {h.Facing.X},{h.Facing.Y} {h.Order} {h.OrderTargetId} {h.MoveGoal} {h.Windup?.StartTick} {h.AttackReadyTick} {h.Cast?.StartTick} {h.Hp} {h.BrushRevealEndTick} L{h.LostTargetId} {h.TargetSeenAt}");
            foreach (var h in w.Heroes.Skip(3)) if (Sees(h.EntityId)) s.Add($"sees {h.EntityId} {h.Position} {h.Hp}");
            foreach (var e in t.Events) if (EntityIds.IsHero(e.SourceId) && e.SourceId <= 3)
                if (e.Kind != SimEventKind.Miss && e.Kind != SimEventKind.Damage && e.Kind != SimEventKind.Blocked && e.Kind != SimEventKind.ShieldDamaged && e.Kind != SimEventKind.Executed || Sees(e.TargetId)) s.Add($"{e.Kind} {e.SourceId} {(Sees(e.TargetId) ? e.TargetId : 0)} {e.Amount}");
            foreach (var x in t.Rejections) if (x.Seat < 3) s.Add($"refused {x.Seat} {x.Sequence} {x.Reason}");
            foreach (var x in t.CastRefusals) if (x.Seat < 3) s.Add($"castref {x.Seat} {x.Sequence} {x.Reason}");
            return string.Join("\n", s);
        }
        [Fact]
        public void Differential()
        {
            int probes = 0, chasing = 0, windups = 0, ticks = 0, resumed = 0; var bad = new List<string>();
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var r = new RandomStream(seed, "probe");
                var w = New(seed, seed % 2 == 0);
                for (int s = 0; s < 6; s++) w.Heroes[s].Position = Fit(r);
                var sim = new Simulation(w, RealMap.Map);
                var seq = new int[6];
                for (int t = 0; t < 900; t++)
                {
                    var cmds = new List<StampedCommand>();
                    for (int s = 0; s < 6; s++) if (r.Next(12) == 0 && Draw(r, s, ++seq[s], false, s < 3) is Command c) cmds.Add(new StampedCommand(w.Tick, c));
                    var lostBefore = w.Heroes.Select(h => h.LostTargetId).ToArray();
                    var done = sim.Step(cmds);
                    foreach (var h in w.Heroes)
                    {
                        if (h.LostTargetId != 0 && h.IsAlive) Assert.Equal(OrderKind.Move, h.Order);
                        if (h.Windup is AttackWindup wu) Assert.True(wu.TargetId == h.OrderTargetId || wu.TargetId == h.LostTargetId);
                        if (lostBefore[h.Seat] != 0 && h.Order == OrderKind.Attack && h.OrderTargetId == lostBefore[h.Seat]) resumed++;
                    }
                    for (int x = 3; x < 6; x++)
                    {
                        w.TryFind(x + 1, out var u);
                        if (TeamSight.Sees(w, done.Sight, Team.Blue, u)) continue;
                        bool hunted = w.Heroes.Take(3).Any(h => h.LostTargetId == x + 1 || h.OrderTargetId == x + 1);
                        if (!hunted && r.Next(20) != 0) continue;
                        if (hunted && r.Next(3) != 0) continue;
                        probes++; if (hunted) chasing++;
                        if (w.Heroes.Take(3).Any(h => h.Windup?.TargetId == x + 1)) windups++;
                        WorldState a = w.Clone(), b = w.Clone();
                        foreach (var q in new[] { a, b })
                            foreach (var h in q.Heroes.Skip(3)) { h.Order = OrderKind.None; h.OrderTargetId = 0; h.LostTargetId = 0; h.MoveGoal = null; h.Windup = null; h.Cast = null; h.BufferedCast = null; }
                        // projectiles of the hidden one or at him are left out of the comparison
                        a.Heroes[x].Position = new Vec2(60000, 5000);
                        int how = r.Next(3);
                        if (how == 0) b.Heroes[x].Position = new Vec2(0, -26000); else if (how == 1) { b.Heroes[x].Hp = 0; } else { b.Heroes[x].Hp = 0; b.Heroes[x].Position = new Vec2(60000,-5000); }
                        Simulation sa = new(a, RealMap.Map), sb = new(b, RealMap.Map);
                        var sq = (int[])seq.Clone();
                        var fork = new RandomStream(seed * 1000 + (ulong)t, "fork");
                        for (int i = 0; i < 70; i++)
                        {
                            var cs = new List<StampedCommand>();
                            for (int s = 0; s < 3; s++) if (fork.Next(25) == 0 && Draw(fork, s, ++sq[s], false, true) is Command c) cs.Add(new StampedCommand(a.Tick, c));
                            if (how == 2 && i == 20) b.Heroes[x].Hp = 1000;
                            var ta = sa.Step(cs); var tb = sb.Step(cs); ticks++;
                            string va = View(a, ta), vb = View(b, tb);
                            a.TryFind(x + 1, out var ua); b.TryFind(x + 1, out var ub);
                            if (TeamSight.Sees(a, ta.Sight, Team.Blue, ua) || TeamSight.Sees(b, tb.Sight, Team.Blue, ub)) break;
                            if (va != vb) { bad.Add($"seed {seed} t {t} x {x+1} how {how} i {i}\n{va}\n---\n{vb}"); break; }
                        }
                    }
                }
            }
            _o.WriteLine($"probes {probes} chasing {chasing} windups {windups} ticks {ticks} resumed {resumed} bad {bad.Count}");
            System.IO.File.WriteAllText("/tmp/r056-probe.txt", $"probes {probes} chasing {chasing} windups {windups} ticks {ticks} resumed {resumed} bad {bad.Count}\n" + string.Join("\n=====\n", bad.Take(5)));
            Assert.Empty(bad);
        }
        [Fact]
        public void Mirror()
        {
            int lost = 0, resumed = 0;
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var r = new RandomStream(seed, "mirror");
                WorldState a = New(seed, seed % 2 == 0), b = New(seed, seed % 2 == 0);
                for (int s = 0; s < 6; s++) a.Heroes[s].Position = Fit(r);
                foreach (var h in a.Heroes) b.Heroes[(h.Seat + 3) % 6].Position = new Vec2(-h.Position.X, h.Position.Y);
                foreach (var h in a.Heroes) { h.Facing = Direction.From(new Vec2(h.Seat<3?1:-1,0)); b.Heroes[(h.Seat+3)%6].Facing = Direction.From(new Vec2(h.Seat<3?-1:1,0)); }
                Simulation sa = new(a, RealMap.Map), sb = new(b, RealMap.Map);
                int seq = 0;
                for (int t = 0; t < 1200; t++)
                {
                    var ca = new List<StampedCommand>();
                    for (int s = 0; s < 6; s++) if (r.Next(12) == 0 && Draw(r, s, ++seq, false, r.Next(2) == 0) is Command c) ca.Add(new StampedCommand(a.Tick, c));
                    var before = a.Heroes.Select(h => h.LostTargetId).ToArray();
                    sa.Step(ca); sb.Step(CommandScript.Mirrored(new[] { (IReadOnlyList<StampedCommand>)ca })[0]);
                    SimulationTests.AssertMirrored(a, b);
                    foreach (var h in a.Heroes)
                    {
                        var m = b.Heroes[(h.Seat + 3) % 6];
                        Assert.Equal(CommandScript.MirroredId(h.LostTargetId), m.LostTargetId);
                        Assert.Equal((-h.TargetSeenAt.X, h.TargetSeenAt.Y), (m.TargetSeenAt.X, m.TargetSeenAt.Y));
                        if (h.LostTargetId != 0 && before[h.Seat] == 0) lost++;
                        if (before[h.Seat] != 0 && h.Order == OrderKind.Attack) resumed++;
                    }
                }
            }
            System.IO.File.WriteAllText("/tmp/r056-mirror.txt", $"lost {lost} resumed {resumed}");
            Assert.True(lost > 50 && resumed > 10);
        }
    }
}

PROBE_END
cat > /tmp/m.py <<'PY_END'
import subprocess,re,sys,os
R=os.getcwd()+'/'; S=R+'Game/Packages/com.relay.core/Runtime/Sim/'
C=S+'Combat/CombatStage.cs'; I=S+'Intake/CommandIntake.cs'; H=S+'World/HeroState.cs'
M=[
('01 intake accepts the unseen',I,'return TeamSight.Sees(world, sight, team, target) ? (RejectReason?)null : RejectReason.MissingTarget;','return null;'),
('02 walks to where he is now, not last seen',C,'hero.MoveGoal = hero.Windup.HasValue ? (Vec2?)null : hero.TargetSeenAt;','hero.MoveGoal = hero.Windup.HasValue ? (Vec2?)null : exists ? target.Place : hero.TargetSeenAt;'),
('03 no second look after movement',C,'if (hero.IsAlive) Watch(world, tick, hero, out _);','{ }'),
('04 windup cut when lost',C,'(hasTarget ? target.Id : hero.LostTargetId)','(hasTarget ? target.Id : EntityIds.None)'),
('05 a cast counts as another order',C,' && !AbilitySlots.Of(stamped.Command.Verb).HasValue) return true;',') return true;'),
('06 other orders do not make him forget',C,'if (!hero.IsAlive || HasNewOrder(tick, hero.Seat))','if (!hero.IsAlive)'),
('07 the dead remember',C,'if (!hero.IsAlive || HasNewOrder(tick, hero.Seat))','if (HasNewOrder(tick, hero.Seat))'),
('08 walks while his blow winds up',C,'hero.MoveGoal = hero.Windup.HasValue ? (Vec2?)null : hero.TargetSeenAt;','hero.MoveGoal = hero.TargetSeenAt;'),
('09 lost and gone ends the walk',C,'            if (!isLost)\n            {\n                if (!exists)','            if (!exists) return EndOrder(hero);\n            if (!isLost)\n            {\n                if (!exists)'),
('10 unseen death ends the order',C,'if (exists && TeamSight.Sees(world, tick.Sight, hero.Team, target))','if (exists && (!target.IsAlive || TeamSight.Sees(world, tick.Sight, hero.Team, target)))'),
('11 EndOrder also while held',C,'if (IsHeld(hero)) return false;\n','' ),
('12 held hero does not look',C,'bool hasTarget = Watch(world, tick, hero, out UnitInfo target);','UnitInfo target = default; bool hasTarget = !IsHeld(hero) && Watch(world, tick, hero, out target);'),
('13 LostTargetId not in the checksum',H,'            hasher.Add(LostTargetId);\n',''),
('14 TargetSeenAt not in the checksum',H,'            Add(hasher, TargetSeenAt);\n',''),
('15 refused orders make him forget',C,'            foreach (var stamped in tick.Commands)\n','            foreach (var no in tick.Rejections) if (no.Seat == seat) return true;\n            foreach (var stamped in tick.Commands)\n'),
('16 found again keeps old goal',C,'if (isLost) hero.MoveGoal = null;',''),
('17 seen place not reset on a new order',C,'hero.TargetSeenAt = hero.Position; //','//'),
('18 only his own eyes count',C,'if (exists && TeamSight.Sees(world, tick.Sight, hero.Team, target))','if (exists && (target.IsStructure || tick.Sight.CanSee(new Viewer(hero.Position, Vision.HeroRadiusMm), target.Place, Vision.IsRevealed(target.BrushRevealEndTick, world.Tick))))'),
('19 red never finds again',C,'if (isLost) hero.MoveGoal = null;','if (isLost && hero.Team == Team.Red) return false;\n                if (isLost) hero.MoveGoal = null;'),
('20 a blow needs sight',C,'if (world.TryFind(windup.TargetId, out UnitInfo target)\n','if (world.TryFind(windup.TargetId, out UnitInfo target) && TeamSight.Sees(world, tick.Sight, hero.Team, target)\n'),
('21 never forgets on arrival',C,'                hero.LostTargetId = EntityIds.None;\n                return false;\n            }\n            hero.MoveGoal','                return false;\n            }\n            hero.MoveGoal'),
('22 finds again only while not on last step (order is Move)',C,'if (exists && TeamSight.Sees(world, tick.Sight, hero.Team, target))','if (exists && (!isLost || hero.Order == OrderKind.Move) && TeamSight.Sees(world, tick.Sight, hero.Team, target))'),
('23 no reset on loss of structures/camps: unseen camp accepted',I,'return TeamSight.Sees(world, sight, team, target) ?','return target.Kind == UnitKind.Camp || TeamSight.Sees(world, sight, team, target) ?'),
('24 intake ignores reveal',I,'return TeamSight.Sees(world, sight, team, target) ?','return target.IsStructure || TeamSight.Sees(world, sight, team, target.Place) ?'),
]
env=dict(os.environ,PATH='/opt/dotnet:'+os.environ['PATH'],DOTNET_CLI_TELEMETRY_OPTOUT='1')
lo,hi=int(sys.argv[1]),int(sys.argv[2])
def run():
    out=[]
    for proj,f in (('Tests/Relay.Sim.Tests','(FullyQualifiedName~ProbeTests|FullyQualifiedName~Combat|FullyQualifiedName~IntakeTests|FullyQualifiedName~Casting|FullyQualifiedName~Projectiles|FullyQualifiedName~SimulationTests|FullyQualifiedName~Jinwoo|FullyQualifiedName~Replay)'),('Tests/Relay.Server.Tests','FullyQualifiedName~VisibilityTests')):
        b=subprocess.run(['dotnet','build',proj,'-v','quiet','--nologo'],cwd=R,env=env,capture_output=True,text=True)
        if b.returncode: return ['BUILD FAILED '+b.stdout[-600:]]
        t=subprocess.run(['dotnet','test',proj,'--no-build','--nologo','--filter',f],cwd=R,env=env,capture_output=True,text=True)
        out+=sorted(set(re.findall(r'^  Failed (\S+?)(?:\(.*)? \[',t.stdout,re.M)))
        out+=re.findall(r'^(?:Passed|Failed)!.*Passed: *\d+',t.stdout,re.M)
    return out
for name,f,a,b in [('00 none',C,'','')]+[m for m in M if int(m[0][:2]) in (12,16) or int(m[0][:2])>=18]:
    o=open(f).read()
    if a:
        assert o.count(a)==1,(name,o.count(a)); open(f,'w').write(o.replace(a,b))
    try: r=run()
    finally: open(f,'w').write(o)
    print('##',name,'\n   ','\n    '.join(x.replace('Relay.Sim.Tests.','').replace('Relay.Server.Tests.','S:') for x in r),flush=True)

PY_END
python3 /tmp/m.py 0 24
