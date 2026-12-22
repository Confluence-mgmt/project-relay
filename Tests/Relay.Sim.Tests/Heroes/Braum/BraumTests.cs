using Relay.Sim;
using Relay.Sim.Tests.Camps;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Heroes.Braum
{
    /// <summary>Braum as a player has him, without his ultimate. All numbers here come from SPEC sections 11, 14 and 38.</summary>
    public class BraumTests
    {
        private static readonly int[] AllSeats = { 0, 1, 2, 3, 4, 5 };

        /// <summary>Lasts through everything here. Its basics do 100, and it can guard like Jinwoo.</summary>
        private static readonly HeroDef Tough = new HeroDef(100_000, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0), w: JinwooKit.Hero.W);

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        private static Vec2 Around(int degrees, int distanceMm) => Combat.Duel.AtAngle(degrees, distanceMm);

        /// <summary>Braum at zero.</summary>
        private static PracticeMatch Match(params Vec2[] enemies) => new PracticeMatch(BraumKit.Hero, Tough, enemies);

        [Fact]
        public void Numbers_of_sections_11_and_14()
        {
            HeroDef braum = BraumKit.Hero;
            Assert.Equal((1_500, 5_000, 500), (braum.MaxHp, braum.SpeedMmPerSec, braum.RadiusMm));
            // 1.10 s and 0.27 s, rounded up to ticks.
            Assert.Equal((92, 2_200, 33, 9, 0), (braum.Basic.Damage, braum.Basic.RangeMm, braum.Basic.PeriodTicks, braum.Basic.WindupTicks, braum.Basic.ProjectileSpeedMmPerSec));
            Assert.Equal(new[] { 180, 300, 360 }, new[] { braum.Q!, braum.W!, braum.E! }.Select(a => a.CooldownTicks));
            Assert.Null(braum.R);
        }

        [Fact]
        public void Sweep()
        {
            // At the very end of its reach and of its arc, and just outside of both.
            var match = Match(At(3_200, 0), Around(55, 3_200), Around(-57, 3_000));
            match.At(0, Verb.CastQ, 1_000).Until(20);
            Assert.Equal(new[] { (6, 155) }, match.LossesOf(match.World.Heroes[3]));
            Assert.Equal(new[] { (6, 155) }, match.LossesOf(match.World.Heroes[4]));
            Assert.Empty(match.LossesOf(match.World.Heroes[5]));
            Assert.Empty(match.World.Heroes[5].Statuses);
            Assert.Equal(new[] { new Status(StatusKind.Slow, 1, 2_500, 42) }, match.Enemy.Statuses);
            Assert.Empty(Match(At(3_201, 0)).At(0, Verb.CastQ, 1_000).Until(20).TicksOf(SimEventKind.Damage));

            // 5.5 m/s is 4.125 for 1.2 seconds, counted from the tick after the hit.
            var runs = Match(At(3_000, 0)).At(0, Verb.CastQ, 1_000).At(7, Verb.Move, 60_000, 0, seat: 3);
            Assert.Equal(At(3_000 + (int)IntMath.DivRound(35 * 4_125, 30), 0), runs.Until(42).Enemy.Position);
            Assert.Equal(At(3_000 + (int)IntMath.DivRound(35 * 4_125 + 5_500, 30), 0), runs.Until(43).Enemy.Position);

            // A guard stops the slow too.
            var blocked = Match(At(3_000, 0)).At(0, Verb.CastQ, 1_000).At(3, Verb.CastW, -1_000, seat: 3).Until(20);
            Assert.Empty(blocked.LossesOf(blocked.Enemy));
            Assert.Empty(blocked.Enemy.Statuses);

            // Standard recovery: he acts again on 12. The cooldown counts from the press.
            Assert.Equal(new[] { 12 }, Match(At(2_000, 0)).At(0, Verb.AttackTarget, target: 4).At(0, Verb.CastQ, 1_000).Until(20).TicksOf(SimEventKind.AttackStarted));
            Assert.Equal((0, 180), (match[AbilitySlot.Q].Charges, match[AbilitySlot.Q].NextChargeTick));
        }

        [Fact]
        public void Sweep_hurts_camps_more()
        {
            // 155 times 1.4. A camp has no statuses, so nothing else happens to it.
            var match = new CampMatch(BraumKit.Hero);
            var home = match.Of(CampMatch.Fang).State.Home;
            match.Place(1, home.X - 3_000, home.Y).Until(301).Order(1, Verb.CastQ, x: 1_000).Until(320);
            var hit = Assert.Single(match.Events, e => e.TargetId == CampMatch.Fang);
            Assert.Equal((307, SimEventKind.Damage, 217), (hit.Tick, hit.Kind, hit.Amount));
        }

        // The press is on tick 20, and the enemy strikes for 100 on the given tick of the brace. From 60 degrees is still the front.
        [Theory]
        [InlineData(0, 0, true, 100)]
        [InlineData(5, 0, true, 100)]
        [InlineData(6, 0, false, 65)]
        [InlineData(29, 0, false, 65)]
        [InlineData(30, 0, false, 100)]
        [InlineData(6, 60, false, 65)]
        [InlineData(29, -60, false, 65)]
        [InlineData(6, 62, false, 100)]
        [InlineData(3, 62, false, 100)]
        [InlineData(20, 180, false, 100)]
        public void Brace(int castTick, int degrees, bool isBlocked, int amount)
        {
            const int press = 20;
            var match = Match(Around(degrees, 1_500));
            var orders = new[] { (Tick: press, Verb: Verb.CastW, Seat: 0), (Tick: press + castTick - 6, Verb: Verb.AttackTarget, Seat: 3) };
            foreach (var order in orders.OrderBy(o => o.Tick)) match.At(order.Tick, order.Verb, x: 1_000, target: order.Seat == 0 ? EntityIds.None : 1, seat: order.Seat);
            match.Until(press + castTick + 1);

            var hit = Assert.Single(match.Events, e => e.TargetId == 1 && e.Kind is SimEventKind.Damage or SimEventKind.Blocked);
            Assert.Equal((press + castTick, isBlocked ? SimEventKind.Blocked : SimEventKind.Damage, amount), (hit.Tick, hit.Kind, hit.Amount));
            Assert.Equal(1_500 - (isBlocked ? 0 : amount), match.Hero.Hp);
        }

        [Fact]
        public void Brace_goes_on_after_a_perfect_guard()
        {
            // One strikes on 5 and is blocked, one on 6, one on 29. Nothing comes back at them, and he hits no harder for it.
            var match = Match(At(1_500, 0), Around(50, 1_500), Around(-50, 1_500));
            match.At(9, Verb.AttackTarget, target: 1, seat: 3).At(10, Verb.CastW, 1_000).At(10, Verb.AttackTarget, target: 1, seat: 4)
                .At(33, Verb.AttackTarget, target: 1, seat: 5).Until(41);
            Assert.Equal(new[] { (15, SimEventKind.Blocked, 100), (16, SimEventKind.Damage, 65), (39, SimEventKind.Damage, 65) },
                match.Events.Where(e => e.TargetId == 1 && e.Kind is SimEventKind.Damage or SimEventKind.Blocked).Select(e => (e.Tick, e.Kind, e.Amount)));
            Assert.All(match.World.Heroes.Skip(3), h => Assert.Equal(100_000, h.Hp));
            Assert.Null(match.Hero.DamageBuff);
        }

        [Fact]
        public void A_perfect_block_frees_him() // ruling R72
        {
            // The punch lands on 13, on the third tick of the guard. What he pressed too early is refused, and from 14 on he may do anything.
            PracticeMatch Blocked() => Match(At(1_500, 0), Around(50, 1_500)).At(7, Verb.AttackTarget, target: 1, seat: 3).At(10, Verb.CastW, 1_000).Until(14);
            var block = Blocked();
            Assert.Equal(new[] { 13 }, block.Events.Where(e => e.Kind == SimEventKind.Blocked).Select(e => e.Tick));
            Assert.Equal(new[] { 10, 14 }, Blocked().At(14, Verb.CastQ, 1_000).Until(40).TicksOf(SimEventKind.CastStarted));
            Assert.Equal(new[] { 10, 20 }, Blocked().At(20, Verb.CastE, 1_000).Until(40).TicksOf(SimEventKind.CastStarted));

            // Until he does something the brace goes on as if nothing had happened: half speed, facing locked, 65 from the front through its tick 29.
            var waits = Blocked().At(14, Verb.Move, 0, -20_000).At(33, Verb.AttackTarget, target: 1, seat: 4);
            waits.World.Heroes[4].Position = At(1_200, -1_700);
            Assert.Equal(At(0, -1_667), waits.Until(34).Hero.Position);
            Assert.Equal((Direction.Scale, 0), (waits.Hero.Facing.X, waits.Hero.Facing.Y));
            waits.Until(40);
            Assert.Equal((39, 65), waits.LossesOf(waits.Hero)[^1]);
            Assert.NotNull(waits.Hero.Cast);
            Assert.Null(waits.Until(41).Hero.Cast);

            // An attack is no longer made from behind the shield. The bash starts on 20, and a punch that lands on 24 does all of its 100.
            var bash = Blocked().At(18, Verb.AttackTarget, target: 1, seat: 4).At(20, Verb.AttackTarget, target: 4).Until(40);
            Assert.Equal(20, bash.TicksOf(SimEventKind.AttackStarted)[0]);
            Assert.Equal((24, 100), bash.LossesOf(bash.Hero)[0]);
            Assert.Equal((29, 92), bash.LossesOf(bash.Enemy)[0]);
            // The same for a Sweep.
            var sweep = Blocked().At(18, Verb.AttackTarget, target: 1, seat: 4).At(20, Verb.CastQ, 1_000).Until(27);
            Assert.Equal(new[] { (24, 100) }, sweep.LossesOf(sweep.Hero));

            // An order to attack that he already had goes on by itself, as after every cast.
            var standing = Match(At(1_500, 0)).At(0, Verb.AttackTarget, target: 4).At(1, Verb.CastW, 1_000).At(1, Verb.AttackTarget, target: 1, seat: 3).Until(9);
            Assert.Equal(new[] { 0 }, standing.TicksOf(SimEventKind.AttackStarted));
            var answered = Match(At(1_500, 0)).At(0, Verb.AttackTarget, target: 1, seat: 3).At(0, Verb.AttackTarget, target: 4).At(2, Verb.CastW, 1_000).Until(9);
            Assert.Equal(new[] { 0, 7 }, answered.TicksOf(SimEventKind.AttackStarted));

            // Without a block nothing is new: he is held for all 30 ticks.
            Assert.Equal(new[] { 10, 40 }, Match(At(9_000, 0)).At(10, Verb.CastW, 1_000).At(37, Verb.CastQ, 1_000).Until(50).TicksOf(SimEventKind.CastStarted));

            // A stun ends the rest of the brace, free or not.
            var stunned = Blocked();
            stunned.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 20) };
            stunned.Until(15);
            Assert.Null(stunned.Hero.Cast);
            Assert.Equal(new[] { 14 }, stunned.TicksOf(SimEventKind.CastCancelled));
        }

        [Fact]
        public void Brace_walks_at_half_speed_and_does_nothing_else()
        {
            // He looks where he braced, wherever he goes. 2.5 m/s for 30 ticks, then 5 m/s.
            var match = Match(At(1_500, 0)).At(0, Verb.Move, 0, -20_000).At(0, Verb.CastW, 1_000);
            Assert.Equal(At(0, -2_500), match.Until(30).Hero.Position);
            Assert.Equal((Direction.Scale, 0), (match.Hero.Facing.X, match.Hero.Facing.Y));
            Assert.Equal(-2_500 - 167, match.Until(31).Hero.Position.Y);

            // The cap and a slow do not add up (SPEC section 38).
            var slowed = Match();
            slowed.Hero.Statuses = new[] { new Status(StatusKind.Slow, 4, 5_000, 999) };
            Assert.Equal(At(0, -2_500), slowed.At(0, Verb.Move, 0, -20_000).At(0, Verb.CastW, 1_000).Until(30).Hero.Position);

            // No basic and no other ability until it is over. One pressed in the last four ticks comes right after it.
            var busy = Match(At(1_500, 0)).At(0, Verb.CastW, 1_000).At(1, Verb.AttackTarget, target: 4).At(10, Verb.CastQ, 1_000).At(25, Verb.CastE, 1_000).At(26, Verb.CastQ, 1_000).Until(40);
            Assert.Equal(new[] { (10, CastRefusalReason.Busy), (25, CastRefusalReason.Busy) }, busy.Refusals);
            Assert.Equal(new[] { 0, 30 }, busy.TicksOf(SimEventKind.CastStarted));
            Assert.Empty(busy.TicksOf(SimEventKind.AttackStarted));

            // It may cancel his own basic, as every guard does.
            var cancels = Match(At(1_500, 0)).At(0, Verb.AttackTarget, target: 4).At(8, Verb.CastW, 1_000).Until(20);
            Assert.Equal(new[] { 8 }, cancels.TicksOf(SimEventKind.AttackCancelled));
        }

        [Fact]
        public void A_stun_ends_the_brace()
        {
            var match = Match(At(1_500, 0)).At(0, Verb.CastW, 1_000).Until(10);
            match.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 20) };
            match.At(10, Verb.AttackTarget, target: 1, seat: 3).Until(17);
            Assert.Equal(new[] { 10 }, match.TicksOf(SimEventKind.CastCancelled));
            Assert.Equal(new[] { (16, 100) }, match.LossesOf(match.Hero));
            Assert.Equal((0, 300), (match[AbilitySlot.W].Charges, match[AbilitySlot.W].NextChargeTick));
        }

        [Fact]
        public void The_brace_counts_before_anything_is_rounded()
        {
            // 33 with 40% on top is 46.2, and 65% of that is 30.03. Rounded in between it would be 29. No guard stops this one, the brace does.
            var world = new WorldState(1, Enumerable.Repeat(BraumKit.Hero, 6).ToArray()) { Tick = 100 };
            HeroState braum = world.Heroes[0];
            braum.Cast = new ActiveCast(1, AbilitySlot.W, 90, Direction.From(new Vec2(1, 0)));
            HeroEffects.GiveShield(world, new TickData(), braum, 1, 1, 20, 60);
            var tick = new TickData();
            tick.Hits.Add(new PendingHit(2, 4, 1, 33, 14_000, new Vec2(1_000, 0), canBeBlocked: false));
            new CombatStage().ResolveHits(world, tick);
            Assert.Equal(new[] { (SimEventKind.ShieldDamaged, 20), (SimEventKind.Damage, 10) }, tick.Events.Select(e => (e.Kind, e.Amount)));
        }

        [Fact]
        public void Shoulder()
        {
            // Three ticks in which he can be seen coming (ruling R71), then 4 m in 9 ticks if nobody is there.
            var alone = Match().At(0, Verb.CastE, 1_000);
            Assert.Equal(At(0, 0), alone.Until(3).Hero.Position);
            Assert.InRange(alone.Until(11).Hero.Position.X, 3_550, 3_560);
            Assert.Equal(At(4_000, 0), alone.Until(12).Hero.Position);
            Assert.Equal((0, 360), (alone[AbilitySlot.E].Charges, alone[AbilitySlot.E].NextChargeTick));
            Assert.Empty(alone.TicksOf(SimEventKind.CastReleased));

            // Their bodies touch after 2 m. That is on the fifth step, tick 7.
            var match = Match(At(3_000, 0), At(4_200, 0)).At(0, Verb.CastE, 1_000).Until(17);
            Assert.Equal(new[] { (7, 100) }, match.LossesOf(match.Enemy));
            Assert.Empty(match.LossesOf(match.World.Heroes[4])); // only the first one
            Assert.Equal(new[] { new Status(StatusKind.Stun, 1, 0, 22) }, match.Enemy.Statuses);
            Assert.InRange(match.Hero.Position.X, 1_995, 2_005);
            Assert.Equal(new[] { 7 }, match.TicksOf(SimEventKind.CastReleased));

            // The stun ends a basic that would have landed on 6. It is over on 20, and he starts again.
            var late = Match(At(2_000, 0)).At(0, Verb.CastE, 1_000).At(1, Verb.AttackTarget, target: 1, seat: 3).Until(23);
            Assert.Equal(new[] { (5, 100) }, late.LossesOf(late.Enemy));
            Assert.Equal(new[] { 1, 20 }, late.TicksOf(SimEventKind.AttackStarted, sourceId: 4));
            Assert.Equal(new[] { 6 }, late.TicksOf(SimEventKind.AttackCancelled, sourceId: 4));
            Assert.Empty(late.LossesOf(late.Hero));

            // The end of his way and one millimetre more.
            Assert.Single(Match(At(5_000, 0)).At(0, Verb.CastE, 1_000).Until(17).TicksOf(SimEventKind.Damage));
            Assert.Empty(Match(At(5_001, 0)).At(0, Verb.CastE, 1_000).Until(17).TicksOf(SimEventKind.Damage));

            // Someone who stands against him is hit on the first step, in front of him and not behind him.
            Assert.Equal(new[] { 3 }, Match(At(1_000, 0)).At(0, Verb.CastE, 1_000).Until(17).TicksOf(SimEventKind.Damage));
            var away = Match(At(-1_000, 0)).At(0, Verb.CastE, 1_000).Until(17);
            Assert.Equal(At(4_000, 0), away.Hero.Position);
            Assert.Empty(away.TicksOf(SimEventKind.Damage));

            // Standard recovery: ticks 12 to 16 after the whole way, and five ticks after the contact, wherever that was. So he is always nine
            // ticks ahead of the one he stunned, and Sweep, which takes six, always lands before that one can do anything.
            Assert.Equal(new[] { 0, 17 }, Match(At(0, 20_000)).At(0, Verb.CastE, 1_000).At(13, Verb.CastQ, 1_000).Until(30).TicksOf(SimEventKind.CastStarted));
            foreach (var (distance, contact) in new[] { (1_000, 3), (1_500, 4), (3_000, 7), (5_000, 11) })
            {
                var follows = Match(At(distance, 0)).At(0, Verb.CastE, 1_000).At(contact + 1, Verb.CastQ, 1_000).At(contact + 2, Verb.CastQ, 1_000);
                follows.At(contact + 11, Verb.CastW, -1_000, seat: 3).Until(contact + 30);
                Assert.Equal(new[] { 0, contact + 6 }, follows.TicksOf(SimEventKind.CastStarted));
                Assert.Equal(new[] { (contact, 100), (contact + 12, 155) }, follows.LossesOf(follows.Enemy));
                Assert.Equal(new[] { contact + 15 }, follows.TicksOf(SimEventKind.CastStarted, sourceId: 4));
            }

            // Stunned in those three ticks he goes nowhere.
            var stopped = Match(At(3_000, 0)).At(0, Verb.CastE, 1_000).Until(2);
            stopped.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 10) };
            Assert.Equal(At(0, 0), stopped.Until(17).Hero.Position);
            Assert.Equal(new[] { 2 }, stopped.TicksOf(SimEventKind.CastCancelled));
        }

        [Fact]
        public void Shoulder_ignores_allies()
        {
            // An ally right in the way. He goes through him without moving him (ruling R69), and the enemy behind him is hit.
            var match = Match(At(3_500, 0));
            match.World.Heroes[1].Position = At(1_400, 200);
            match.At(0, Verb.CastE, 1_000).Until(17);
            Assert.Equal(At(1_400, 200), match.World.Heroes[1].Position);
            Assert.Equal(100, Assert.Single(match.LossesOf(match.Enemy)).Amount);
            Assert.Empty(match.LossesOf(match.World.Heroes[1]));
            Assert.Empty(match.World.Heroes[1].Statuses);
        }

        [Fact]
        public void A_guard_stops_the_hurt_and_the_stun_of_shoulder()
        {
            var match = Match(At(3_000, 0)).At(0, Verb.CastE, 1_000).At(5, Verb.CastW, -1_000, seat: 3).Until(17);
            Assert.Equal((7, 100), match.Events.Where(e => e.Kind == SimEventKind.Blocked).Select(e => (e.Tick, e.Amount)).Single());
            Assert.Empty(match.LossesOf(match.Enemy));
            Assert.Empty(match.Enemy.Statuses);
            Assert.InRange(match.Hero.Position.X, 1_995, 2_005); // the body is still in the way

            // From behind it stops nothing.
            var back = Match(At(3_000, 0)).At(0, Verb.CastE, 1_000).At(5, Verb.CastW, 1_000, seat: 3).Until(17);
            Assert.Equal(new[] { (7, 100) }, back.LossesOf(back.Enemy));
        }

        [Fact]
        public void Two_who_charge_each_other_both_hit()
        {
            var match = new PracticeMatch(BraumKit.Hero, BraumKit.Hero, At(5_000, 0));
            match.At(0, Verb.CastE, 1_000).At(0, Verb.CastE, -1_000, seat: 3).Until(9);
            Assert.Equal(new[] { (7, 100) }, match.LossesOf(match.Hero));
            Assert.Equal(new[] { (7, 100) }, match.LossesOf(match.Enemy));
            Assert.Equal(StatusKind.Stun, Assert.Single(match.Hero.Statuses).Kind);
            Assert.Equal(StatusKind.Stun, Assert.Single(match.Enemy.Statuses).Kind);
            Assert.InRange((match.Enemy.Position - match.Hero.Position).Length, 1_000, 1_001);
            Assert.Equal(5_000, match.Hero.Position.X + match.Enemy.Position.X);
        }

        /// <summary>
        /// A dash goes through people, but not through a charge that runs into it. The matrix found all three: he flew on into Braum, and who
        /// was then moved depended on the seat.
        /// </summary>
        [Theory]
        [InlineData(4_500, 0, 3)] // on the last step of the dash, which ends exactly where Braum stands
        [InlineData(4_500, 0, 0)]
        [InlineData(2_500, 0, 1)]
        [InlineData(4_500, 700, 2)]
        public void A_charge_catches_someone_in_the_middle_of_a_dash(int x, int y, int dashPress)
        {
            (Vec2, Vec2) Play(int braum, int jinwoo)
            {
                HeroDef b = BraumKit.Hero, j = JinwooKit.Practice;
                var match = braum == 0 ? new PracticeMatch(b, j) : new PracticeMatch(j, b);
                match.World.Heroes[braum].Position = At(x, y);
                match.World.Heroes[jinwoo].Position = At(0, 0);
                foreach (var (tick, verb, seat, aim) in new[] { (0, Verb.CastE, braum, -x), (dashPress, Verb.CastE, jinwoo, x) }.OrderBy(o => o.Item1))
                    match.At(tick, verb, aim, seat == braum ? -y : y, seat: seat);
                Vec2 before = default;
                while (match.Events.All(e => e.Kind != SimEventKind.Damage))
                {
                    Assert.True(match.World.Tick < 12, "Braum never hit him.");
                    before = match.World.Heroes[braum].Position;
                    match.Until(match.World.Tick + 1);
                }
                Vec2 shoulder = match.World.Heroes[braum].Position, caught = match.World.Heroes[jinwoo].Position;
                Assert.InRange((shoulder - caught).Length, 999, 1_004);
                Assert.True((shoulder - At(x, y)).Length >= (before - At(x, y)).Length, "The charge was thrown back.");
                match.Until(match.World.Tick + 10);
                Assert.Equal((shoulder, caught), (match.World.Heroes[braum].Position, match.World.Heroes[jinwoo].Position));
                return (shoulder, caught);
            }
            Assert.Equal(Play(0, 3), Play(3, 0));
        }

        [Fact]
        public void A_wall_or_a_root_ends_shoulder()
        {
            var match = Match(At(3_000, 0)).At(0, Verb.CastE, 1_000).Until(5);
            match.Hero.Statuses = new[] { new Status(StatusKind.Root, 4, 0, 8) };
            Assert.Equal(At(888, 0), match.Until(17).Hero.Position);
            Assert.Empty(match.LossesOf(match.Enemy));

            // Someone who stands right at the edge of the map is met before it.
            var edge = Match(At(72_000, 0));
            edge.Hero.Position = At(69_500, 0);
            edge.At(0, Verb.CastE, 1_000).Until(17);
            Assert.Equal(new[] { (6, 100) }, edge.LossesOf(edge.Enemy));
            var empty = Match();
            empty.Hero.Position = At(69_500, 0);
            Assert.Equal(At(72_000, 0), empty.At(0, Verb.CastE, 1_000).Until(17).Hero.Position);
        }

        /// <summary>Two Braums and a Jinwoo on each side. Nobody comes back from death here, so two of each have the HP to last to the end.</summary>
        private static Simulation LongMatch()
        {
            var team = new[] { With(BraumKit.Hero, 8_000), With(JinwooKit.Practice, 200_000), With(BraumKit.Hero, 200_000) };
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
            foreach (var arrived in CommandScript.RandomWithCasts(13, ticks, AllSeats))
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

            // It was worth playing: he used all three, hit with both, blocked, and lost a cast to a stun. With other rules another seed may be needed.
            foreach (int braum in new[] { 1, 3, 4, 6 })
                foreach (var slot in new[] { AbilitySlot.Q, AbilitySlot.W, AbilitySlot.E })
                    Assert.Contains(events, e => e.Kind == SimEventKind.CastStarted && e.SourceId == braum && e.Amount == (int)slot);
            foreach (var kind in new[] { StatusKind.Slow, StatusKind.Stun })
                Assert.InRange(events.Count(e => e.Kind == SimEventKind.StatusApplied && e.Amount == (int)kind), 10, ticks);
            foreach (var kind in new[] { SimEventKind.Blocked, SimEventKind.CastCancelled, SimEventKind.AttackCancelled, SimEventKind.Executed })
                Assert.Contains(events, e => e.Kind == kind);
            Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.Tick > ticks - 300);

            // The same on every computer. It changes only together with RulesVersion.
            Assert.Equal("d7e65cde784153aa", original[^1].ToString("x16"));
        }

        [Fact]
        public void Random_play_stays_mirrored()
        {
            int stuns = 0;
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

                // Red does exactly what blue does, swapped, in one match. So they often charge each other on the same tick.
                var blue = CommandScript.RandomWithCasts(seed, ticks, 0, 1, 2);
                var red = CommandScript.Mirrored(blue);
                var even = LongMatch();
                for (int i = 0; i < ticks; i++)
                {
                    var tick = even.Step(blue[i].Concat(red[i]).ToList());
                    stuns += tick.Events.Count(e => e.Kind == SimEventKind.StatusApplied && e.Amount == (int)StatusKind.Stun);
                    SimulationTests.AssertMirrored(even.World, even.World);
                }
            }
            Assert.True(stuns >= 10, $"Only {stuns} were stunned.");
        }
    }
}
