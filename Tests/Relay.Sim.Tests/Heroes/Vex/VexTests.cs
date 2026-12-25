using Relay.Sim;
using Relay.Sim.Tests.Combat;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Heroes.Vex
{
    /// <summary>Vex as a player has the hero. All numbers here come from SPEC sections 11, 15, 37 and 38 and from docs/design/STATS.md.</summary>
    public class VexTests
    {
        private static readonly int[] AllSeats = { 0, 1, 2, 3, 4, 5 };

        /// <summary>Lasts through everything here. He can guard like Jinwoo and dash like him.</summary>
        private static readonly HeroDef Tough = new HeroDef(100_000, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0), w: JinwooKit.Hero.W, e: JinwooKit.Hero.E);

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        /// <summary>Vex at zero, with Afterimage from the start.</summary>
        private static PracticeMatch Match(params Vec2[] enemies) => new PracticeMatch(VexKit.Practice, Tough, enemies);

        /// <summary>He is marked already, for long.</summary>
        private static PracticeMatch Marked(params Vec2[] enemies)
        {
            var match = Match(enemies);
            match.Hero.Mark = new HeroMark(4, 1_000, 10_000);
            return match;
        }

        [Fact]
        public void Numbers()
        {
            HeroDef vex = VexKit.Hero;
            Assert.Equal((940, 5_800, 500), (vex.MaxHp, vex.SpeedMmPerSec, vex.RadiusMm));
            Assert.Equal((86, 1_900, 27, 6, 0), (vex.Basic.Damage, vex.Basic.RangeMm, vex.Basic.PeriodTicks, vex.Basic.WindupTicks, vex.Basic.ProjectileSpeedMmPerSec));
            Assert.Equal(new[] { 150, 270, 270, 1_350 }, new[] { vex.Q!, vex.W!, vex.E!, vex.R! }.Select(a => a.CooldownTicks));
            Assert.Equal(new[] { 1, 1, 1, 3 }, new[] { vex.Q!, vex.W!, vex.E!, vex.R! }.Select(a => a.FromLevel));
            Assert.Equal((1, 260), (VexKit.Practice.R!.FromLevel, VexKit.Practice.R.Echo!.Value.Damage));
        }

        [Fact]
        public void Twin_Cut()
        {
            // Two cuts, on 5 and 14, each on everyone within 2.5 m and 45 degrees to either side. He acts again on 20.
            var match = Match(At(2_500, 0), At(1_700, 1_699), At(1_700, -1_800));
            match.At(0, Verb.CastQ, 1_000).At(15, Verb.AttackTarget, target: 4).Until(30);
            Assert.Equal(new[] { 5, 14 }, match.TicksOf(SimEventKind.CastReleased));
            Assert.Equal(new[] { (5, 90), (14, 90) }, match.LossesOf(match.Enemy).Take(2));
            Assert.Equal(new[] { (5, 90), (14, 90) }, match.LossesOf(match.World.Heroes[4]));
            Assert.Empty(match.LossesOf(match.World.Heroes[5]));
            Assert.Equal(20, match.TicksOf(SimEventKind.AttackStarted).First());
            Assert.Equal((0, 150), (match[AbilitySlot.Q].Charges, match[AbilitySlot.Q].NextChargeTick));
            Assert.DoesNotContain(Match(At(2_501, 0)).At(0, Verb.CastQ, 1_000).Until(20).Events, e => e.Kind == SimEventKind.Damage);

            // He walks as always meanwhile, and so the second cut finds someone who walks away.
            var chase = Match(At(1_500, 0)).At(0, Verb.Move, 9_000).At(0, Verb.CastQ, 1_000).At(0, Verb.Move, 30_000, seat: 3).Until(20);
            Assert.Equal(new[] { 5, 14 }, chase.LossesOf(chase.Enemy).Select(l => l.Tick));
            Assert.Equal(At(20 * 5_800 / 30, 0).X, chase.Hero.Position.X, 5.0);

            // Minions and camps are cut too, and nobody marks them.
            var battle = new UnitBattle(hero: VexKit.Practice).Place(0, 0, 0);
            int minion = battle.Minion(Team.Red, 1_500, 0);
            battle.Send(0, Verb.CastQ, x: 1_000).Until(20);
            Assert.Equal(new[] { (minion, 90), (minion, 90) }, battle.Hits.Where(h => h.Target == minion).Select(h => (h.Target, h.Amount)));
            Assert.Null(battle.World.Heroes[0].Mark);
        }

        [Fact]
        public void The_first_who_does_not_block_is_marked()
        {
            // The nearer one, for 4 seconds from the cut. The second cut changes nothing.
            var match = Match(At(2_000, 0), At(1_500, 0)).At(0, Verb.CastQ, 1_000).Until(6);
            Assert.Equal(new HeroMark(5, match.Events.First(e => e.Kind == SimEventKind.CastStarted).CastId, 125), match.Hero.Mark);
            Assert.Equal((5, 5, 120), match.Events.Where(e => e.Kind == SimEventKind.Marked).Select(e => (e.Tick, e.TargetId, e.Amount)).Single());
            match.World.Heroes[4].Position = At(9_000, 0);
            Assert.Equal(5, match.Until(125).Hero.Mark?.TargetId);
            Assert.Single(match.Events, e => e.Kind == SimEventKind.Marked);
            Assert.Null(match.Until(126).Hero.Mark);

            // Equally near: the lower id. On the other side of the map it is the same rule.
            Assert.Equal(4, Match(At(1_500, 200), At(1_500, -200)).At(0, Verb.CastQ, 1_000).Until(6).Hero.Mark?.TargetId);

            // Whoever guards is passed over. When he is alone, the second cut marks him if his guard is down by then.
            var guarded = Match(At(1_500, 0), At(2_300, 0)).At(3, Verb.CastW, -1_000, seat: 3);
            guarded.Until(3);
            Assert.Equal(5, Restart(guarded).Until(9).Hero.Mark?.TargetId);
            var alone = Match(At(1_500, 0)).At(0, Verb.CastQ, 1_000).At(2, Verb.CastW, -1_000, seat: 3).At(11, Verb.CastW, -1_000, seat: 3).Until(12);
            Assert.Null(alone.Hero.Mark);
            Assert.Equal(14 + 120, alone.Until(15).Hero.Mark?.EndTick);

            // The next Twin Cut marks someone else, and the old mark is gone.
            var next = Match(At(1_500, 0), At(-1_500, 0)).At(0, Verb.CastQ, 1_000).At(150, Verb.CastQ, -1_000).Until(150);
            next.Hero.Mark = new HeroMark(4, 1, 1_000);
            Assert.Equal(5, next.Until(156).Hero.Mark?.TargetId);

            static PracticeMatch Restart(PracticeMatch m) => m.At(3, Verb.CastQ, 1_000);
        }

        [Fact]
        public void A_mark_ends_with_either_of_the_two()
        {
            foreach (int dead in new[] { 0, 3 })
            {
                var match = Marked(At(1_500, 0)).At(0, Verb.AttackTarget, target: 4).At(0, Verb.AttackTarget, target: 1, seat: 3).Until(6);
                Assert.NotNull(match.Hero.Mark);
                match.World.Heroes[dead].Hp = 1;
                match.Until(7);
                Assert.False(match.World.Heroes[dead].IsAlive);
                Assert.Null(match.Hero.Mark);
            }

            // Nobody marks someone whom the same cut kills.
            var last = Match(At(1_500, 0));
            last.Enemy.Hp = 80;
            last.At(0, Verb.CastQ, 1_000).Until(6);
            Assert.False(last.Enemy.IsAlive);
            Assert.Null(last.Hero.Mark);
            Assert.DoesNotContain(last.Events, e => e.Kind == SimEventKind.Marked);

            // Nor someone who dies of another cut on the same tick.
            var both = Match(At(1_500, 0));
            both.World.Heroes[1].Position = At(1_500, 1_200);
            both.Enemy.Hp = 150;
            both.At(0, Verb.CastQ, 1_000).At(0, Verb.CastQ, 0, -1_000, seat: 1).Until(6);
            Assert.False(both.Enemy.IsAlive);
            Assert.DoesNotContain(both.Events, e => e.Kind == SimEventKind.Marked);
        }

        [Fact]
        public void Shed()
        {
            // The enemy strikes on 6. The blow is gone and so are both slows, but the root stays.
            var match = Match(At(1_500, 0)).At(0, Verb.AttackTarget, target: 1, seat: 3).At(3, Verb.CastW, 1_000);
            Status slow = new Status(StatusKind.Slow, 4, 2_500, 90), other = new Status(StatusKind.Slow, 5, 3_000, 80), root = new Status(StatusKind.Root, 4, 0, 60);
            match.Hero.Statuses = new[] { slow, root, other };
            match.Until(6);
            Assert.Equal(3, match.Hero.Statuses.Length);
            match.Until(7);
            Assert.Equal((940, null), (match.Hero.Hp, match.Hero.Guard));
            Assert.Equal(new[] { root }, match.Hero.Statuses);
            Assert.Equal((0, 273), (match[AbilitySlot.W].Charges, match[AbilitySlot.W].NextChargeTick));

            // Without a hit nothing happens, and the block of a minion frees nobody.
            var idle = Match(At(9_000, 0)).At(0, Verb.CastW, 1_000);
            idle.Hero.Statuses = new[] { slow };
            Assert.Single(idle.Until(20).Hero.Statuses);
            var battle = new UnitBattle(hero: VexKit.Practice).Place(0, 0, 0);
            int minion = battle.Minion(Team.Red, 1_000, 0);
            battle.World.Heroes[0].Statuses = new[] { slow };
            battle.Units.At(3, tick => tick.Hits.Add(new PendingHit(battle.World.TakeCastId(), minion, 1, 20, toSource: At(1_000, 0))));
            battle.Send(0, Verb.CastW, x: 1_000).Until(4);
            Assert.Equal(SimEventKind.Blocked, battle.Hits.Single().Kind);
            Assert.Single(battle.World.Heroes[0].Statuses);
        }

        [Fact]
        public void Lunge_needs_someone_marked_in_sight_and_near()
        {
            // It costs nothing when it is refused.
            var nobody = Match(At(3_000, 0)).At(0, Verb.CastE, 1_000).Until(1);
            Assert.Equal(new[] { (0, CastRefusalReason.NoMark) }, nobody.Refusals);
            Assert.Equal((1, 0), (nobody[AbilitySlot.E].Charges, nobody[AbilitySlot.E].NextChargeTick));
            Assert.Null(nobody.Hero.Cast);

            Assert.Empty(Marked(At(6_000, 0)).At(0, Verb.CastE, 1_000).Until(1).Refusals);
            Assert.Equal(CastRefusalReason.NoMark, Marked(At(6_001, 0)).At(0, Verb.CastE, 1_000).Until(1).Refusals.Single().Reason);

            // In brush nobody sees him, however near he is. Whoever strikes from it is seen.
            foreach (bool isRevealed in new[] { false, true })
            {
                var brush = new SightMap(Array.Empty<MapRect>(), new[] { new MapRect(At(2_000, -2_000), At(6_000, 2_000)) });
                var world = new WorldState(1, new[] { VexKit.Practice, Tough, Tough, Tough, Tough, Tough });
                world.Heroes[0].Position = default;
                world.Heroes[3].Position = At(4_500, 0);
                world.Heroes[0].Mark = new HeroMark(4, 1_000, 10_000);
                if (isRevealed) world.Heroes[3].BrushRevealEndTick = 100;
                var tick = new TickData(world, OpenTerrain.Instance, brush);
                tick.Commands.Add(new StampedCommand(0, new Command(0, 1, 0, Verb.CastE, 0, 1_000, 0)));
                new CastingStage().StartCasts(world, tick);
                Assert.Equal(isRevealed, world.Heroes[0].Cast.HasValue);
                Assert.Equal(isRevealed ? 0 : 1, tick.CastRefusals.Count);
            }
        }

        [Fact]
        public void Lunge()
        {
            // Wherever he points. Eight equal steps up to the body, the hit with the last one, and he acts again at once.
            var match = Marked(At(0, 5_000)).At(0, Verb.CastE, -9_000).At(0, Verb.AttackTarget, target: 4).Until(1);
            Assert.Equal(At(0, 500), match.Hero.Position);
            Assert.Equal(At(0, 3_500), match.Until(7).Hero.Position);
            Assert.Empty(match.LossesOf(match.Enemy));
            Assert.Equal(At(0, 4_000), match.Until(8).Hero.Position);
            Assert.Equal(new[] { (7, 100) }, match.LossesOf(match.Enemy));
            Assert.Equal(new[] { 8 }, match.Until(14).TicksOf(SimEventKind.AttackStarted));
            Assert.Equal((0, 270), (match[AbilitySlot.E].Charges, match[AbilitySlot.E].NextChargeTick));
            Assert.Equal(new LeapTrail(4, default, At(0, 4_000), At(0, 5_000), 8 + 90), match.Hero.Trail);

            // As long for someone who stands right there, so that a press just before it always blocks it.
            var close = Marked(At(1_000, 0)).At(0, Verb.CastE, 1_000).At(6, Verb.CastW, -1_000, seat: 3).Until(13);
            Assert.Equal(default, close.Hero.Position);
            Assert.Equal((7, 100), close.Events.Where(e => e.Kind == SimEventKind.Blocked).Select(e => (e.Tick, e.Amount)).Single());
            Assert.Empty(close.LossesOf(close.Enemy));
            Assert.NotNull(close.Hero.Mark); // only the time ends it
        }

        [Fact]
        public void Lunge_follows_him_but_not_forever()
        {
            // Someone who walks is hit, whichever way.
            foreach (var goal in new[] { At(30_000, 0), At(4_000, 30_000), At(-30_000, 0) })
            {
                var match = Marked(At(4_000, 0)).At(0, Verb.Move, goal.X, goal.Y, seat: 3).At(2, Verb.CastE, 1_000).Until(9);
                Vec2 there = match.Enemy.Position; // on the last step he looks there too
                match.Until(10);
                Assert.Equal(Direction.From(there - match.Hero.Trail!.Value.From).Y > 0, match.Hero.Cast?.Aim.Y > 0 || match.Hero.Facing.Y > 0);
                Assert.Equal(there, match.Hero.Trail!.Value.Goal);
                Assert.Equal(match.Hero.Facing, match.Hero.Cast!.Value.Aim);
                Assert.Equal(new[] { 9 }, match.LossesOf(match.Enemy).Select(l => l.Tick));
            }

            // It makes at most 6 m in 8 ticks. So whoever dashes away as soon as he sees it gets out, from near and from far. On the last moment nobody does.
            foreach (var (distance, dashes, isHit) in new[] { (5_800, 1, false), (2_500, 1, false), (2_500, 7, true) })
            {
                var match = Marked(At(distance, 0)).At(0, Verb.CastE, 1_000).At(dashes, Verb.CastE, 1_000, seat: 3).Until(8);
                Assert.Equal(isHit ? 1 : 0, match.LossesOf(match.Enemy).Length);
                Assert.True(match.Hero.Position.X <= 6_000);
            }

            // Two meters from middle to middle is near enough, one millimetre more is not.
            foreach (var (gap, isHit) in new[] { (2_000, true), (2_001, false) })
            {
                var match = Marked(At(4_000, 0)).At(0, Verb.CastE, 1_000).Until(7);
                match.Enemy.Position = match.Hero.Position + At(0, 9_000);
                match.Hero.Cast = new ActiveCast(1, AbilitySlot.E, 0, Direction.From(At(1, 0)), dashStopped: true);
                match.Enemy.Position = match.Hero.Position + At(0, gap);
                Assert.Equal(isHit ? 1 : 0, match.Until(8).LossesOf(match.Enemy).Length);
            }
        }

        [Fact]
        public void Lunge_goes_through_the_others_and_stops_at_walls_and_roots()
        {
            // Two others stand in the way, one of them right where he comes down. Nobody but the marked one is hit, and nobody is pushed.
            var match = Marked(At(5_000, 0), At(2_500, 0), At(4_000, 300)).At(0, Verb.CastE, 1_000).Until(20);
            Assert.Equal(new[] { 4 }, match.Events.Where(e => e.Kind == SimEventKind.Damage).Select(e => e.TargetId));
            Assert.Equal(new[] { At(5_000, 0), At(2_500, 0), At(4_000, 300) }, match.World.Heroes.Skip(3).Select(h => h.Position));
            Assert.All(match.World.Heroes.Skip(3), h => Assert.True((h.Position - match.Hero.Position).Length >= 999));

            // Someone steps into him while he has no body, because he was at his target from the start. When he comes down he makes room, and not the other one.
            var crowded = Marked(At(1_000, 0), At(-300, 600)).At(0, Verb.CastE, 1_000).Until(9);
            Assert.Equal(At(-300, 600), crowded.World.Heroes[4].Position);
            Assert.True((crowded.World.Heroes[4].Position - crowded.Hero.Position).Length >= 999);

            // A root in the air: he comes down and hits nobody from there, unless he is there already.
            var rooted = Marked(At(5_000, 0)).At(0, Verb.CastE, 1_000).Until(3);
            rooted.Hero.Statuses = new[] { new Status(StatusKind.Root, 4, 0, 90) };
            rooted.Until(13);
            Assert.Equal((At(1_500, 0), 0), (rooted.Hero.Position, rooted.LossesOf(rooted.Enemy).Length));
            Assert.Equal(At(1_500, 0), rooted.Hero.Trail!.Value.To);

            // A stun ends all of it.
            var stunned = Marked(At(3_000, 0)).At(0, Verb.CastE, 1_000).Until(6);
            stunned.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 20) };
            Assert.Empty(stunned.Until(20).LossesOf(stunned.Enemy));
            Assert.Equal(new[] { 6 }, stunned.TicksOf(SimEventKind.CastCancelled));
        }

        [Fact]
        public void Lunge_goes_on_to_where_he_was_seen_last()
        {
            // He is out of sight from tick 3 on, and walks to the side.
            var match = Marked(At(5_000, 0)).At(0, Verb.CastE, 1_000).Until(3);
            match.Hero.Trail = new LeapTrail(5, default, match.Hero.Position, At(5_000, 0), 98);
            match.World.Heroes[4].Hp = 0;
            Assert.Equal(At(4_000, 0), match.Until(9).Hero.Position);
        }

        [Fact]
        public void Lunge_does_not_look_into_brush()
        {
            // He dashes on into brush while the leap is in the air. Where he goes from there Vex is not told, not even by the way he flies: his player reads the goal.
            var brush = new SightMap(Array.Empty<MapRect>(), new[] { new MapRect(At(3_000, -2_000), At(9_000, 2_000)) });
            var world = new WorldState(1, new[] { VexKit.Practice, Tough, Tough, Tough, Tough, Tough });
            for (int seat = 0; seat < WorldState.SeatCount; seat++) world.Heroes[seat].Position = At(-28_000 + 2_000 * seat, -12_000);
            world.Heroes[0].Position = At(-2_000, 0);
            world.Heroes[3].Position = At(2_700, 0);
            world.Heroes[0].Mark = new HeroMark(4, 1_000, 10_000);
            var grid = new NavGrid(At(-30_000, -15_000), 240, 120, Enumerable.Repeat(true, 240 * 120).ToArray(), Grids.HeroRadius);
            var match = new Simulation(world, new StageSet(), new MatchMap(brush, new[] { grid }));
            match.Step(new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastE, 0, 1, 0)), new StampedCommand(0, new Command(3, 1, 0, Verb.CastE, 0, 1_000, 0)) });
            for (int i = 0; i < 8; i++)
            {
                match.Step(Array.Empty<StampedCommand>());
                Assert.True(world.Heroes[3].Position.X > 3_900);
                Assert.Equal(At(2_700, 0), world.Heroes[0].Trail!.Value.Goal);
                Assert.Equal(0, world.Heroes[0].Position.Y);
            }
        }

        [Fact]
        public void A_waiting_lunge_looks_for_the_mark_when_it_starts()
        {
            // Twin Cut and Lunge pressed one after the other: the mark comes on 5, and Lunge on 20.
            var match = Match(At(1_500, 0)).At(0, Verb.CastQ, 1_000).At(1, Verb.CastE, 1_000).Until(30);
            Assert.Empty(match.Refusals);
            Assert.Equal(new[] { 0, 20 }, match.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(new[] { (5, 90), (14, 90), (27, 100) }, match.LossesOf(match.Enemy));

            // Cut the air, and it is refused when its turn comes.
            var air = Match(At(4_000, 0)).At(0, Verb.CastQ, 1_000).At(1, Verb.CastE, 1_000).Until(30);
            Assert.Equal(new[] { (20, CastRefusalReason.NoMark) }, air.Refusals);
            Assert.Equal(1, air[AbilitySlot.E].Charges);

            // Afterimage before there was a Lunge says so at once, and does not push the waiting Lunge out.
            var hasty = Match(At(1_500, 0)).At(0, Verb.CastQ, 1_000).At(1, Verb.CastE, 1_000).At(2, Verb.CastR, 1_000).Until(30);
            Assert.Equal(new[] { (2, CastRefusalReason.NoTrail) }, hasty.Refusals);
            Assert.Equal(new[] { 0, 20 }, hasty.TicksOf(SimEventKind.CastStarted));
        }

        [Fact]
        public void Afterimage()
        {
            // The whole combination. Pressed in the leap, it waits for its end, and strikes 17 ticks after its own start.
            var match = Marked(At(5_000, 0), At(2_000, 1_250), At(2_000, -1_251));
            match.World.Heroes[1].Position = At(3_000, 0);
            match.At(0, Verb.CastE, 1_000).At(1, Verb.CastR, -1_000)
                .At(8, Verb.Move, 9_000, 9_000).Until(40);
            Assert.Equal(new[] { 0, 8 }, match.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(new[] { (7, 100), (25, 260) }, match.LossesOf(match.Enemy));
            Assert.Equal(new[] { (25, 260) }, match.LossesOf(match.World.Heroes[4])); // right on its edge
            Assert.Empty(match.LossesOf(match.World.Heroes[5]));
            Assert.Empty(match.LossesOf(match.World.Heroes[1])); // a friend on the strip
            Assert.Null(match.Hero.Trail); // once
            Assert.True(match.Hero.Position.Y > 4_000); // he walked meanwhile
            Assert.Equal((0, 8 + 1_350), (match[AbilitySlot.R].Charges, match[AbilitySlot.R].NextChargeTick));

            // It is on the ground: no guard stops it, and whoever has walked out of it is safe.
            var guarded = Marked(At(3_000, 0)).At(0, Verb.CastE, 1_000).At(13, Verb.CastR).At(28, Verb.CastW, -1_000, seat: 3).Until(31);
            Assert.Equal(260, guarded.LossesOf(guarded.Enemy).Last().Amount);
            var gone = Marked(At(3_000, 0)).At(0, Verb.CastE, 1_000).At(13, Verb.CastR).At(20, Verb.Move, 3_000, 9_000, seat: 3).Until(40);
            Assert.Single(gone.LossesOf(gone.Enemy));

            // A stun before it strikes ends it, and so does his death.
            var stunned = Marked(At(3_000, 0)).At(0, Verb.CastE, 1_000).At(13, Verb.CastR).Until(29);
            stunned.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 60) };
            Assert.Single(stunned.Until(50).LossesOf(stunned.Enemy));
            var dead = Marked(At(3_000, 0)).At(0, Verb.CastE, 1_000).At(13, Verb.CastR).Until(29);
            dead.Hero.Hp = 0;
            Assert.Null(dead.Until(30).Hero.Trail);
            Assert.Single(dead.Until(50).LossesOf(dead.Enemy));
        }

        [Fact]
        public void Afterimage_comes_within_3_seconds_of_the_arrival()
        {
            // He is there when tick 8 begins. A press on 97 is in time, and then it does not matter that the time runs out before it strikes.
            foreach (var (press, works) in new[] { (97, true), (98, false) })
            {
                var match = Marked(At(3_000, 0)).At(0, Verb.CastE, 1_000).At(press, Verb.CastR).Until(press + 20);
                Assert.Equal(works ? 0 : 1, match.Refusals.Count(r => r.Reason == CastRefusalReason.NoTrail));
                Assert.Equal(works ? new[] { 7, press + 17 } : new[] { 7 }, match.LossesOf(match.Enemy).Select(l => l.Tick));
                Assert.Equal(works ? 0 : 1, match[AbilitySlot.R].Charges);
            }
            Assert.Equal(CastRefusalReason.NoTrail, Match(At(3_000, 0)).At(0, Verb.CastR, 1_000).Until(1).Refusals.Single().Reason);
        }

        [Fact]
        public void Afterimage_hits_minions_and_never_a_gate()
        {
            var battle = new UnitBattle(hero: VexKit.Practice).Place(0, 0, 0).Place(3, 5_000, 0);
            int minion = battle.Minion(Team.Red, 2_000, 0);
            battle.Until(1);
            battle.World.Heroes[0].Trail = new LeapTrail(4, default, At(4_000, 0), default, 100);
            battle.Send(0, Verb.CastR).Until(30);
            Assert.Contains((minion, 260), battle.Hits.Select(h => (h.Target, h.Amount)));

            Assert.True(battle.World.TryFind(EntityIds.FirstStructure, out var structure));
            Assert.True(Echoes.Touches(structure.Place, structure.Place, 1_500, structure.Place, 500));
            battle = new UnitBattle(hero: VexKit.Practice).Place(3, 0, -30_000);
            battle.Until(1);
            foreach (var hostile in battle.World.Structures.Where(s => s.Team == Team.Red)) structure = battle.World.TryFind(hostile.Id, out var found) ? found : structure;
            battle.World.Heroes[0].Trail = new LeapTrail(4, structure.Place - At(3_000, 0), structure.Place, default, 100);
            battle.Send(0, Verb.CastR).Until(30);
            Assert.Equal(structure.Hp, battle.HpOf(structure.Id));
        }

        [Fact]
        public void No_button_alone_kills_a_healthy_hero()
        {
            // Of any hero, at any level both have, and not even Lunge and Afterimage together. Without items: those are for the ticket that brings them.
            foreach (var other in new[] { StatTable.Jinwoo, StatTable.Braum, StatTable.Kite, StatTable.Sable, StatTable.Vex, StatTable.Mira })
                for (int level = 1; level <= StatTable.MostLevel; level++)
                {
                    StatSheet mine = StatTable.Vex.At(level), his = other.At(level);
                    int Of(AmountId id)
                    {
                        var amount = StatTable.Vex.Ability(id);
                        int resist = his[amount.Hit == HitKind.Magic ? StatKind.MagicResist : StatKind.Armor];
                        return StatFormulas.Damage(mine.AmountOf(amount), DamageFormula.FullBp, DamageFormula.FullBp, resist);
                    }
                    int health = his[StatKind.Health];
                    Assert.True(2 * Of(AmountId.VexQ) < health / 2 && Of(AmountId.VexR) < health / 2, $"{other.Name} at {level}");
                    Assert.True(Of(AmountId.VexLeap) + Of(AmountId.VexR) < health / 2, $"{other.Name} at {level}");
                }
        }

        /// <summary>One of each on each side, and nobody comes back from death here.</summary>
        private static Simulation LongMatch()
        {
            var team = new[] { With(VexKit.Practice, 200_000), With(BraumKit.Practice, 200_000), With(KiteKit.Practice, 200_000) };
            return new Simulation(2026, team.Concat(team).ToArray());

            static HeroDef With(HeroDef h, int maxHp) => new HeroDef(maxHp, h.SpeedMmPerSec, h.RadiusMm, h.Basic, h.Q, h.W, h.E, h.R);
        }

        [Fact]
        public void Random_play_replays()
        {
            const int ticks = 10_000;
            var simulation = LongMatch();
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current);
            var events = new List<SimEvent>();
            var original = new List<ulong>();
            foreach (var arrived in CommandScript.RandomWithCasts(5, ticks, AllSeats))
            {
                events.AddRange(recorder.Step(arrived).Events);
                original.Add(TestWorlds.Checksum(simulation.World));
            }

            // Every tick, played again from the bytes of the file.
            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var replay, out _));
            var player = new ReplayPlayer(replay!);
            var played = new List<ulong>();
            while (!player.IsAtEnd)
            {
                player.Step();
                played.Add(TestWorlds.Checksum(player.World));
            }
            ChecksumLog.AssertSame(original, played);
            var verdict = ReplayVerifier.Verify(replay!, RulesVersion.Current);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);

            // It was worth playing: both used and hit with everything, and blocked. With other rules another seed may be needed.
            foreach (int vex in new[] { 1, 4 })
            {
                foreach (var slot in Enum.GetValues<AbilitySlot>())
                    Assert.Contains(events, e => e.Kind == SimEventKind.CastStarted && e.SourceId == vex && e.Amount == (int)slot);
                foreach (int damage in new[] { 86, 90, 100, 260 })
                    Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.SourceId == vex && e.Amount == damage);
                Assert.Contains(events, e => e.Kind == SimEventKind.Blocked && e.TargetId == vex);
            }
            Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.Tick > ticks - 300);

            // The same on every computer. It changes only together with RulesVersion.
