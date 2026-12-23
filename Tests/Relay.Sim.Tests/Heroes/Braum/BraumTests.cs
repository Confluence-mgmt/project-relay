using Relay.Sim;
using Relay.Sim.Tests.Camps;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.Movement;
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
            // 155 times 1.8 (ruling R82). A camp has no statuses, so nothing else happens to it.
            var match = new CampMatch(BraumKit.Hero);
            var home = match.Of(CampMatch.Fang).State.Home;
            match.Place(1, home.X - 3_000, home.Y).Until(301).Order(1, Verb.CastQ, x: 1_000).Until(320);
            var hit = Assert.Single(match.Events, e => e.TargetId == CampMatch.Fang);
            Assert.Equal((307, SimEventKind.Damage, 279), (hit.Tick, hit.Kind, hit.Amount));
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
            // The punch lands on 13, on the third tick of the guard. From 14 on he may do anything, and what he pressed meanwhile comes then.
            PracticeMatch Blocked() => Match(At(1_500, 0), Around(50, 1_500)).At(7, Verb.AttackTarget, target: 1, seat: 3).At(10, Verb.CastW, 1_000).Until(14);
            var block = Blocked();
            Assert.Equal(new[] { 13 }, block.Events.Where(e => e.Kind == SimEventKind.Blocked).Select(e => e.Tick));
            Assert.Equal(new[] { 10, 14 }, Blocked().At(14, Verb.CastQ, 1_000).Until(40).TicksOf(SimEventKind.CastStarted));
            Assert.Equal(new[] { 10, 20 }, Blocked().At(20, Verb.CastE, 1_000).Until(40).TicksOf(SimEventKind.CastStarted));

            // Pressed before the block. The block frees him on 14. A charge that is back in four ticks or less is still waited for, a later one is not:
            // the block pays, and he hits back at once (ruling R72).
            foreach (var (back, startsOn) in new[] { (0, 14), (18, 18), (19, 0), (30, 0) })
            {
                var early = Match(At(1_500, 0)).At(7, Verb.AttackTarget, target: 1, seat: 3).At(10, Verb.CastW, 1_000).At(11, Verb.CastQ, 1_000).Until(11);
                if (back > 0) early.Hero.Abilities[(int)AbilitySlot.Q] = new AbilityState(0, back, 0);
                early.Until(40);
                Assert.Equal(startsOn > 0 ? new[] { 10, startsOn } : new[] { 10 }, early.TicksOf(SimEventKind.CastStarted));
                Assert.Equal(startsOn > 0 ? new (int, CastRefusalReason)[0] : new[] { (14, CastRefusalReason.NotReady) }, early.Refusals);
            }
            foreach (var (back, hitsFrom) in new[] { (18, 18), (19, 14) })
            {
                var hitting = Match(At(1_500, 0)).At(7, Verb.AttackTarget, target: 1, seat: 3).At(10, Verb.CastW, 1_000).At(11, Verb.CastQ, 1_000).At(11, Verb.AttackTarget, target: 4).Until(12);
                hitting.Hero.Abilities[(int)AbilitySlot.Q] = new AbilityState(0, back, 0);
                hitting.Until(40);
                var first = hitting.Events.First(e => e.SourceId == 1 && e.Tick > 13 && (e.Kind == SimEventKind.AttackStarted || e.Kind == SimEventKind.CastStarted));
                Assert.Equal((hitsFrom, back == 18 ? SimEventKind.CastStarted : SimEventKind.AttackStarted), (first.Tick, first.Kind));
            }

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
        public void Any_perfect_block_frees_him()
        {
            // A minion and a camp too: his guard is gone, so nothing is left to hold him for. SPEC section 12 only denies them a bonus.
            foreach (bool isCamp in new[] { false, true })
            {
                var battle = new Combat.UnitBattle(hero: BraumKit.Hero).Place(0, 0, 0);
                int source = isCamp ? CampMatch.Fang : battle.Minion(Team.Red, 1_500, 0);
                battle.Units.At(5, tick => tick.Hits.Add(new PendingHit(99, source, 1, 50, toSource: At(1_000, 0))));
                battle.Until(2).Send(0, Verb.CastW, x: 1_000).Until(6).Send(0, Verb.CastQ, x: 1_000).Until(8);
                Assert.Equal(new[] { (SimEventKind.Blocked, 1, 5, 50) }, battle.Hits);
                Assert.Equal(new[] { 2, 6 }, battle.Events.Where(e => e.Kind == SimEventKind.CastStarted && e.SourceId == 1).Select(e => e.Tick));
            }
        }

        [Fact]
        public void The_earlier_of_two_charges_catches_him()
        {
            // Jinwoo dashes at two Braums who charge side by side, one 3 cm behind the other. Both touch him on the same tick, the first after
            // 1.96 steps of his. There he stops, whichever seat that one has.
            foreach (int near in new[] { 0, 1 })
            {
                var match = new PracticeMatch(BraumKit.Hero, JinwooKit.Practice, At(0, 0));
                match.World.Heroes[near].Position = At(3_000, 500);
                match.World.Heroes[1 - near].Position = At(3_030, -500);
                match.At(0, Verb.CastE, -1_000, seat: 0).At(0, Verb.CastE, -1_000, seat: 1).At(3, Verb.CastE, 1_000, seat: 3).Until(5);
                Assert.Equal(2, match.LossesOf(match.Enemy).Length);
                Assert.InRange(match.Enemy.Position.X, 1_258, 1_266);
                Assert.Equal(0, match.Enemy.Position.Y);
            }
        }

        [Fact]
        public void Of_two_charges_on_one_tick_the_earlier_one_hits_first()
        {
            // Two Braums side by side, one 3 cm behind the other, and someone with too little HP for both. They touch him after 2,134 and 2,164 mm,
            // on the same step. The one in front hits first and the other one ends it, whichever seat he has and whoever pressed first.
            foreach (int near in new[] { 0, 1 })
            {
                var match = new PracticeMatch(BraumKit.Hero, Tough, At(0, 0));
                match.World.Heroes[near].Position = At(3_000, 500);
                match.World.Heroes[1 - near].Position = At(3_030, -500);
                match.Enemy.Hp = 150;
                match.At(0, Verb.CastE, -1_000, seat: 0).At(0, Verb.CastE, -1_000, seat: 1).Until(8);
                Assert.Equal(new[] { (7, near + 1, 100), (7, 2 - near, 50) }, match.Events.Where(e => e.Kind == SimEventKind.Damage).Select(e => (e.Tick, e.SourceId, e.Amount)));
            }
        }

        [Fact]
        public void A_charge_that_a_wall_has_stopped_lands_only_once()
        {
            // At the edge of the map, held until 17, and someone walks into him. He is pushed like one who only stands there.
            foreach (var from in new[] { At(-1_300, 700), At(-1_000, -900) })
            {
                PracticeMatch charges = Edge().At(0, Verb.CastE, 1_000), stands = Edge();
                foreach (var match in new[] { charges, stands }) match.At(5, Verb.Move, 72_000, 0, seat: 3);
                for (int tick = 5; tick < 17; tick++)
                    Assert.Equal((tick, stands.Until(tick).Hero.Position, stands.Enemy.Position), (tick, charges.Until(tick).Hero.Position, charges.Enemy.Position));
                Assert.NotEqual(At(72_000, 0), stands.Hero.Position);

                PracticeMatch Edge()
                {
                    var match = Match(At(72_000, 0) + from);
                    match.Hero.Position = At(72_000, 0);
                    return match;
                }
            }
        }

        [Fact]
        public void A_charge_that_starts_against_a_wall_never_leaves_the_ground()
        {
            // Someone walks into him around the tick of his first step. He is pushed like one who only stands there, and does not jump.
            foreach (int walks in new[] { 0, 1, 2, 3 })
            {
                PracticeMatch charges = Edge().At(0, Verb.CastE, 1_000), stands = Edge();
                foreach (var match in new[] { charges, stands }) match.At(walks, Verb.Move, 72_000, 0, seat: 3);
                for (int tick = 1; tick < 17; tick++)
                    Assert.Equal((tick, stands.Until(tick).Hero.Position, stands.Enemy.Position), (tick, charges.Until(tick).Hero.Position, charges.Enemy.Position));
                Assert.NotEqual(At(72_000, 0), stands.Hero.Position);

                static PracticeMatch Edge()
                {
                    var match = Match(At(70_700, 700));
                    match.Hero.Position = At(72_000, 0);
                    return match;
                }
            }
        }

        [Fact]
        public void A_charge_against_a_wall_makes_no_room_for_a_friend_who_stands_in_him()
        {
            // As it can be in a place too tight for all: he is pushed like one who only stands there, because he goes nowhere.
            PracticeMatch charges = Edge(true), stands = Edge(false);
            Assert.Equal((stands.Hero.Position, stands.World.Heroes[1].Position), (charges.Hero.Position, charges.World.Heroes[1].Position));
            Assert.NotEqual(At(72_000, 0), stands.Hero.Position);

            static PracticeMatch Edge(bool charge)
            {
                var match = Match();
                match.Hero.Position = At(72_000, 0);
                if (charge) match.At(0, Verb.CastE, 1_000);
                match.Until(3);
                match.World.Heroes[1].Position = At(71_500, 500);
                return match.Until(4);
            }
        }

        [Fact]
        public void Who_is_caught_lands_beside_whoever_stands_there()
        {
            // Braum charges into a dashing Jinwoo. Then the same with an ally of Jinwoo's standing where he was caught: he makes room for both, back
            // along his own line, and neither of them is moved.
            var free = Play(null);
            Vec2 caught = free.Enemy.Position, ally = caught + At(-200, 500);
            var taken = Play(ally);
            Assert.Equal(ally, taken.World.Heroes[4].Position);
            Assert.Equal(free.Hero.Position, taken.Hero.Position);
            Assert.Equal(0, taken.Enemy.Position.Y);
            Assert.InRange(taken.Enemy.Position.X, caught.X - 1_070, caught.X - 1_066);
            Assert.Single(taken.LossesOf(taken.Enemy));

            static PracticeMatch Play(Vec2? standing)
            {
                var match = new PracticeMatch(BraumKit.Hero, JinwooKit.Practice, At(0, 0));
                match.Hero.Position = At(4_500, 0);
                if (standing is Vec2 place) match.World.Heroes[4].Position = place;
                match.At(0, Verb.CastE, -1_000).At(2, Verb.CastE, 1_000, seat: 3);
                while (match.LossesOf(match.Enemy).Length == 0 && match.World.Tick < 12) match.Until(match.World.Tick + 1);
                return match;
            }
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

            // No basic and no other ability until it is over. The newest one pressed meanwhile comes right after it.
            var busy = Match(At(1_500, 0)).At(0, Verb.CastW, 1_000).At(1, Verb.AttackTarget, target: 4).At(10, Verb.CastQ, 1_000).At(25, Verb.CastE, 1_000).At(26, Verb.CastQ, 1_000).Until(40);
            Assert.Empty(busy.Refusals);
            Assert.Equal(new[] { 0, 30 }, busy.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(AbilitySlot.Q, busy.Hero.Cast!.Value.Slot);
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

        // Everything the enemy lands from the opening of the guard to its fourth tick, so the stun ends the cast on its ticks 1 to 5.
        [Theory]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        [InlineData(8)]
        public void A_stun_closes_the_guard_too(int shoulder) // ruling R66
        {
            // W is pressed on 4. One Braum stands against his side and shoulders him after his three ticks of windup, the other strikes from the front on 9, the guard's last tick.
            var match = Play(BraumKit.Hero, shoulder);
            Assert.Equal(new[] { shoulder + 1 }, match.TicksOf(SimEventKind.CastCancelled));
            Assert.Equal(new[] { (shoulder, 100), (9, 92) }, match.LossesOf(match.Hero));
            Assert.DoesNotContain(match.Events, e => e.Kind == SimEventKind.Blocked);
            Assert.Null(match.Hero.Guard);

            // Kite's guard comes at once and is no cast to cancel. It stays open, also when the stun ends her Q.
            var kite = Play(KiteKit.Practice, shoulder);
            Assert.Equal(new[] { (shoulder, 100) }, kite.LossesOf(kite.Hero));
            Assert.Equal(9, Assert.Single(kite.Events, e => e.Kind == SimEventKind.Blocked).Tick);
            Assert.Equal(shoulder == 4 ? 0 : 1, kite.TicksOf(SimEventKind.CastCancelled).Length);

            // Jinwoo's arms come down with the stun like Braum's (ruling R101).
            var jinwoo = Play(JinwooKit.Practice, shoulder);
            Assert.Equal(new[] { shoulder + 1 }, jinwoo.TicksOf(SimEventKind.CastCancelled));
            Assert.Equal(new[] { (shoulder, 100), (9, 92) }, jinwoo.LossesOf(jinwoo.Hero));

            static PracticeMatch Play(HeroDef hero, int shoulder)
            {
                var match = new PracticeMatch(hero, BraumKit.Hero, At(0, 1_000), At(1_500, 0)).At(0, Verb.AttackTarget, target: 1, seat: 4);
                for (int tick = 1; tick < 10; tick++)
                {
                    if (tick == 4) match.At(tick, Verb.CastW, 1_000);
                    if (tick == 5 && hero == KiteKit.Practice) match.At(tick, Verb.CastQ, 1_000);
                    if (tick == shoulder - 3) match.At(tick, Verb.CastE, 0, -1_000, seat: 3);
                    match.Until(tick + 1);
                }
                return match;
            }
        }

        // SPEC sections 07 and 09: a bite of 40, a blow of 26, and a gate's 145, which no guard stops. The brace weakens all three (ruling R66).
        [Theory]
        [InlineData(UnitKind.Camp, 40, 26)]
        [InlineData(UnitKind.MeleeMinion, 26, 16)]
        [InlineData(UnitKind.Gate, 145, 94)]
        public void Brace_weakens_units_too(UnitKind kind, int damage, int braced)
        {
            int lands = FirstHit(null).Tick;
            Assert.Equal((lands, SimEventKind.Damage, damage), FirstHit(null));
            Assert.Equal((lands, SimEventKind.Damage, braced), FirstHit(lands - 6));
            Assert.Equal((lands, SimEventKind.Damage, braced), FirstHit(lands - 29));
            Assert.Equal((lands, SimEventKind.Damage, damage), FirstHit(lands - 30));
            Assert.Equal((lands, SimEventKind.Damage, damage), FirstHit(lands - 6, aimX: -1_000));
            Assert.Equal((lands, kind == UnitKind.Gate ? SimEventKind.Damage : SimEventKind.Blocked, damage), FirstHit(lands - 5));

            // The first thing this unit does to him, on the real loop with the real lanes and camps. He always stands west of it.
            (int Tick, SimEventKind Kind, int Amount) FirstHit(int? press, int aimX = 1_000)
            {
                var world = new WorldState(1, Enumerable.Repeat(BraumKit.Hero, 6).ToArray());
                var idle = new IdleStages();
                var match = new Simulation(world, new StageSet { Economy = idle, Ending = idle }, field: TestField.Crossroads);
                var (arrives, place) = kind == UnitKind.Camp ? (301, At(-28_000, 13_000)) : kind == UnitKind.Gate ? (40, At(38_000, 26_000)) : (40, At(0, 26_000));
                int source = kind == UnitKind.Camp ? TestField.WestFang : TestField.RedUpperGate, sequence = 0;
                while (world.Tick < 500)
                {
                    var orders = new List<StampedCommand>();
                    void Order(Verb verb, int target = EntityIds.None, int x = 0) => orders.Add(new StampedCommand(world.Tick, new Command(0, ++sequence, 0, verb, target, x, 0)));
                    if (world.Tick == arrives)
                    {
                        world.Heroes[0].Position = place;
                        if (kind == UnitKind.MeleeMinion) source = world.SpawnMinion(kind, Team.Red, SmithLane.Upper, place + At(1_200, 0), Direction.From(At(-1, 0)));
                        if (kind == UnitKind.Camp) Order(Verb.AttackTarget, source);
                    }
                    if (world.Tick == arrives + 12) Order(Verb.Hold);
                    if (world.Tick == press) Order(Verb.CastW, x: aimX);
                    foreach (var e in match.Step(orders).Events)
                        if (e.TargetId == 1 && e.SourceId == source && e.Kind is SimEventKind.Damage or SimEventKind.Blocked) return (e.Tick, e.Kind, e.Amount);
                }
                throw new InvalidOperationException("Nothing hit him.");
            }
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
        public void Shoulder_takes_the_first_of_two_in_one_step()
        {
            // One on each side of his way. He would touch them after 1,834 and 2,034 mm, both on the fifth step (1,778 to 2,222), whoever has which seat.
            foreach (int near in new[] { 3, 4 })
            {
                var match = near == 3 ? Match(At(2_700, 500), At(2_900, -500)) : Match(At(2_900, -500), At(2_700, 500));
                match.At(0, Verb.CastE, 1_000).Until(17);
                Assert.Equal(new[] { (7, 100) }, match.LossesOf(match.World.Heroes[near]));
                Assert.Empty(match.LossesOf(match.World.Heroes[7 - near]));
                Assert.Empty(match.World.Heroes[7 - near].Statuses);
                Assert.InRange(match.Hero.Position.X, 1_830, 1_838);
            }
        }

        [Fact]
        public void Shoulder_hits_harder_with_a_bonus_and_a_rank()
        {
            // 100% + 40% + 6 x 3%.
            foreach (var (rank, bonusBp, amount) in new[] { (0, 0, 100), (6, 0, 118), (0, 4_000, 140), (6, 4_000, 158) })
            {
                var match = Match(At(3_000, 0));
                match.Hero.Rank = rank;
                if (bonusBp > 0) match.Hero.DamageBuff = new DamageBuff(bonusBp, 300);
                match.At(0, Verb.CastE, 1_000).Until(17);
                Assert.Equal(new[] { (7, amount) }, match.LossesOf(match.Enemy));
            }
        }

        [Fact]
        public void Shoulder_reveals_him_in_brush() // rulings R14 and R39
        {
            // On the upper road, with 3 m of brush from the middle to the east. He touches the enemy after 3 m, on the seventh step, tick 9.
            Assert.Equal(new[] { 0, 9 + 45 }, Play(from: -1_500, enemy: 2_500)); // from the open into the brush
            Assert.Equal(new[] { 8 + 45, 9 + 45 }, Play(from: 0, enemy: 4_000)); // the edge is still in it
            Assert.Equal(new[] { 8 + 45, 8 + 45 }, Play(from: 0, enemy: 20_000)); // without a hit until he runs out of it, on 9
            Assert.Equal(new[] { 7 + 45, 7 + 45 }, Play(from: 500, enemy: 4_500)); // the hit is outside

            // When he stops being revealed, as of tick 8 and as of tick 9.
            static int[] Play(int from, int enemy)
            {
                var world = new WorldState(1, Enumerable.Repeat(BraumKit.Hero, 6).ToArray());
                world.Heroes[0].Position = At(from, 26_000);
                world.Heroes[3].Position = At(enemy, 26_000);
                var brush = new SightMap(Array.Empty<MapRect>(), new[] { new MapRect(At(0, 24_500), At(3_000, 27_500)) });
                var match = new Simulation(world, new StageSet(), new MatchMap(brush, new[] { RealMap.Grid }));
                var ends = new List<int>();
                while (world.Tick < 10)
                {
                    match.Step(world.Tick > 0 ? Array.Empty<StampedCommand>() : new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastE, 0, 1_000, 0)) });
                    ends.Add(world.Heroes[0].BrushRevealEndTick);
                }
                return new[] { ends[8], ends[9] };
            }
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
            foreach (var arrived in CommandScript.RandomWithCasts(23, ticks, AllSeats))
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
            Assert.Equal("1d71c9542ea48256", original[^1].ToString("x16"));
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
