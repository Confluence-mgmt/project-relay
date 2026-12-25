using System.Diagnostics;
using System.Reflection;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Loop
{
    public class SimulationTests
    {
        private const int LongRun = 10_000;
        private const ulong Seed = 2026;
        private static readonly int[] AllSeats = { 0, 1, 2, 3, 4, 5 };

        private readonly ITestOutputHelper _output;

        public SimulationTests(ITestOutputHelper output) => _output = output;

        /// <summary>
        /// A match that lasts: nobody comes back from death in Phase 1, so ordinary heroes would leave most of a long run empty.
        /// The heroes differ from each other within a team, and are the same on both teams.
        /// </summary>
        private static Simulation LongMatch(ulong seed = Seed) => Match(seed, 4_000, 60_000);

        /// <summary>A match in which most heroes die within a minute.</summary>
        private static Simulation DeadlyMatch() => Match(Seed, 300, 400);

        private static Simulation Match(ulong seed, int soloHp, int othersHp)
        {
            var team = new[]
            {
                new HeroDef(soloHp, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0)),
                new HeroDef(othersHp, 5_000, 650, new BasicAttackDef(70, 1_800, 36, 9, 0)),
                new HeroDef(othersHp, 6_100, 450, new BasicAttackDef(45, 6_000, 23, 5, 0)),
            };
            return new Simulation(seed, team.Concat(team).ToArray());
        }

        private static Simulation Duel() => new Simulation(Seed, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray());

        private static StampedCommand[] Send(Simulation simulation, params Command[] commands) =>
            commands.Select(c => new StampedCommand(simulation.World.Tick, c)).ToArray();

        private static Command Attack(int seat, int sequence, int target) => new Command(seat, sequence, 0, Verb.AttackTarget, target, 0, 0);
        private static Command Walk(int seat, int sequence, int x, int y) => new Command(seat, sequence, 0, Verb.Move, EntityIds.None, x, y);

        private class Recorder : ICommandIntake, IMovementStage, ICombatStage
        {
            public List<string> Calls { get; } = new List<string>();
            public List<TickData> Ticks { get; } = new List<TickData>();
            public IReadOnlyList<StampedCommand>? Arrived { get; private set; }

            public void Accept(WorldState world, IReadOnlyList<StampedCommand> arrived, TickData tick)
            {
                Arrived = arrived;
                Note("Accept", world, tick);
            }

            public void ApplyOrders(WorldState world, TickData tick) => Note("ApplyOrders", world, tick);
            public void UpdateAttacks(WorldState world, TickData tick) => Note("UpdateAttacks", world, tick);
            public void Move(WorldState world, TickData tick) => Note("Move", world, tick);
            public void ReleaseAttacks(WorldState world, TickData tick) => Note("ReleaseAttacks", world, tick);

            public void ResolveHits(WorldState world, TickData tick)
            {
                Note("ResolveHits", world, tick);
                world.Heroes[2].Hp = 0;
            }

            // The order next to the name shows that the close has not run yet.
            protected void Note(string call, WorldState world, TickData tick)
            {
                Calls.Add($"{world.Tick} {call} {world.Heroes[2].Order}");
                Ticks.Add(tick);
            }
        }

        /// <summary>Also takes the calls of the ability stages.</summary>
        private sealed class FullRecorder : Recorder, ICastingStage, IProjectileStage
        {
            public Action<WorldState, TickData> OnStartCasts { get; set; } = (_, _) => { };

            public void StartCasts(WorldState world, TickData tick)
            {
                Note("StartCasts", world, tick);
                OnStartCasts(world, tick);
            }

            public void MoveDashes(WorldState world, TickData tick) => Note("MoveDashes", world, tick);
            public void ReleaseCasts(WorldState world, TickData tick) => Note("ReleaseCasts", world, tick);
            public void FlyShots(WorldState world, TickData tick) => Note("FlyShots", world, tick);
        }

        [Fact]
        public void Ability_stages_run_in_order()
        {
            var world = TestWorlds.New();
            var stages = new FullRecorder();
            var simulation = new Simulation(world, stages, stages, stages, stages, stages);

            var tick = simulation.Step(Array.Empty<StampedCommand>());

            Assert.Equal(new[]
            {
                "Accept", "ApplyOrders", "StartCasts", "UpdateAttacks", "MoveDashes", "Move", "ReleaseAttacks", "ReleaseCasts",
                "FlyShots", "ResolveHits",
            }, stages.Calls.Select(c => c.Split(' ')[1]));
            Assert.All(stages.Ticks, t => Assert.Same(tick, t));
        }

        [Fact]
        public void A_match_uses_the_real_stages()
        {
            // The usual way to make a match, and the one with other stages for walking and fighting.
            foreach (var match in new[]
            {
                new Simulation(TestWorlds.New()),
                new Simulation(TestWorlds.New(), new CommandIntake(), new MovementStage(), new CombatStage()),
            })
            {
                var hero = match.World.Heroes[0];
                var enemy = match.World.Heroes[3];
                (hero.Position, enemy.Position) = (new Vec2(0, 0), new Vec2(5_000, 0));
                match.Step(Send(match, new Command(0, 1, 0, Verb.CastR, 0, 1_000, 0)));
                foreach (var nothing in CommandScript.Silence(40)) match.Step(nothing);
                Assert.Equal(900, enemy.Hp);
            }
        }

        [Fact]
        public void What_ran_out_is_gone_before_anyone_acts()
        {
            var world = TestWorlds.Busy();
            var hero = world.Heroes[0];
            hero.Guard = new GuardWindow(world.Tick, hero.Facing);
            hero.DamageBuff = new DamageBuff(4_000, world.Tick);
            hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, world.Tick) };
            hero.Shields = new[] { new Shield(5, world.Tick), new Shield(6, world.Tick + 1) };
            var places = world.Heroes.Select(h => h.Position).ToArray();
            bool ran = false;
            var stages = new FullRecorder
            {
                OnStartCasts = (w, tick) =>
                {
                    ran = true;
                    Assert.Null(hero.Guard);
                    Assert.Null(hero.DamageBuff);
                    Assert.Empty(hero.Statuses);
                    Assert.Equal(6, Assert.Single(hero.Shields).Amount);
                    // Shots need to know how everyone moved during this tick.
                    w.Heroes[0].Position = new Vec2(1, 1);
                    Assert.Equal(places, tick.StartPositions);
                },
            };
            new Simulation(world, stages, stages, stages, stages, stages).Step(Array.Empty<StampedCommand>());
            Assert.True(ran);
        }

        [Fact]
        public void Abilities_that_nobody_casts_change_nothing()
        {
            // Without a cast in the script, a hero with abilities plays exactly like one without.
            var with = new Simulation(TestWorlds.New(Seed));
            var without = Duel();
            foreach (var arrived in CommandScript.Random(Seed, 1_000, AllSeats))
            {
                Assert.Equal(Outcomes(without.Step(arrived), id => id), Outcomes(with.Step(arrived), id => id));
                Assert.Equal(without.World.Heroes.Select(Basics), with.World.Heroes.Select(Basics));
            }
            Assert.Contains(with.World.Heroes, h => h.Hp < h.Def.MaxHp);
        }

        [Fact]
        public void Stages_run_in_order()
        {
            var world = TestWorlds.New();
            world.Heroes[2].Order = OrderKind.Hold;
            var stages = new Recorder();
            var simulation = new Simulation(world, stages, stages, stages);
            var arrived = Send(simulation, Walk(0, 1, 0, 0));

            var first = simulation.Step(arrived);

            Assert.Equal(new[]
            {
                "0 Accept Hold", "0 ApplyOrders Hold", "0 UpdateAttacks Hold", "0 Move Hold", "0 ReleaseAttacks Hold", "0 ResolveHits Hold",
            }, stages.Calls);
            Assert.Same(arrived, stages.Arrived);
            Assert.All(stages.Ticks, t => Assert.Same(first, t));
            Assert.Equal(OrderKind.None, world.Heroes[2].Order);
            Assert.Equal(1, world.Tick);

            // The same again on the next tick, with new tick data, also when nothing arrives.
            stages.Calls.Clear();
            stages.Ticks.Clear();
            var second = simulation.Step(Array.Empty<StampedCommand>());
            Assert.Equal(new[] { "1 Accept None", "1 ApplyOrders None", "1 UpdateAttacks None", "1 Move None", "1 ReleaseAttacks None", "1 ResolveHits None" }, stages.Calls);
            Assert.NotSame(first, second);
            Assert.All(stages.Ticks, t => Assert.Same(second, t));
            Assert.Equal(2, world.Tick);
        }

        [Fact]
        public void Close_clears_what_a_dead_hero_was_doing()
        {
            var world = TestWorlds.Busy();
            var dead = world.Heroes[1];
            dead.Hp = 0;
            var living = world.Heroes[0];
            var place = dead.Position;
            var stages = new Recorder();

            new Simulation(world, stages, stages, stages).Step(Array.Empty<StampedCommand>());

            Assert.Equal((OrderKind.None, EntityIds.None), (dead.Order, dead.OrderTargetId));
            Assert.Null(dead.MoveGoal);
            Assert.Empty(dead.Route);
            Assert.Null(dead.RouteGoal);
            Assert.Null(dead.Windup);
            Assert.Null(dead.Cast);
            Assert.Null(dead.BufferedCast);
            Assert.Null(dead.Guard);
            Assert.Equal(default, dead.MoveRemainder);
            Assert.Equal(place, dead.Position);
            Assert.Equal(OrderKind.Attack, living.Order);
            Assert.NotNull(living.Windup);
            Assert.NotNull(living.Cast);
            Assert.NotNull(living.BufferedCast);
            Assert.NotNull(living.Guard);
            Assert.Equal(2, world.Projectiles.Length); // a shot in the air outlives its owner
            Assert.NotNull(living.MoveGoal);
            Assert.NotEqual(default, living.MoveRemainder);
        }

        [Fact]
        public void Walk_attack_kill()
        {
            var simulation = Duel();
            var attacker = simulation.World.Heroes[0];
            var victim = simulation.World.Heroes[3];
            var events = new List<SimEvent>();

            // They start 136 m apart and walk to 1.4 m from each other. At 5.5 m/s that is 67.3 m in 12.24 s, so 368 ticks.
            simulation.Step(Send(simulation, Walk(0, 1, -700, 2_000), Walk(3, 1, 700, 2_000)));
            for (int i = 0; i < 367; i++) events.AddRange(simulation.Step(Array.Empty<StampedCommand>()).Events);
            Assert.Equal((new Vec2(-700, 2_000), new Vec2(700, 2_000)), (attacker.Position, victim.Position));
            Assert.Equal((OrderKind.None, OrderKind.None), (attacker.Order, victim.Order));
            Assert.Empty(events);

            int start = simulation.World.Tick;
            events.AddRange(simulation.Step(Send(simulation, Attack(0, 2, victim.EntityId))).Events);
            for (int hit = 1; hit <= 12; hit++)
            {
                while (simulation.World.Tick <= start + 30 * (hit - 1) + 6)
                {
                    Assert.Equal(1_200 - 100 * (hit - 1), victim.Hp);
                    events.AddRange(simulation.Step(Array.Empty<StampedCommand>()).Events);
                }
                Assert.Equal(1_200 - 100 * hit, victim.Hp);
            }

            var damage = events.Where(e => e.Kind == SimEventKind.Damage).ToArray();
            Assert.Equal(Enumerable.Range(0, 12).Select(i => start + 30 * i + 6), damage.Select(e => e.Tick));
            Assert.All(damage, e => Assert.Equal((1, 4, 100), (e.SourceId, e.TargetId, e.Amount)));
            Assert.Equal(new[] { 12 }, damage.Where(e => e.Flags == SimEventFlags.Lethal).Select(e => e.CastId));
            Assert.Equal(Enumerable.Range(1, events.Count), events.Select(e => e.Number));

            // The dead obey nothing, and the attacker is done.
            Assert.False(victim.IsAlive);
            var after = simulation.Step(Send(simulation, Walk(3, 2, 9_000, 0)));
            Assert.Single(after.Commands);
            Assert.Empty(after.Events);
            Assert.Equal((OrderKind.None, new Vec2(700, 2_000)), (victim.Order, victim.Position));
            Assert.Equal(OrderKind.None, attacker.Order);
            Assert.Equal(1_200, attacker.Hp);
        }

        [Fact]
        public void Two_heroes_can_kill_each_other_on_one_tick()
        {
            var simulation = Duel();
            var blue = simulation.World.Heroes[0];
            var red = simulation.World.Heroes[3];
            (blue.Position, red.Position) = (new Vec2(-700, 0), new Vec2(700, 0));
            (blue.Hp, red.Hp) = (100, 100);

            simulation.Step(Send(simulation, Attack(0, 1, 4), Attack(3, 1, 1)));
            for (int i = 0; i < 6; i++) simulation.Step(Array.Empty<StampedCommand>());

            Assert.Equal((0, 0), (blue.Hp, red.Hp));
            Assert.All(new[] { blue, red }, h => Assert.Equal((OrderKind.None, (AttackWindup?)null), (h.Order, h.Windup)));
        }

        [Fact]
        public void The_rate_limit_recovers_while_nothing_arrives()
        {
            var simulation = Duel();
            var flood = Enumerable.Range(1, 100).Select(i => Walk(0, i, 0, 0)).ToArray();
            Assert.Equal(10, simulation.Step(Send(simulation, flood)).Rejections.Count);
            foreach (var nothing in CommandScript.Silence(45)) simulation.Step(nothing);
            Assert.Equal(0, simulation.World.Seats[0].CommandLoad);
        }

        [Fact]
        public void T19_same_inputs_same_checksums()
        {
            var events = new List<SimEvent>();
            var refused = new List<RejectReason>();
            var match = LongMatch();
            var first = ChecksumLog.Run(match, CommandScript.Random(Seed, LongRun, AllSeats), tick =>
            {
                events.AddRange(tick.Events);
                refused.AddRange(tick.Rejections.Select(r => r.Reason));
            });
            var second = ChecksumLog.Run(LongMatch(), CommandScript.Random(Seed, LongRun, AllSeats));

            // Every tick, which includes every 30th.
            Assert.Equal(LongRun, first.Count);
            ChecksumLog.AssertSame(first, second);

            // The run was worth comparing: everything that can happen did, someone died, and both teams fought to the end.
            _output.WriteLine($"{events.Count} events, HP at the end: {string.Join(" ", match.World.Heroes.Select(h => h.Hp))}");
            // These heroes have no abilities. JinwooTests.Random_play_replays does the same with them.
            var needsAbilities = new[]
            {
                SimEventKind.CastStarted, SimEventKind.CastReleased, SimEventKind.CastCancelled, SimEventKind.Blocked,
                SimEventKind.ShieldGained, SimEventKind.ShieldDamaged, SimEventKind.StatusApplied, SimEventKind.Executed, SimEventKind.Marked,
            };
            Assert.DoesNotContain(events, e => needsAbilities.Contains(e.Kind));
            Assert.All(Enum.GetValues<SimEventKind>().Except(needsAbilities), kind => Assert.Contains(events, e => e.Kind == kind));
            // A duel has no lanes to ping and nothing to choose: ReplayTests.Claims_are_recorded and SpecMatchTests do that.
            Assert.All(Enum.GetValues<RejectReason>().Where(r => r != RejectReason.UnknownLane && r != RejectReason.UnknownChoice), reason => Assert.Contains(reason, refused));
            Assert.Contains(events, e => e.Flags == SimEventFlags.Lethal);
            Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.Tick > LongRun - 300);
            Assert.All(new[] { Team.Blue, Team.Red }, team => Assert.Contains(match.World.Heroes, h => h.Team == team && h.IsAlive));

            // Two runs in one program can agree and still differ from another computer. This value must be the same everywhere.
            // It changes only when the rules or the state change on purpose. Then old replays are incompatible.
