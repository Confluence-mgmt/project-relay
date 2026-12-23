using Relay.Sim;
using Relay.Sim.Tests.Camps;
using Relay.Sim.Tests.Combat;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Heroes.Jinwoo
{
    /// <summary>Jinwoo as a player has him. All numbers here come from SPEC sections 08, 11, 12, 13 and 38.</summary>
    public class JinwooTests
    {
        private static readonly int[] AllSeats = { 0, 1, 2, 3, 4, 5 };

        /// <summary>The training target of section 13: 1600 HP, and a recorded attack of 300. It can guard, but only when told to.</summary>
        private static readonly HeroDef Target = new HeroDef(1_600, 5_500, 500, new BasicAttackDef(300, 2_000, 30, 6, 0), w: JinwooKit.Hero.W);

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        [Fact]
        public void Numbers_of_sections_11_and_12()
        {
            // TestWorlds writes the buttons out a second time, but for what stats changed: names for the amounts, and a dragon of 200.
            HeroDef old = TestWorlds.JinwooWithAbilities();
            var (q, r) = (old.Q!, old.R!);
            var expected = new HeroDef(880, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0),
                new AbilityDef(q.CooldownTicks, q.ControlTick, strikes: new StrikeDef(5, 4, 9, 55, 2_800, 40, amount: AmountId.Jab), finisher: new StrikeDef(48, 1, 0, 200, 3_200, 40, amount: AmountId.Cross), walkingBp: q.WalkingBp),
                old.W, old.E, new AbilityDef(r.CooldownTicks, r.ControlTick, dash: r.Dash, shot: new ShotDef(12, 200, 2_000, 15_000, 18_000, false, 1_500, amount: AmountId.Dragon)), StatTable.Jinwoo);
            Assert.Equal(StartOf(expected), StartOf(JinwooKit.Practice));
            Assert.NotEqual(StartOf(expected), StartOf(JinwooKit.Hero));
            Assert.Equal(new[] { 1, 1, 1, 3 }, Enum.GetValues<AbilitySlot>().Select(s => JinwooKit.Hero.Ability(s)!.FromLevel));

            static ulong StartOf(HeroDef def) => TestWorlds.Checksum(new WorldState(1, Enumerable.Repeat(def, 6).ToArray()));
        }

        [Fact]
        public void T07_reference_ledger()
        {
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(1_500, 0));

            // Three basics.
            match.At(0, Verb.AttackTarget, target: 4).Until(67);
            Assert.Equal(1_300, match.Enemy.Hp);

            // Q.
            match.At(67, Verb.Stop).At(67, Verb.CastQ, 1_000).Until(124);
            Assert.Equal(880, match.Enemy.Hp);

            // The target strikes on 136 and stops. The guard is up from 133 to 138.
            match.At(130, Verb.AttackTarget, target: 1, seat: 3).At(133, Verb.CastW, 1_000).At(137, Verb.Stop, seat: 3).Until(138);
            Assert.Equal((880, 1_200, 14_000), (match.Enemy.Hp, match.Hero.Hp, match.Hero.AttackerBp));
            var blocked = Assert.Single(match.Events, e => e.Kind == SimEventKind.Blocked);
            Assert.Equal((136, 300), (blocked.Tick, blocked.Amount));

            // Two punches with the bonus.
            match.At(140, Verb.AttackTarget, target: 4).At(177, Verb.Stop).Until(178);
            Assert.Equal(600, match.Enemy.Hp);

            // Out of the blast and back.
            match.At(180, Verb.CastE, -1_000).Until(187);
            Assert.Equal(At(-4_500, 0), match.Hero.Position);
            match.At(189, Verb.CastE, 1_000).Until(196);
            Assert.Equal(At(0, 0), match.Hero.Position);
            Assert.Equal((600, 0), (match.Enemy.Hp, match[AbilitySlot.E].Charges));

            // The last punch with the bonus.
            match.At(200, Verb.AttackTarget, target: 4).At(207, Verb.Stop).Until(208);
            Assert.Equal(460, match.Enemy.Hp);

            // The bonus lasts 210 ticks. Then the dragon: 300, and what is left is under 240.
            Assert.Equal(14_000, match.Until(346).Hero.AttackerBp);
            Assert.Equal(10_000, match.Until(347).Hero.AttackerBp);
            match.At(350, Verb.CastR, 1_000).Until(400);
            Assert.Equal(0, match.Enemy.Hp);

            int left = 1_600;
            Assert.Equal(new[] { 1_500, 1_400, 1_300, 1_245, 1_190, 1_135, 1_080, 880, 740, 600, 460, 160, 0 },
                match.LossesOf(match.Enemy).Select(loss => left -= loss.Amount));
            Assert.Equal((SimEventKind.Executed, 160, SimEventFlags.Lethal), (match.Events[^1].Kind, match.Events[^1].Amount, match.Events[^1].Flags));
            Assert.Equal(1_200, match.Hero.Hp);
            Assert.Empty(match.LossesOf(match.Hero));
            Assert.Empty(match.Refusals);
        }

        // The dragon leaves on tick 12 from 2 m, flies 0.6 m a tick, and touches at 1 + 0.5 m. So it needs 1.5 m, and lands on 14.
        [Theory]
        [InlineData(540, false, 240)]
        [InlineData(539, false, 0)]
        [InlineData(539, true, 539)]
        [InlineData(540, true, 540)]
        [InlineData(300, false, 0)]
        public void T08_execute_edge(int hp, bool guards, int left)
        {
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(5_000, 0));
            match.Enemy.Hp = hp;
            match.At(0, Verb.CastR, 1_000);
            if (guards) match.At(12, Verb.CastW, -1_000, seat: 3);
            match.Until(14);
            Assert.Equal(hp, match.Enemy.Hp);
            match.Until(120);

            Assert.Equal(left, match.Enemy.Hp);
            var expected = guards ? new (SimEventKind, int, SimEventFlags)[] { (SimEventKind.Blocked, 300, SimEventFlags.None) }
                : hp == 540 ? new[] { (SimEventKind.Damage, 300, SimEventFlags.None) }
                : hp == 539 ? new[] { (SimEventKind.Damage, 300, SimEventFlags.None), (SimEventKind.Executed, 239, SimEventFlags.Lethal) }
                : new[] { (SimEventKind.Damage, 300, SimEventFlags.Lethal) };
            var on = match.Events.Where(e => e.TargetId == 4).ToArray();
            Assert.Equal(expected, on.Select(e => (e.Kind, e.Amount, e.Flags)));
            Assert.All(on, e => Assert.Equal(14, e.Tick));
            Assert.Equal(At(5_000, 0), match.Enemy.Position);
            Assert.Empty(match.World.Projectiles);
        }

        /// <summary>Hits anyone within 20 m all around for 30 on the ticks 1, 11, 21 and so on, up to 91.</summary>
        private static readonly HeroDef Storm = new HeroDef(5_000, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0),
            q: new AbilityDef(600, 95, strikes: new StrikeDef(1, 10, 10, damage: 30, rangeMm: 20_000, halfAngleDegrees: 180)));

        [Fact]
        public void Hands_up() // ruling R101
        {
            // Up from 5 to 79. Everything from the front in between is parried, and the first hit after it lands.
            var match = new PracticeMatch(JinwooKit.Practice, Storm, At(5_000, 0));
            match.At(0, Verb.CastQ, -1_000, seat: 3).At(5, Verb.CastW, 1_000);
            Assert.True(match.Until(80).Hero.IsBlocking);
            Assert.NotNull(match.Hero.Guard);
            Assert.False(match.Until(81).Hero.IsBlocking);
            Assert.Null(match.Hero.Guard);
            match.Until(100);
            Assert.Equal(new[] { 11, 21, 31, 41, 51, 61, 71 }, match.Events.Where(e => e.Kind == SimEventKind.Blocked).Select(e => e.Tick));
            Assert.Equal(new[] { (1, 30), (81, 30), (91, 30) }, match.LossesOf(match.Hero));

            // The bonus counts all of it together: 7 x 30 are two times 75. It lasts from the last parry on.
            Assert.Equal(new DamageBuff(2_000, 71 + 210), match.Hero.DamageBuff);

            // It ran out by itself, so nobody is told that it was ended. The cooldown counts from the press.
            Assert.Empty(match.TicksOf(SimEventKind.CastCancelled));
            Assert.Equal(new[] { 5 }, match.TicksOf(SimEventKind.CastStarted));
            Assert.Equal((0, 5 + 300), (match[AbilitySlot.W].Charges, match[AbilitySlot.W].NextChargeTick));

            // The bonus grows with each parry, up to 40% at 300.
            var strong = new PracticeMatch(JinwooKit.Practice, Target, At(1_500, 0)).At(0, Verb.CastW, 1_000).At(0, Verb.AttackTarget, target: 1, seat: 3);
            Assert.Equal(new DamageBuff(4_000, 216), strong.Until(7).Hero.DamageBuff);
            Assert.Equal(new DamageBuff(4_000, 246), strong.Until(37).Hero.DamageBuff);
        }

        /// <summary>The second dash may come 9 ticks after the first (ruling R20). Behind his arms he waits for that, blocks until then, and leaves the block on that tick.</summary>
        [Theory]
        [InlineData(7)]
        [InlineData(8)]
        [InlineData(9)]
        public void A_dash_between_two_charges_waits_behind_his_arms(int press)
        {
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(20_000, 0)).At(0, Verb.CastE, 0, 1_000).At(7, Verb.CastW, 1_000).At(press, Verb.CastE, 0, -1_000).Until(9);
            Assert.Equal(press < 9, match.Hero.BufferedCast.HasValue);
            Assert.True(match.Hero.IsBlocking);
            match.Until(10);
            Assert.Equal((AbilitySlot.E, 9), (match.Hero.Cast!.Value.Slot, match.Hero.Cast.Value.StartTick));
            Assert.Null(match.Hero.Guard);
            Assert.Equal(new[] { 0, 7, 9 }, match.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(new[] { 9 }, match.TicksOf(SimEventKind.CastCancelled));
            Assert.Empty(match.Refusals);
        }

        [Fact]
        public void Only_heroes_feed_the_bonus() // SPEC section 12, also inside one block
        {
            var battle = new UnitBattle(hero: JinwooKit.Practice).Place(0, 0, 0).Until(20);
            int minion = battle.Minion(Team.Red, 1_000, 0);
            foreach (var (tick, from) in new[] { (21, minion), (22, 4), (23, minion), (24, minion) })
                battle.Units.At(tick, t => t.Hits.Add(new PendingHit(battle.World.TakeCastId(), from, 1, 80, toSource: new Vec2(1_000, 0))));
            battle.Send(0, Verb.CastW, x: 1_000).Until(25);
            Assert.Equal(4, battle.Hits.Count(h => h.Kind == SimEventKind.Blocked));
            Assert.Equal(new DamageBuff(1_000, 22 + 210), battle.World.Heroes[0].DamageBuff);
        }

        [Theory]
        [InlineData(0, true)]
        [InlineData(59, true)]
        [InlineData(60, true)]
        [InlineData(61, false)]
        [InlineData(180, false)]
        public void Hands_up_covers_the_front_only(int degrees, bool isParried)
        {
            foreach (int side in new[] { -1, 1 })
            {
                var from = At((int)IntMath.DivRound(5_000L * Angles.Cos(degrees), Direction.Scale), side * (int)IntMath.DivRound(5_000L * Angles.Sin(degrees), Direction.Scale));
                var match = new PracticeMatch(JinwooKit.Practice, Storm, from).At(0, Verb.CastW, 1_000).At(1, Verb.CastQ, 1_000, seat: 3).Until(60);
                Assert.Equal(isParried ? 6 : 0, match.Events.Count(e => e.Kind == SimEventKind.Blocked));
                Assert.Equal(isParried ? 0 : 6, match.LossesOf(match.Hero).Length);
            }
        }

        [Fact]
        public void With_hands_up_he_steps_slowly_and_does_not_punch()
        {
            // He was fighting. The order stays, so he goes after him at half his speed, looks at him, and punches again when his arms are down.
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(6_000, 0)).At(0, Verb.AttackTarget, target: 4).At(1, Verb.CastW, 1_000).Until(1);
            int x = match.Hero.Position.X;
            Assert.InRange(match.Until(31).Hero.Position.X - x, 2_749, 2_751);
            match.Until(90);
            Assert.Equal(new[] { 76 }, match.TicksOf(SimEventKind.AttackStarted));

            // A blow that has begun is given up for the block.
            var windup = new PracticeMatch(JinwooKit.Practice, Target, At(1_500, 0)).At(0, Verb.AttackTarget, target: 4).At(3, Verb.CastW, 1_000).Until(10);
            Assert.Equal(new[] { 3 }, windup.TicksOf(SimEventKind.AttackCancelled));
            Assert.Empty(windup.LossesOf(windup.Enemy));
        }

        [Fact]
        public void What_takes_the_hands_down()
        {
            // The same button, an attack order, another ability. From that tick on he does the new thing and is open.
            foreach (var (verb, target, starts) in new[]
            {
                (Verb.CastW, 0, (SimEventKind?)null), (Verb.AttackTarget, 4, SimEventKind.AttackStarted), (Verb.CastQ, 0, SimEventKind.CastStarted),
                (Verb.CastE, 0, SimEventKind.CastStarted), (Verb.CastR, 0, SimEventKind.CastStarted),
            })
            {
                var match = Up().At(20, verb, target == 0 ? 1_000 : 0, target: target).Until(21);
                Assert.False(match.Hero.IsBlocking);
                Assert.Null(match.Hero.Guard);
                Assert.Equal(new[] { 20 }, match.TicksOf(SimEventKind.CastCancelled));
                Assert.Empty(match.Refusals);
                if (starts is SimEventKind kind) Assert.Equal(20, match.TicksOf(kind).Last());
                Assert.Equal(300, match[AbilitySlot.W].NextChargeTick);
            }

            // Walking, standing and holding do not. Nor does a button that cannot be pressed now.
            foreach (var verb in new[] { Verb.Move, Verb.Stop, Verb.Hold }) Assert.True(Up().At(20, verb, 1_000).Until(21).Hero.IsBlocking);
            var spent = new PracticeMatch(JinwooKit.Practice, Target, At(1_500, 0)).At(0, Verb.CastQ, 1_000).At(60, Verb.CastW, 1_000).At(80, Verb.CastQ, 1_000).Until(81);
            Assert.True(spent.Hero.IsBlocking);
            Assert.Equal(new[] { (80, CastRefusalReason.NotReady) }, spent.Refusals);

            // Nor a second press right after the first.
            Assert.True(Up().At(7, Verb.CastW, 1_000).Until(8).Hero.IsBlocking);
            Assert.False(Up().At(8, Verb.CastW, 1_000).Until(9).Hero.IsBlocking);

            static PracticeMatch Up() => new PracticeMatch(JinwooKit.Practice, Target, At(1_500, 0)).At(0, Verb.CastW, 1_000);
        }

        [Fact]
        public void A_stun_or_a_shoulder_against_the_hands()
        {
            // From behind the stun ends the block, and what he does next to him from the front lands. From the front both are parried.
            foreach (int side in new[] { -1, 1 })
            {
                var match = new PracticeMatch(JinwooKit.Practice, BraumKit.Hero, At(side * 3_000, 0)).At(0, Verb.CastW, 1_000).At(10, Verb.CastE, -side * 1_000, seat: 3).Until(30);
                Assert.Equal(side > 0, match.Hero.IsBlocking);
                Assert.Equal(side > 0 ? 0 : 1, match.LossesOf(match.Hero).Length);
                Assert.Equal(side > 0 ? Array.Empty<int>() : new[] { 18 }, match.TicksOf(SimEventKind.CastCancelled));
                Assert.Equal(side > 0 ? 1 : 0, match.Events.Count(e => e.Kind == SimEventKind.Blocked));
            }
        }

        [Fact]
        public void A_hit_that_cannot_be_blocked_goes_through()
        {
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(9_000, 0)).At(0, Verb.CastW, 1_000).Until(5);
            match.World.FireFollowingShot(4, Team.Red, 777, 1, 40, 22_000, At(3_000, 0), canBeBlocked: false);
            match.Until(20);
            Assert.Equal(40, Assert.Single(match.LossesOf(match.Hero)).Amount);
            Assert.True(match.Hero.IsBlocking);
            Assert.Null(match.Hero.DamageBuff);
        }

        [Fact]
        public void He_faces_the_cursor_and_nothing_turns_him()
        {
            // The body, the block and the cast look the same way from the tick of the press to the last one, wherever he walks and whoever he was
            // fighting, also out of the windup of a basic.
            foreach (var (aimX, aimY) in new[] { (0, 1_000), (-1_000, 0), (300, -1_000) })
                foreach (var walk in new[] { At(20_000, 0), At(-20_000, 0), At(0, 20_000), At(-9_000, -20_000) })
                    foreach (bool fights in new[] { false, true })
                    {
                        var match = new PracticeMatch(JinwooKit.Practice, Target, At(1_500, 0)).At(0, Verb.Move, 0, -9_000);
                        if (fights) match.At(7, Verb.AttackTarget, target: 4).Until(9);
                        Assert.Equal(fights, match.Until(10).Hero.Windup.HasValue);
                        match.At(10, Verb.CastW, aimX, aimY);
                        Direction front = Direction.From(At(aimX, aimY));
                        for (int tick = 10; tick < 85; tick++)
                        {
                            if (tick == 12 && !fights) match.At(tick, Verb.Move, walk.X, walk.Y);
                            match.Until(tick + 1);
                            Assert.Equal((tick, front, front, front), (tick, match.Hero.Facing, match.Hero.Guard!.Value.Facing, match.Hero.Cast!.Value.Aim));
                        }
                        Assert.Empty(match.Refusals);
                        Assert.False(match.Until(86).Hero.IsBlocking);
                    }
        }

        [Fact]
        public void One_block_brings_a_camp_down_once() // rulings R83 and R101
        {
            // Parried on the very first tick of a block, a camp cannot strike again before that block is over. If these numbers change, a rule must say it.
            Assert.True(CampNumbers.KneelTicks + CampNumbers.RecoverTicks >= JinwooKit.Hero.W!.Guard!.Value.WindowTicks);
        }

        [Fact]
        public void Hundred_fists_timing()
        {
            // Exactly 2.8 m, exactly 3.2 m (4 to 3 to 5 is 36.9 degrees), and one millimetre more to the side. He stands until the cross is out.
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(2_800, 0), At(2_560, 1_920), At(2_560, -1_921));
            match.At(0, Verb.CastQ, 1_000).At(1, Verb.CastE, 0, 1_000).At(49, Verb.CastE, 0, -1_000).Until(57);

            Assert.Equal(new[] { (5, 55), (14, 55), (23, 55), (32, 55), (48, 200) }, match.LossesOf(match.World.Heroes[3]));
            Assert.Equal(new[] { (48, 200) }, match.LossesOf(match.World.Heroes[4]));
            Assert.Empty(match.LossesOf(match.World.Heroes[5]));
            Assert.Equal(new[] { 5, 14, 23, 32, 48 }, match.TicksOf(SimEventKind.CastReleased));

            // Locked through 56. The dash pressed meanwhile starts on 57, the newer of the two.
            Assert.Equal(At(0, 0), match.Hero.Position);
            Assert.Empty(match.Refusals);
            Assert.Equal(At(0, -642), match.Until(58).Hero.Position);
            Assert.Equal((0, 210), (match[AbilitySlot.Q].Charges, match[AbilitySlot.Q].NextChargeTick));
        }

        [Fact]
        public void Dragon_kick_timing()
        {
            // Two in a row to the north. The dragon stops at the first.
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(0, 10_000), At(0, 12_000));
            match.At(0, Verb.CastR, 0, 1_000).At(2, Verb.Move, 9_000, 2_000).Until(3);
            Assert.Equal(At(0, 0), match.Hero.Position);
            Assert.Equal(At(0, 222), match.Until(4).Hero.Position);
            Assert.InRange(match.Until(11).Hero.Position.Y, 1_770, 1_785);
            Assert.Equal(At(0, 2_000), match.Until(12).Hero.Position);

            Assert.Empty(match.World.Projectiles);
            var dragon = Assert.Single(match.Until(13).World.Projectiles);
            Assert.Equal((At(0, 2_000), 12), (dragon.Origin, dragon.StartTick));
            Assert.Equal(new[] { 12 }, match.TicksOf(SimEventKind.CastReleased));

            // It needs 6.5 m to touch, at 0.6 m a tick. The kick itself does no damage.
            Assert.Equal(At(0, 2_000), match.Until(24).Hero.Position);
            Assert.Equal(At(183, 2_000), match.Until(25).Hero.Position);
            Assert.Equal(new[] { (22, 300) }, match.LossesOf(match.World.Heroes[3]));
            Assert.Empty(match.LossesOf(match.World.Heroes[4]));
            Assert.Equal((0, 1_650), (match[AbilitySlot.R].Charges, match[AbilitySlot.R].NextChargeTick));
        }

        [Fact]
        public void Slide_stops_at_a_body() // ruling R70
        {
            // 1.5 m away: he comes half a metre near and no further, on the third step. The enemy stays, and the kick is as always.
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(1_500, 0)).At(0, Verb.CastR, 1_000).Until(13);
            Assert.InRange(match.Hero.Position.X, 498, 501);
            Assert.InRange(match.Enemy.Position.X, 1_500, 1_501);
            Assert.Equal(new[] { (12, 300) }, match.LossesOf(match.Enemy));
            Assert.Equal(new[] { 12 }, match.TicksOf(SimEventKind.CastReleased)); // the body is no hit

            // Touching from the start he does not slide at all. Someone behind or beside him is not in the way, and at 3 m nobody is.
            Assert.Equal(0, new PracticeMatch(JinwooKit.Practice, Target, At(1_000, 0)).At(0, Verb.CastR, 1_000).Until(30).Hero.Position.X);
            foreach (var place in new[] { At(-1_000, 0), At(0, 1_000), At(3_000, 0) })
            {
                var free = new PracticeMatch(JinwooKit.Practice, Target, place).At(0, Verb.CastR, 1_000).Until(30);
                Assert.Equal((At(2_000, 0), place), (free.Hero.Position, free.Enemy.Position));
            }

            // An ally is a body too.
            var ally = new PracticeMatch(JinwooKit.Practice, Target, At(9_000, 0));
            ally.World.Heroes[1].Position = At(1_500, 0);
            Assert.InRange(ally.At(0, Verb.CastR, 1_000).Until(30).Hero.Position.X, 498, 501);
            Assert.InRange(ally.World.Heroes[1].Position.X, 1_500, 1_501);

            // Two who slide at each other from 3 m meet in the middle. One who dashes through in front of him is in the air and stops nobody.
            var both = new PracticeMatch(JinwooKit.Practice, JinwooKit.Practice, At(3_000, 0)).At(0, Verb.CastR, 1_000).At(0, Verb.CastR, -1_000, seat: 3).Until(26);
            Assert.InRange(both.Hero.Position.X, 998, 1_001);
            Assert.Equal(3_000, both.Hero.Position.X + both.Enemy.Position.X);
            var crossing = new PracticeMatch(JinwooKit.Practice, JinwooKit.Practice, At(2_000, -2_250)).At(0, Verb.CastR, 1_000).At(6, Verb.CastE, 0, 1_000, seat: 3).Until(26);
            Assert.Equal(At(2_000, 0), crossing.Hero.Position);
        }

        [Fact]
        public void Ultimate_unlocks_at_ninety_seconds()
        {
            const int unlock = 90 * Simulation.TicksPerSecond;
            var match = new PracticeMatch(JinwooKit.Hero, Target);
            Assert.Equal((1, 0, unlock), (match[AbilitySlot.R].Charges, match[AbilitySlot.R].NextChargeTick, match[AbilitySlot.R].NextCastTick));

            // Not even kept for later when it is a little early, and also refused as not ready while Q runs.
            foreach (int tick in new[] { 0, unlock - 4, unlock - 1 }) match.At(tick, Verb.CastR, 1_000);
            match.At(unlock, Verb.CastR, 1_000).Until(unlock + 100);
            Assert.Equal(new[] { 0, unlock - 4, unlock - 1 }.Select(t => (t, CastRefusalReason.NotReady)), match.Refusals);
            Assert.Equal(new[] { unlock }, match.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(unlock + 1_650, match[AbilitySlot.R].NextChargeTick);

            // Q gives control back on the unlock tick. An R pressed in its last ticks is still before the unlock.
            var during = new PracticeMatch(JinwooKit.Hero, Target);
            during.At(unlock - 57, Verb.CastQ, 1_000).At(unlock - 20, Verb.CastR, 1_000).At(unlock - 2, Verb.CastR, 1_000).Until(unlock + 10);
            Assert.Equal(new[] { unlock - 20, unlock - 2 }.Select(t => (t, CastRefusalReason.NotReady)), during.Refusals);
            Assert.Equal(new[] { unlock - 57 }, during.TicksOf(SimEventKind.CastStarted));

            // A practice match has it from the start, and nothing else is different.
            var practice = new PracticeMatch(JinwooKit.Practice, Target);
            Assert.Equal(new[] { 0 }, practice.At(0, Verb.CastR, 1_000).Until(1).TicksOf(SimEventKind.CastStarted));

            // Both kinds of match can be recorded, and the file knows which one it was.
            foreach (var (def, starts) in new[] { (JinwooKit.Hero, 0), (JinwooKit.Practice, 1) })
            {
                var recorder = new ReplayRecorder(new Simulation(1, Enumerable.Repeat(def, 6).ToArray()), RulesVersion.Current);
                recorder.Step(new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, 0, 1_000, 0)) });
                Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var replay, out _));
                Assert.Equal(starts, new ReplayPlayer(replay!).Step().Events.Count);
                Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(replay!, RulesVersion.Current).Outcome);
            }
        }

        // The first dash gives control back on 7, and the second may start on 9 (rulings R17 and R20).
        [Theory]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        public void Early_second_dash_beats_the_basic(int press)
        {
            // Without a second E the standing attack order starts a basic at once.
            var single = Dash();
            Assert.Equal(new[] { 7 }, single.Until(9).TicksOf(SimEventKind.AttackStarted));

            // The second one goes past the target, who then is attacked from the other side.
            var match = Dash().At(press, Verb.CastE, 1_000, 500);
            match.Until(9);
            Assert.Empty(match.TicksOf(SimEventKind.AttackStarted));
            match.Until(24);
            Assert.Equal(new[] { 0, 9 }, match.TicksOf(SimEventKind.CastStarted));
            Assert.Empty(match.Refusals);
            Assert.True(match.Hero.Position.X > match.Enemy.Position.X);
            Assert.Equal(OrderKind.Attack, match.Hero.Order);
            Assert.InRange(Assert.Single(match.Until(40).TicksOf(SimEventKind.AttackStarted)), 16, 30);

            static PracticeMatch Dash() => new PracticeMatch(JinwooKit.Hero, Target, new Vec2(5_800, 0))
                .At(0, Verb.AttackTarget, target: 4).At(0, Verb.CastE, 1_000);
        }

        /// <summary>
        /// Everyone is Jinwoo, but nobody comes back from death yet, so two on each team have the HP to last to the end.
        /// The third can die, and also be finished off by a dragon.
        /// </summary>
        private static Simulation LongMatch()
        {
            var team = new[] { With(JinwooKit.Practice, 8_000), With(JinwooKit.Hero, 200_000), With(JinwooKit.Practice, 200_000) };
            return new Simulation(2026, team.Concat(team).ToArray());

            static HeroDef With(HeroDef j, int maxHp) => new HeroDef(maxHp, j.SpeedMmPerSec, j.RadiusMm, j.Basic, j.Q, j.W, j.E, j.R);
        }

        [Fact]
        public void Random_play_replays()
        {
            const int ticks = 10_000;
            var simulation = LongMatch();
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current);
            var events = new List<SimEvent>();
            var refused = new List<CastRefusalReason>();
            var original = new List<ulong>();
            foreach (var arrived in CommandScript.RandomWithCasts(42, ticks, AllSeats))
            {
                var tick = recorder.Step(arrived);
                events.AddRange(tick.Events);
                refused.AddRange(tick.CastRefusals.Select(r => r.Reason));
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

            // It was worth playing: all that a Jinwoo can do was done, on every button, to the end. With other rules another seed may be needed for that.
            var notHis = new[] { SimEventKind.ShieldGained, SimEventKind.ShieldDamaged, SimEventKind.StatusApplied };
            foreach (var slot in Enum.GetValues<AbilitySlot>())
                Assert.InRange(events.Count(e => e.Kind == SimEventKind.CastStarted && e.Amount == (int)slot), 20, ticks);
            Assert.Equal(Enum.GetValues<SimEventKind>().Except(notHis), events.Select(e => e.Kind).Distinct().Order());
            Assert.Equal(new[] { CastRefusalReason.NotReady, CastRefusalReason.Busy }, refused.Distinct().Order());
            Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.Tick > ticks - 300);

            // The same on every computer. It changes only together with RulesVersion.
            Assert.Equal("439dcc5ea2285112", original[^1].ToString("x16"));
        }

        [Fact]
        public void A_mirror_match_with_abilities_is_fair()
        {
            int blocked = 0;
            for (ulong seed = 1; seed <= 6; seed++)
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
                }

                // Red does exactly what blue does, swapped, in one match. Neither may get ahead.
                var blue = CommandScript.RandomWithCasts(seed, ticks, 0, 1, 2);
                var red = CommandScript.Mirrored(blue);
                var even = LongMatch();
                for (int i = 0; i < ticks; i++)
                {
                    var tick = even.Step(blue[i].Concat(red[i]).ToList());
                    blocked += tick.Events.Count(e => e.Kind == SimEventKind.Blocked);
                    SimulationTests.AssertMirrored(even.World, even.World);
                }
                Assert.Contains(even.World.Heroes, h => h.Hp < h.Def.MaxHp);
            }
            Assert.True(blocked >= 3, $"Only {blocked} hits were blocked.");
        }
    }
}
