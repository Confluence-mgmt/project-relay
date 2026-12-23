using Relay.Sim;
using Relay.Sim.Tests.Movement;

namespace Relay.Sim.Tests.Heroes.Jinwoo
{
    /// <summary>Hundred Fists on the move (ruling R33). It runs for 57 ticks and hits on 5, 14, 23, 32 and 48.</summary>
    public class WalkingCastTests
    {
        private static readonly Direction East = Direction.From(new Vec2(1, 0));
        private static readonly Direction South = Direction.From(new Vec2(0, -1));
        private static readonly int[] HitTicks = { 5, 14, 23, 32, 48 };
        private static readonly (int, int)[] AllFive = { (5, 55), (14, 55), (23, 55), (32, 55), (48, 200) };

        /// <summary>Lasts through everything here.</summary>
        private static readonly HeroDef Tough = new HeroDef(100_000, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0));

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        /// <summary>What a walk of this many ticks covers at 5.5 m/s, to the nearest millimetre.</summary>
        private static int Walked(int ticks) => (int)IntMath.DivRound(5_500L * ticks, 30);

        private static PracticeMatch Match(params Vec2[] enemies) => new PracticeMatch(JinwooKit.Practice, Tough, enemies);

        // The press is on tick 10 and the last tick of Q is 66. An order on tick 10 comes before the press on the same tick.
        [Theory]
        [InlineData(0)]
        [InlineData(10)]
        [InlineData(11)]
        [InlineData(30)]
        [InlineData(66)]
        public void Moves_during_q(int orderTick)
        {
            var match = Match();
            for (int tick = 0; tick < 80; tick++)
            {
                if (tick == orderTick) match.At(tick, Verb.Move, 0, -20_000);
                if (tick == 10) match.At(tick, Verb.CastQ, 1_000);
                match.Until(tick + 1);
                Assert.Equal((tick, At(0, -Walked(Math.Max(0, tick + 1 - orderTick)))), (tick, match.Hero.Position));
                if (tick < orderTick) continue;
                // He looks where he punches, and turns to where he goes when it is over.
                Assert.Equal((tick, tick >= 10 && tick < 67 ? East : South), (tick, match.Hero.Facing));
            }
            Assert.Equal(new[] { 10 }, match.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(HitTicks.Select(t => 10 + t), match.TicksOf(SimEventKind.CastReleased));
            Assert.Equal(220, match[AbilitySlot.Q].NextChargeTick);
        }

        [Fact]
        public void Turns_and_stops_during_q()
        {
            var match = Match().At(0, Verb.Move, 0, 20_000).At(0, Verb.CastQ, 1_000);
            Assert.Equal(At(0, Walked(20)), match.Until(20).Hero.Position);
            Assert.Equal(At(-Walked(20), Walked(20)), match.At(20, Verb.Move, -20_000, Walked(20)).Until(40).Hero.Position);
            match.At(40, Verb.Stop);
            Assert.Equal(At(-Walked(20), Walked(20)), match.Until(70).Hero.Position);
            Assert.Equal(East, match.Hero.Facing);
            Assert.Equal(5, match.TicksOf(SimEventKind.CastReleased).Length);

            // A goal he reaches during it ends the order as always.
            var arrives = Match().At(0, Verb.CastQ, 1_000).At(0, Verb.Move, 0, 1_000).Until(20);
            Assert.Equal((At(0, 1_000), OrderKind.None, East), (arrives.Hero.Position, arrives.Hero.Order, arrives.Hero.Facing));
            Assert.NotNull(arrives.Hero.Cast);
        }

        [Fact]
        public void Hits_from_where_he_stands()
        {
            // He walks north and punches east. On the five hits he is at 1.1, 2.75, 4.4, 6.05 and 8.983 m. The three stand so that
            // each is in reach of one hit only: the first, the third, and the cross, which alone reaches past 2.8 m.
            var match = Match(At(1_500, 1_100), At(1_500, 4_400), At(3_100, 8_983));
            match.At(0, Verb.CastQ, 1_000).At(0, Verb.Move, 0, 20_000).Until(57);
            Assert.Equal(HitTicks, match.TicksOf(SimEventKind.CastReleased));
            Assert.Equal(new[] { (5, 55) }, match.LossesOf(match.World.Heroes[3]));
            Assert.Equal(new[] { (23, 55) }, match.LossesOf(match.World.Heroes[4]));
            Assert.Equal(new[] { (48, 200) }, match.LossesOf(match.World.Heroes[5]));

            // Walking west he still punches east: nobody he walks toward is hit, and whoever is behind him gets out of reach.
            var back = Match(At(1_500, 0), At(-3_600, 0));
            back.At(0, Verb.CastQ, 1_000).At(0, Verb.Move, -2_000, 0).Until(57);
            Assert.Equal(new[] { (5, 55) }, back.LossesOf(back.World.Heroes[3])); // 2.6 m away. On 14 it would be 3.5
            Assert.Empty(back.LossesOf(back.World.Heroes[4]));
            Assert.Equal(At(-2_000, 0), back.Hero.Position);
        }

        [Fact]
        public void Stays_on_a_fleeing_target()
        {
            var chase = Match(At(1_500, 0));
            chase.At(0, Verb.Move, 60_000, 0, seat: 3).At(0, Verb.AttackTarget, target: 4).At(0, Verb.CastQ, 1_000);
            for (int tick = 1; tick <= 57; tick++)
            {
                chase.Until(tick);
                // One step of 183 mm behind the reach of his basic, because he only follows what is out of it.
                Assert.InRange((chase.Enemy.Position - chase.Hero.Position).Length, 1_500, 2_000 + 184);
            }
            Assert.Equal(AllFive, chase.LossesOf(chase.Enemy));
            Assert.Empty(chase.TicksOf(SimEventKind.AttackStarted));
            Assert.Equal((OrderKind.Attack, 4), (chase.Hero.Order, chase.Hero.OrderTargetId));

            // Without following him, only the first one lands. Before R33 that was always so.
            var stands = Match(At(1_500, 0)).At(0, Verb.Move, 60_000, 0, seat: 3).At(0, Verb.CastQ, 1_000).Until(57);
            Assert.Equal(new[] { (5, 55) }, stands.LossesOf(stands.Enemy));

            // The order may also come in the middle.
            var late = Match(At(1_500, 0)).At(0, Verb.CastQ, 1_000).At(6, Verb.Move, 60_000, 0, seat: 3).At(8, Verb.AttackTarget, target: 4).Until(57);
            Assert.Equal(AllFive, late.LossesOf(late.Enemy));
        }

        [Fact]
        public void No_basic_starts_before_q_is_over()
        {
            // In reach all the time, so he stands still and has nothing to walk for.
            var match = Match(At(1_500, 0)).At(0, Verb.AttackTarget, target: 4).At(0, Verb.CastQ, 1_000).Until(57);
            Assert.Equal(At(0, 0), match.Hero.Position);
            Assert.Null(match.Hero.MoveGoal);
            Assert.Empty(match.TicksOf(SimEventKind.AttackStarted));
            Assert.Equal(new[] { 57 }, match.Until(60).TicksOf(SimEventKind.AttackStarted));

            // Someone who dies during it is no longer followed.
            var kill = Match(At(1_500, 0));
            kill.Enemy.Hp = 100;
            kill.At(0, Verb.AttackTarget, target: 4).At(0, Verb.CastQ, 1_000).Until(16);
            Assert.False(kill.Enemy.IsAlive);
            Assert.Equal((OrderKind.None, EntityIds.None, null), (kill.Hero.Order, kill.Hero.OrderTargetId, kill.Hero.MoveGoal));
            Assert.Equal(HitTicks, kill.Until(57).TicksOf(SimEventKind.CastReleased));
        }

        [Fact]
        public void Everything_else_holds()
        {
            static void Give(PracticeMatch match, StatusKind kind, int endTick, int amountBp = 0) =>
                match.Hero.Statuses = new[] { new Status(kind, 4, amountBp, endTick) };
            static PracticeMatch Walking() => Match().At(0, Verb.CastQ, 1_000).At(0, Verb.Move, 0, 20_000);

            // A root stops the walk and not the punches. Then he walks on.
            var root = Walking().Until(10);
            Give(root, StatusKind.Root, 30);
            Assert.Equal(At(0, Walked(10)), root.Until(30).Hero.Position);
            Assert.Equal(At(0, Walked(11)), root.Until(31).Hero.Position);
            Assert.Equal(HitTicks, root.Until(57).TicksOf(SimEventKind.CastReleased));

            // A stun before the cross ends Q, with no refund. Then he walks on.
            var stun = Walking().Until(48);
            Give(stun, StatusKind.Stun, 60);
            Assert.Equal(At(0, Walked(48)), stun.Until(60).Hero.Position);
            Assert.Equal(At(0, Walked(49)), stun.Until(61).Hero.Position);
            Assert.Equal(new[] { 5, 14, 23, 32 }, stun.TicksOf(SimEventKind.CastReleased));
            Assert.Equal(new[] { 48 }, stun.TicksOf(SimEventKind.CastCancelled));
            Assert.Equal((0, 210), (stun[AbilitySlot.Q].Charges, stun[AbilitySlot.Q].NextChargeTick));

            // After the cross it only stops the walk.
            var late = Walking().Until(49);
            Give(late, StatusKind.Stun, 53);
            Assert.Equal(At(0, Walked(49)), late.Until(53).Hero.Position);
            Assert.NotNull(late.Hero.Cast);
            Assert.Equal(At(0, Walked(53)), late.Until(57).Hero.Position);
            Assert.Empty(late.TicksOf(SimEventKind.CastCancelled));

            // A slow counts as always.
            var slow = Match();
            Give(slow, StatusKind.Slow, 999, 5_000);
            slow.At(0, Verb.CastQ, 1_000).At(0, Verb.Move, 0, 20_000);
            Assert.Equal(At(0, 2_750), slow.Until(30).Hero.Position);

            // W, E and R do not come out of a running Q. The newest of them waits for its end. A second Q would not be back by then, and is refused at once.
            var busy = Walking();
            foreach (var (tick, verb) in new[] { (10, Verb.CastW), (20, Verb.CastE), (30, Verb.CastR), (40, Verb.CastQ) }) busy.At(tick, verb, 1_000);
            Assert.Equal(At(0, Walked(53)), busy.Until(53).Hero.Position);
            Assert.Equal(new[] { (40, CastRefusalReason.NotReady) }, busy.Refusals);
            Assert.Equal(new[] { 0 }, busy.TicksOf(SimEventKind.CastStarted));
            // He walks until then.
            Assert.Equal(At(0, Walked(57)), busy.Until(57).Hero.Position);
            Assert.Equal(new[] { 0, 57 }, busy.Until(58).TicksOf(SimEventKind.CastStarted));
            Assert.Equal(AbilitySlot.R, busy.Hero.Cast!.Value.Slot);

            // E and R move him themselves and hold him otherwise. Behind his arms he walks half as fast (ruling R101).
            var kick = Match().At(0, Verb.CastR, 1_000).At(0, Verb.Move, 0, 20_000);
            Assert.Equal(At(2_000, 0), kick.Until(24).Hero.Position);
            Assert.Equal(At(2_000, 0), kick.At(24, Verb.Stop).Until(25).Hero.Position);
            var dash = Match().At(0, Verb.CastE, 1_000).At(0, Verb.Move, 4_500, 20_000);
            Assert.Equal(At(4_500, 0), dash.Until(7).Hero.Position);
            Assert.Equal(At(4_500, 183), dash.Until(8).Hero.Position);
            var guard = Match().At(0, Verb.CastW, 1_000).At(0, Verb.Move, 0, 20_000);
            Assert.Equal(At(0, (int)IntMath.DivRound(2_750L * 10, 30)), guard.Until(10).Hero.Position);
        }

        /// <summary>The setting belongs to the ability, so another hero can have a slower one, and keep it in a replay.</summary>
        [Fact]
        public void The_speed_is_a_number_of_the_ability()
        {
            var j = JinwooKit.Practice;
            var strikes = new StrikeDef(5, 1, 0, 10, 2_000, 40);
            var slowed = new HeroDef(j.MaxHp, j.SpeedMmPerSec, j.RadiusMm, j.Basic, q: new AbilityDef(100, 57, strikes: strikes, walkingBp: 4_000));

            var match = new PracticeMatch(slowed, Tough).At(0, Verb.Move, 0, 20_000).At(0, Verb.CastQ, 1_000);
            Assert.Equal(At(0, 2_200), match.Until(30).Hero.Position);
            Assert.Equal(At(0, 4_180), match.Until(57).Hero.Position);
            Assert.Equal(At(0, 4_363), match.Until(58).Hero.Position);

            // It is a cap (SPEC section 38). A slow that leaves more than these 40% changes nothing, and one that leaves less than the cap counts.
            Assert.Equal(At(0, 2_200), Slowed(slowed, 9_000).Hero.Position);
            var faster = new HeroDef(j.MaxHp, j.SpeedMmPerSec, j.RadiusMm, j.Basic, q: new AbilityDef(100, 57, strikes: strikes, walkingBp: 8_000));
            Assert.Equal(At(0, 4_400), Slowed(faster, 1_000).Hero.Position);
            Assert.Equal(At(0, 3_850), Slowed(faster, 3_000).Hero.Position);

            static PracticeMatch Slowed(HeroDef hero, int bp)
            {
                var match = new PracticeMatch(hero, Tough);
                match.Hero.Statuses = new[] { new Status(StatusKind.Slow, 4, bp, 999) };
                return match.At(0, Verb.Move, 0, 20_000).At(0, Verb.CastQ, 1_000).Until(30);
            }

            Assert.Equal(new[] { 10_000, 5_000, 0, 0 }, Enum.GetValues<AbilitySlot>().Select(s => JinwooKit.Hero.Ability(s)!.WalkingBp));
        }

        /// <summary>
        /// The same orders with and without Q lead everyone the same way: around a wall, against someone who stands in the way,
        /// through a crowd, and into the edge of the room.
        /// </summary>
        [Fact]
        public void Q_changes_nothing_about_the_way()
        {
            var goals = new[] { At(5_000, 0), At(0, -20_000), At(-200, 4_900), At(3_000, -3_000) };
            foreach (Vec2 goal in goals)
            {
                MapMatch walks = Room(), punches = Room();
                punches.Order(0, Verb.CastQ, 1_000);
                foreach (var match in new[] { walks, punches }) match.Move(0, goal).Move(3, At(-5_000, 0));
                for (int tick = 0; tick < 57; tick++)
                {
                    walks.Step();
                    punches.Step();
                    Assert.Equal(walks.World.Heroes.Select(h => h.Position), punches.World.Heroes.Select(h => h.Position));
                    Assert.Equal(walks[0].Order, punches[0].Order);
                    Assert.Equal(East, punches[0].Facing);
                }
                Assert.NotEqual(At(-4_000, 0), punches[0].Position);
            }

            // A wall in the middle. One enemy comes the other way, and a friend stands about.
            static MapMatch Room() => MapMatch.InRoom(p => Math.Abs(p.X) < 1_000 && Math.Abs(p.Y) < 2_000).Place(0, -4_000, 0).Place(3, 4_000, 0).Place(1, -2_500, 600);
        }

        [Fact]
        public void A_walking_q_is_mirrored()
        {
            var match = new PracticeMatch(JinwooKit.Practice, JinwooKit.Practice, At(3_000, 0));
            match.Hero.Position = At(-3_000, 0);
            match.At(0, Verb.AttackTarget, target: 4).At(0, Verb.AttackTarget, target: 1, seat: 3)
                .At(10, Verb.CastQ, 1_000, 300).At(10, Verb.CastQ, -1_000, 300, seat: 3)
                .Until(11);
            for (int tick = 11; tick < 120; tick++)
            {
                if (tick == 20) match.At(tick, Verb.Move, 500, 9_000).At(tick, Verb.Move, -500, 9_000, seat: 3);
                if (tick == 35) match.At(tick, Verb.AttackTarget, target: 4).At(tick, Verb.AttackTarget, target: 1, seat: 3);
                match.Until(tick + 1);
                Assert.Equal((-match.Hero.Position.X, match.Hero.Position.Y), (match.Enemy.Position.X, match.Enemy.Position.Y));
                Assert.Equal((-match.Hero.Facing.X, match.Hero.Facing.Y), (match.Enemy.Facing.X, match.Enemy.Facing.Y));
            }
            Assert.Empty(match.Refusals);
            Assert.NotEmpty(match.LossesOf(match.Hero));
            Assert.Equal(match.LossesOf(match.Hero), match.LossesOf(match.Enemy));
        }

        [Fact]
        public void Q_from_brush_reveals_him_wherever_he_walks()
        {
            // Rulings R14 and R39: from the start of the cast and again from each hit, for 45 ticks after he was last in the brush. That is 6 by 3 m around
            // here, and he walks out of it on tick 8.
            var match = new MapMatch().Place(0, -15_000, 19_000).Order(0, Verb.CastQ, 0, 1_000).Move(0, At(-15_000, 25_000));
            for (int tick = 0; tick < 57; tick++) Assert.Equal(Math.Min(tick, 7) + 45, Reveal(match.Step(), match));
            Assert.True(match[0].Position.Y > 24_000);

            // Started in the open, he shows himself with the first hit from inside.
            var into = new MapMatch().Place(0, -15_000, 25_000).Order(0, Verb.CastQ, 0, 1_000).Move(0, At(-15_000, 19_000));
            for (int tick = 0; tick < 57; tick++) Assert.Equal(tick < 32 ? 0 : tick + 45, Reveal(into.Step(), into));

            static int Reveal(TickData _, MapMatch match) => match[0].BrushRevealEndTick;
        }
    }
}