<<<<<<< HEAD
            Assert.Equal("ca89e28caec4705a", first[^1].ToString("x16"));
=======
            Assert.Equal("f789439e85e39021", first[^1].ToString("x16"));
>>>>>>> origin/claude/train-3
        }

        [Fact]
        public void Other_inputs_give_other_checksums()
        {
            var script = CommandScript.Random(Seed, 300, AllSeats);
            var log = ChecksumLog.Run(LongMatch(), script);
            Assert.NotEqual(log[^1], ChecksumLog.Run(LongMatch(seed: Seed + 1), script)[^1]);

            // One more command on tick 77, and the comparison names that tick.
            script[77] = script[77].Append(new StampedCommand(77, Walk(4, 1_000_000, 0, 0))).ToList();
            var changed = ChecksumLog.Run(LongMatch(), script);
            var failure = Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => ChecksumLog.AssertSame(log, changed));
            Assert.StartsWith("First difference on tick 77:", failure.Message);
        }

        [Fact]
        public void A_copy_taken_mid_match_continues_the_same()
        {
            const int ticks = 3_000, ahead = 90;
            var script = CommandScript.Random(Seed, ticks + ahead, AllSeats);
            var simulation = LongMatch();
            var copies = new List<WorldState>();
            var log = ChecksumLog.Run(simulation, script.Take(ticks).Select(arrived =>
            {
                copies.Add(simulation.World.Clone()); // before this tick
                return arrived;
            }));
            log.AddRange(ChecksumLog.Run(simulation, script.Skip(ticks)));

            // Copies from the middle of everything a hero can be doing.
            var picked = copies.Where((_, tick) => tick % 13 == 0).ToList();
            Assert.Contains(picked, w => w.Heroes.Any(h => h.Windup.HasValue));
            Assert.Contains(picked, w => w.Heroes.Any(h => h.Order == OrderKind.Attack && h.MoveGoal.HasValue));
            Assert.Contains(picked, w => w.Heroes.Any(h => h.MoveRemainder != default));
            foreach (var copy in picked)
            {
                int tick = copy.Tick;
                ChecksumLog.AssertSame(log.GetRange(tick, ahead), ChecksumLog.Run(new Simulation(copy), script.GetRange(tick, ahead)), tick);
            }
        }

        [Fact]
        public void Nothing_is_remembered_outside_the_world()
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var stage in new[] { typeof(CommandIntake), typeof(MovementStage), typeof(CombatStage), typeof(CastingStage), typeof(ProjectileStage),
                typeof(LaneStage), typeof(CampStage), typeof(EconomyStage), typeof(EndingStage), typeof(RecallStage), typeof(SmithStage), typeof(SpecStage) })
                // Except working memory, see Stages.cs. That a match can go on from a copy is what A_copy_... tests.
                Assert.Empty(stage.GetFields(all).Where(f => !f.IsLiteral && !(f.IsInitOnly && !f.IsStatic && f.Name.StartsWith("_work"))).Select(f => $"{stage.Name}.{f.Name}"));

            var kept = new[] { typeof(WorldState), typeof(ICommandIntake), typeof(IMovementStage), typeof(ICombatStage), typeof(ICastingStage), typeof(IProjectileStage), typeof(ITerrain[]), typeof(SightMap),
                typeof(ILaneStage), typeof(ICampStage), typeof(IEconomyStage), typeof(IEndingStage), typeof(IRecallStage), typeof(ISmithStage), typeof(ISpecStage), typeof(MatchField) };
            Assert.All(typeof(Simulation).GetFields(all).Where(f => !f.IsLiteral), f =>
            {
                Assert.True(f.IsInitOnly, f.Name);
                Assert.Contains(f.FieldType, kept);
            });
        }

        [Fact]
        public void Mirror_match_is_fair()
        {
            for (ulong seed = 1; seed <= 3; seed++) Check(() => LongMatch(), seed, 3_000);

            int deaths = 0;
            for (ulong seed = 1; seed <= 20; seed++) deaths += Check(DeadlyMatch, seed, 1_200);
            Assert.True(deaths >= 20, $"Only {deaths} heroes died, too few to test who wins.");

            // Returns how many heroes died in the second part.
            static int Check(Func<Simulation> start, ulong seed, int ticks)
            {
                // Random commands, and the same match with east and west swapped.
                var script = CommandScript.Random(seed, ticks, AllSeats);
                var swapped = CommandScript.Mirrored(script);
                Simulation match = start(), mirror = start();
                for (int i = 0; i < ticks; i++)
                {
                    var a = match.Step(script[i]);
                    var b = mirror.Step(swapped[i]);
                    AssertMirrored(match.World, mirror.World);
                    Assert.Equal(Outcomes(a, id => id), Outcomes(b, CommandScript.MirroredId));
                }
                Assert.Contains(match.World.Heroes, h => h.Hp < h.Def.MaxHp);

                // Red does exactly what blue does, swapped. Then neither side may get ahead, whoever comes first in the seat order.
                var blue = CommandScript.Random(seed, ticks, 0, 1, 2);
                var red = CommandScript.Mirrored(blue);
                var even = start();
                for (int i = 0; i < ticks; i++)
                {
                    even.Step(blue[i].Concat(red[i]).ToList());
                    AssertMirrored(even.World, even.World);
                }
                Assert.Contains(even.World.Heroes, h => h.Hp < h.Def.MaxHp);
                return even.World.Heroes.Count(h => !h.IsAlive);
            }
        }

        [Fact]
        public void Runs_fast_enough()
        {
            var script = CommandScript.Random(Seed, LongRun, AllSeats);
            var simulation = LongMatch();
            var clock = Stopwatch.StartNew();
            ChecksumLog.Run(simulation, script);
            clock.Stop();

            _output.WriteLine($"{LongRun} ticks with a checksum each took {clock.ElapsedMilliseconds} ms");
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"{LongRun} ticks took {clock.ElapsedMilliseconds} ms, the limit is 5000.");
        }

        // Cast ids are given out in seat order, so they are the one thing that is not mirrored.
        internal static void AssertMirrored(WorldState world, WorldState mirror)
        {
            foreach (var h in world.Heroes)
            {
                var m = mirror.Heroes[CommandScript.MirroredSeat(h.Seat)];
                bool same = h.Hp == m.Hp && h.Position == Flip(m.Position) && h.MoveRemainder == Flip(m.MoveRemainder)
                    && (h.Facing.X, h.Facing.Y) == (-m.Facing.X, m.Facing.Y)
                    && h.Order == m.Order && h.OrderTargetId == CommandScript.MirroredId(m.OrderTargetId)
                    && h.MoveGoal == (m.MoveGoal is Vec2 goal ? Flip(goal) : (Vec2?)null)
                    && h.Route.SequenceEqual(m.Route.Select(Flip)) && h.RouteGoal == (m.RouteGoal is Vec2 end ? Flip(end) : (Vec2?)null)
                    && h.RoutePlace == Flip(m.RoutePlace)
                    && (h.WayLeftMm, h.ProgressTick, h.NextSearchTick) == (m.WayLeftMm, m.ProgressTick, m.NextSearchTick)
                    && h.Windup?.StartTick == m.Windup?.StartTick
                    && h.Windup?.TargetId == (m.Windup is AttackWindup w ? CommandScript.MirroredId(w.TargetId) : (int?)null)
                    && h.AttackReadyTick == m.AttackReadyTick
                    && Abilities(h, id => id, 1) == Abilities(m, CommandScript.MirroredId, -1);
                if (!same)
                    Assert.Fail($"Seat {h.Seat} is not mirrored after tick {world.Tick - 1}: {Describe(h)} against {Describe(m)}");
            }
            Assert.Equal(Shots(world, id => id, 1), Shots(mirror, CommandScript.MirroredId, -1));
            Assert.Equal(Following(world, id => id, 1), Following(mirror, CommandScript.MirroredId, -1));
        }

        // Everything a hero has from abilities, but the cast id. Pass -1 as east to swap the sides.
        private static string Abilities(HeroState h, Func<int, int> id, int east)
        {
            var text = new List<string> { $"revealed until {h.BrushRevealEndTick}" };
            text.AddRange(h.Abilities.Select(a => $"{a.Charges} charges, next {a.NextChargeTick}, cast from {a.NextCastTick}"));
            if (h.Cast is ActiveCast c) text.Add($"casts {c.Slot} since {c.StartTick} to {c.Aim.X * east} {c.Aim.Y} {c.DashStopped}");
            if (h.BufferedCast is BufferedCast b) text.Add($"then {b.Slot} {b.Sequence} to {b.Aim.X * east} {b.Aim.Y}");
            if (h.Guard is GuardWindow g) text.Add($"guards {g.Facing.X * east} {g.Facing.Y} until {g.EndTick}");
            if (h.DamageBuff is DamageBuff d) text.Add($"bonus {d.BonusBp} until {d.EndTick}");
            text.AddRange(h.Shields.Select(s => $"shield {s.Amount} until {s.EndTick}"));
            // Those of one tick are in the order of their cast ids, so only the content counts.
            text.AddRange(h.Statuses.Select(s => $"{s.Kind} {id(s.SourceId)} {s.AmountBp} until {s.EndTick}").OrderBy(s => s, StringComparer.Ordinal));
            return string.Join(", ", text);
        }

        // The same for the shots, without their ids.
        private static List<string> Shots(WorldState world, Func<int, int> id, int east) => world.Projectiles.Select(p =>
                $"{id(p.OwnerId)} {p.StartTick} {p.Origin.X * east} {p.Origin.Y} {p.Direction.X * east} {p.Direction.Y} {p.AttackerBp} "
                + $"{p.Shot.Damage} {p.Shot.WidthMm} {p.Shot.RangeMm} {p.Shot.SpeedMmPerSec} {p.Shot.Pierces} {p.Shot.ExecuteBelowBp} "
                + $"{(east == 1) == (p.TargetTeam == Team.Red)} {string.Join(",", p.HitIds.Select(id).Order())}")
            .OrderBy(s => s, StringComparer.Ordinal).ToList();

        private static List<string> Following(WorldState world, Func<int, int> id, int east) => world.FollowingShots.Select(s =>
                $"{id(s.OwnerId)} to {id(s.TargetId)} {s.StartTick} {s.Place.X * east} {s.Place.Y} {s.AttackerBp} {s.Damage} {s.SpeedMmPerSec}")
            .OrderBy(s => s, StringComparer.Ordinal).ToList();

        private static Vec2 Flip(Vec2 v) => new Vec2(-v.X, v.Y);

        private static string Describe(HeroState h) => Basics(h) + " " + Abilities(h, id => id, 1);

        private static string Basics(HeroState h) =>
            $"{h.Position} {h.MoveRemainder} hp {h.Hp} {h.Order} {h.OrderTargetId} goal {h.MoveGoal} windup {h.Windup?.StartTick} ready {h.AttackReadyTick}";

        // What happened to whom, in an order that does not depend on the seats.
        internal static List<string> Outcomes(TickData tick, Func<int, int> id) =>
            tick.Events.Select(e => $"{e.Kind} {id(e.SourceId)} {id(e.TargetId)} {e.Amount} {e.Flags}").OrderBy(s => s, StringComparer.Ordinal).ToList();
    }
}