<<<<<<< HEAD
            Assert.Equal("d94460e43109cd27", original[^1].ToString("x16"));
=======
            Assert.Equal("85efb98f396d67db", original[^1].ToString("x16"));
>>>>>>> origin/claude/train-3
        }

        [Fact]
        public void Random_play_stays_mirrored()
        {
            int leaps = 0, echoes = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                const int ticks = 3_000;
                var script = CommandScript.RandomWithCasts(seed, ticks, AllSeats);
                var swapped = CommandScript.Mirrored(script);
                Simulation match = LongMatch(), mirror = LongMatch();
                for (int i = 0; i < ticks; i++)
                {
                    var a = match.Step(script[i]);
                    var b = mirror.Step(swapped[i]);
                    SimulationTests.AssertMirrored(match.World, mirror.World);
                    Assert.Equal(SimulationTests.Outcomes(a, id => id), SimulationTests.Outcomes(b, CommandScript.MirroredId));
                    leaps += a.Events.Count(e => e.Kind == SimEventKind.CastStarted && e.SourceId == 1 && e.Amount == (int)AbilitySlot.E);
                    echoes += a.Events.Count(e => e.Kind == SimEventKind.CastReleased && e.SourceId == 1 && e.Amount == (int)AbilitySlot.R);
                }

                // Red does exactly what blue does, swapped, in one match.
                var blue = CommandScript.RandomWithCasts(seed, ticks, 0, 1, 2);
                var red = CommandScript.Mirrored(blue);
                var even = LongMatch();
                for (int i = 0; i < ticks; i++)
                {
                    even.Step(blue[i].Concat(red[i]).ToList());
                    SimulationTests.AssertMirrored(even.World, even.World);
                }
            }
            Assert.True(leaps > 10 && echoes > 0, $"{leaps} leaps and {echoes} afterimages.");
        }
    }
}
