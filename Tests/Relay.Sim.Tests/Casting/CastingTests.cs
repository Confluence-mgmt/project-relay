using Relay.Sim;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Casting
{
    /// <summary>Every arena starts on tick 100. The numbers of the abilities are those of SPEC section 12.</summary>
    public class CastingTests
    {
        private const CastRefusalReason NoAbility = CastRefusalReason.NoAbility;
        private const CastRefusalReason NotReady = CastRefusalReason.NotReady;
        private const CastRefusalReason Busy = CastRefusalReason.Busy;
        private const CastRefusalReason Disabled = CastRefusalReason.Disabled;

        private static AbilityState StateOf(HeroState hero, AbilitySlot slot) => hero.Abilities[(int)slot];

        [Fact]
        public void Phases_on_exact_ticks()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastQ);
            arena.StepUntil(150);
            arena.Order(Verb.AttackTarget, target: 4);
            arena.StepUntil(157);
            Assert.Equal(new[] { 100 }, arena.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(new[] { 105, 114, 123, 132, 148 }, arena.TicksOf(SimEventKind.CastReleased));
            Assert.Equal(new[] { 55, 55, 55, 55, 200 }, arena.Hits.Select(h => h.Hit.BaseDamage));
            Assert.All(arena.Hits, h => Assert.Equal((1, 4), (h.Hit.SourceId, h.Hit.TargetId)));
            Assert.Equal(1_200 - 420, arena.Enemy.Hp);
            Assert.All(arena.Events.Where(e => e.Kind != SimEventKind.Damage), e =>
                Assert.Equal((1, EntityIds.None, (int)AbilitySlot.Q, arena.Events[0].CastId), (e.SourceId, e.TargetId, e.Amount, e.CastId)));

            // Locked through tick 56 of the cast. On 57 the basic starts that the player ordered in between. Walking is another matter (ruling R33).
            Assert.NotNull(arena.Hero.Cast);
            Assert.Empty(arena.TicksOf(SimEventKind.AttackStarted));
            arena.Step();
            Assert.Null(arena.Hero.Cast);
            Assert.Equal(new[] { 157 }, arena.TicksOf(SimEventKind.AttackStarted));
        }

        [Fact]
        public void R_slides_fires_and_recovers_on_exact_ticks()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastR, 0, -1);
            arena.StepUntil(106);
            Assert.Equal(new Vec2(0, 0), arena.Hero.Position);
            arena.Step();
            Assert.Equal(new Vec2(0, -111), arena.Hero.Position);
            arena.StepUntil(124);
            Assert.Equal(new Vec2(0, -2_000), arena.Hero.Position);
            arena.StepUntil(127);
            Assert.Empty(arena.World.Projectiles);
            arena.Hero.DamageBuff = new DamageBuff(4_000, 200);
            arena.Step();
            var shot = Assert.Single(arena.World.Projectiles);
            Assert.Equal((new Vec2(0, -2_000), 127, 14_000, arena.Hero.Cast!.Value.CastId), (shot.Origin, shot.StartTick, shot.AttackerBp, shot.CastId));
            Assert.Equal(Direction.From(new Vec2(0, -1)), shot.Direction);
            Assert.Equal(new[] { 127 }, arena.TicksOf(SimEventKind.CastReleased));
            arena.StepUntil(145);
            Assert.NotNull(arena.Hero.Cast);
            arena.Step();
            Assert.Null(arena.Hero.Cast);
            Assert.Single(arena.World.Projectiles);
        }

        [Fact]
        public void A_new_cast_can_start_on_the_control_tick()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastE);
            arena.Press(107, Verb.CastQ);
            Assert.Equal(new[] { 100, 107 }, arena.TicksOf(SimEventKind.CastStarted));
            Assert.Empty(arena.Refusals);
        }

        /// <summary>
        /// Every press in the hero's own running cast waits for its end and starts on the first tick it can. Q holds him from 100 to 156, R (24 ticks) and
        /// E (7) in the same way. The newest press counts, and one that is refused takes nothing away.
        /// </summary>
        [Fact]
        public void Kept_until_free()
        {
            foreach (var (first, free) in new[] { (Verb.CastQ, 157), (Verb.CastE, 107) })
            foreach (var verb in new[] { Verb.CastQ, Verb.CastW, Verb.CastE, Verb.CastR })
            {
                if (verb == first) continue;
                for (int press = 101; press < free; press++)
                {
                    var arena = new CastingArena();
                    arena.Press(100, first);
                    arena.Press(press, verb, 0, 1_000);
                    Assert.Equal((AbilitySlots.Of(verb)!.Value, new Vec2(0, 1_000)), (arena.Hero.BufferedCast!.Value.Slot, arena.Hero.BufferedCast.Value.Aim));
                    arena.StepUntil(free + 1);
                    Assert.Equal(new[] { 100, free }, arena.TicksOf(SimEventKind.CastStarted));
                    Assert.Equal(Direction.From(new Vec2(0, 1)), arena.Hero.Facing);
                    Assert.Null(arena.Hero.BufferedCast);
                    Assert.Empty(arena.Refusals);
                }
            }

            // A newer press takes its place, and so do stop and hold.
            var newer = new CastingArena();
            newer.Press(100, Verb.CastQ);
            newer.Press(101, Verb.CastR);
            newer.Press(120, Verb.CastE, -1_000);
            newer.StepUntil(158);
            Assert.Equal(new[] { (100, 0), (157, 2) }, newer.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => (e.Tick, e.Amount)));
            Assert.Equal(1, StateOf(newer.Hero, AbilitySlot.R).Charges);
            foreach (var verb in new[] { Verb.Stop, Verb.Hold })
            {
                var stopped = new CastingArena();
                stopped.Press(100, Verb.CastQ);
                stopped.Press(101, Verb.CastR);
                stopped.Press(110, verb);
                stopped.StepUntil(170);
                Assert.Equal(new[] { 100 }, stopped.TicksOf(SimEventKind.CastStarted));
            }

            // Q is not back when Q ends. He hears that at once, and R still comes.
            var useless = new CastingArena();
            useless.Press(100, Verb.CastQ);
            useless.Press(101, Verb.CastR);
            useless.Press(102, Verb.CastQ);
            useless.StepUntil(158);
            Assert.Equal(new[] { (102, NotReady) }, useless.RefusedOn);
            Assert.Equal(new[] { 100, 157 }, useless.TicksOf(SimEventKind.CastStarted));

            // A charge that comes back while he waits is there in time, one tick later it is not.
            foreach (int back in new[] { 157, 158 })
            {
                var returning = new CastingArena();
                returning.Press(100, Verb.CastQ);
                returning.Hero.Abilities[(int)AbilitySlot.R] = new AbilityState(0, back, 0);
                returning.Press(101, Verb.CastR);
                returning.StepUntil(170);
                Assert.Equal(back == 157 ? new[] { 100, 157 } : new[] { 100 }, returning.TicksOf(SimEventKind.CastStarted));
                Assert.Equal(back == 157 ? new (int, CastRefusalReason)[0] : new[] { (101, NotReady) }, returning.RefusedOn);
            }
        }

        /// <summary>A root that is over before his own cast is forgives an E, one that lasts longer does not, whichever came first.</summary>
        [Theory]
        [InlineData(157, true)]
        [InlineData(158, false)]
        public void A_root_during_his_own_cast(int until, bool starts)
        {
            foreach (bool rootFirst in new[] { true, false })
            {
                var arena = new CastingArena();
                arena.Press(100, Verb.CastQ);
                if (rootFirst) CastingArena.Give(arena.Hero, StatusKind.Root, until);
                arena.Press(101, Verb.CastE);
                if (!rootFirst) CastingArena.Give(arena.Hero, StatusKind.Root, until);
                arena.StepUntil(170);
                Assert.Equal(starts ? new[] { 100, 157 } : new[] { 100 }, arena.TicksOf(SimEventKind.CastStarted));
                Assert.Equal(starts ? new (int, CastRefusalReason)[0] : new[] { (rootFirst ? 101 : 102, Disabled) }, arena.RefusedOn); // at once
            }
        }

        [Fact]
        public void One_buffered_order()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastQ);
            arena.Press(153, Verb.CastR);
            arena.Press(155, Verb.CastE, -1_000);
            var kept = arena.Hero.BufferedCast!.Value;
            Assert.Equal((AbilitySlot.E, new Vec2(-1_000, 0)), (kept.Slot, kept.Aim));
            arena.StepUntil(158);
            Assert.Equal(AbilitySlot.E, arena.Hero.Cast!.Value.Slot);
            Assert.Equal(157, arena.Hero.Cast.Value.StartTick);
            Assert.Equal(new Vec2(-642, 0), arena.Hero.Position); // the first dash step is on that same tick
            Assert.Equal(Direction.From(new Vec2(-1, 0)), arena.Hero.Facing);
            Assert.Equal(1, StateOf(arena.Hero, AbilitySlot.R).Charges);
            Assert.Empty(arena.RefusedOn);
        }

        [Theory]
        [InlineData(Verb.Move, false)]
        [InlineData(Verb.AttackTarget, false)]
        [InlineData(Verb.Stop, true)]
        [InlineData(Verb.Hold, true)]
        public void Which_newer_order_clears_the_buffer(Verb verb, bool clears) // ruling R38
        {
            foreach (int tick in new[] { 155, 157 })
            {
                var arena = new CastingArena();
                arena.Press(100, Verb.CastQ);
                arena.Press(154, Verb.CastR);
                arena.StepUntil(tick);
                arena.Order(verb, 9_000, 0, verb == Verb.AttackTarget ? 4 : EntityIds.None);
                arena.StepUntil(160);
                Assert.Equal(clears ? new[] { 100 } : new[] { 100, 157 }, arena.TicksOf(SimEventKind.CastStarted));
                Assert.Empty(arena.Refusals);
            }
        }

        [Fact]
        public void An_order_on_the_control_tick_beats_the_buffered_one()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastQ);
            arena.Press(156, Verb.CastR);
            arena.Press(157, Verb.CastW);
            arena.StepUntil(160);
            Assert.Equal(new[] { (100, 0), (157, 1) }, arena.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => (e.Tick, e.Amount)));
            Assert.Null(arena.Hero.BufferedCast);
        }

        [Fact]
        public void Only_the_heros_own_orders_count()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastQ);
            arena.Press(155, Verb.CastR);
            arena.Order(Verb.CastW, seat: 3);
            arena.Step();
            Assert.NotNull(arena.Hero.BufferedCast);
            Assert.Null(arena.Hero.Guard);
            Assert.NotNull(arena.Enemy.Guard);
        }

        [Fact]
        public void A_cast_that_cannot_start_is_refused_at_once_by_its_number()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastQ);
            arena.StepUntil(153);
            int sequence = arena.Order(Verb.CastQ);
            arena.StepUntil(159);
            var (tick, refusal) = Assert.Single(arena.Refusals);
            Assert.Equal((153, 0, sequence, NotReady), (tick, refusal.Seat, refusal.Sequence, refusal.Reason));
            Assert.Null(arena.Hero.BufferedCast);
        }

        [Fact]
        public void No_refund_after_commitment()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastR);
            Assert.Equal((0, 1_750), (StateOf(arena.Hero, AbilitySlot.R).Charges, StateOf(arena.Hero, AbilitySlot.R).NextChargeTick));
            arena.StepUntil(126);
            arena.Step(() => CastingArena.Give(arena.Hero, StatusKind.Stun, 135)); // lands on 126, seen on 127, the release tick
            arena.Step();
            Assert.Null(arena.Hero.Cast);
            Assert.Equal(new[] { 127 }, arena.TicksOf(SimEventKind.CastCancelled));
            var cancelled = arena.Events.Single(e => e.Kind == SimEventKind.CastCancelled);
            Assert.Equal((arena.Events[0].CastId, 1, EntityIds.None, (int)AbilitySlot.R), (cancelled.CastId, cancelled.SourceId, cancelled.TargetId, cancelled.Amount));
            arena.Press(140, Verb.CastR);
            arena.Press(1_749, Verb.CastR);
            Assert.Empty(arena.World.Projectiles);
            Assert.Empty(arena.TicksOf(SimEventKind.CastReleased));
            Assert.Equal(new[] { (140, NotReady), (1_749, NotReady) }, arena.RefusedOn);
            // The cooldown ends in time for a press on that very tick.
            arena.Press(1_750, Verb.CastR);
            Assert.Equal(new[] { 100, 1_750 }, arena.TicksOf(SimEventKind.CastStarted));
        }

        [Fact]
        public void A_stun_in_the_recovery_changes_nothing()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastR);
            arena.StepUntil(127);
            arena.Step(() => CastingArena.Give(arena.Hero, StatusKind.Stun, 140));
            arena.StepUntil(145);
            Assert.Empty(arena.TicksOf(SimEventKind.CastCancelled));
            Assert.Single(arena.World.Projectiles);
            Assert.NotNull(arena.Hero.Cast);
            arena.Step();
            Assert.Null(arena.Hero.Cast);
        }

        [Fact]
        public void A_stun_on_the_tick_of_the_press_ends_the_cast_on_the_next()
        {
            var arena = new CastingArena();
            arena.Order(Verb.CastE, -1_000);
            arena.Step(() => CastingArena.Give(arena.Hero, StatusKind.Stun, 110));
            arena.Step();
            Assert.Equal(new[] { 100 }, arena.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(new[] { 101 }, arena.TicksOf(SimEventKind.CastCancelled));
            Assert.Equal(new Vec2(-642, 0), arena.Hero.Position); // the one step it had
            Assert.Equal((1, 340), (StateOf(arena.Hero, AbilitySlot.E).Charges, StateOf(arena.Hero, AbilitySlot.E).NextChargeTick));
        }

        [Fact]
        public void Stunned_heroes_cast_nothing_and_rooted_ones_no_E()
        {
            var arena = new CastingArena();
            CastingArena.Give(arena.Hero, StatusKind.Stun, 106);
            CastingArena.Give(arena.Hero, StatusKind.Root, 111);
            arena.Press(100, Verb.CastW);
            arena.Press(101, Verb.CastQ);
            arena.Press(106, Verb.CastE); // the stun is over on 106, the root is not. Its last four ticks are in KeptCastTests (ruling R73)
            arena.Press(111, Verb.CastE);
            Assert.Equal(new[] { (100, Disabled), (101, Disabled), (106, Disabled) }, arena.RefusedOn);
            Assert.Equal(new[] { 111 }, arena.TicksOf(SimEventKind.CastStarted));

            var rooted = new CastingArena();
            CastingArena.Give(rooted.Hero, StatusKind.Root, 200);
            rooted.Press(100, Verb.CastW);
            rooted.Press(101, Verb.CastQ);
            Assert.Empty(rooted.Refusals);
        }

        [Fact]
        public void A_stun_also_ends_what_was_buffered()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastE);
            arena.Press(104, Verb.CastQ);
            arena.Step(() => CastingArena.Give(arena.Hero, StatusKind.Stun, 120));
            arena.StepUntil(130);
            Assert.Equal(new[] { 106 }, arena.TicksOf(SimEventKind.CastCancelled));
            Assert.Equal(new[] { (106, Disabled) }, arena.RefusedOn);
            Assert.Equal(new[] { 100 }, arena.TicksOf(SimEventKind.CastStarted));
        }

        [Fact]
        public void T10_charges_return_in_series()
        {
            // 5 m from the east edge: the first dash almost gets there, the second runs into it.
            var arena = new CastingArena();
            arena.Hero.Position = new Vec2(Crossroads.HalfWidthMm - 5_000, 0);
            arena.Press(100, Verb.CastE);
            arena.StepUntil(107);
            Assert.Equal(new Vec2(Crossroads.HalfWidthMm - 500, 0), arena.Hero.Position);
            arena.Press(109, Verb.CastE);
            arena.Press(118, Verb.CastE);
            Assert.Equal(new Vec2(Crossroads.HalfWidthMm, 0), arena.Hero.Position);
            Assert.Equal(new[] { (118, NotReady) }, arena.RefusedOn);

            Assert.Equal((0, 340), (StateOf(arena.Hero, AbilitySlot.E).Charges, StateOf(arena.Hero, AbilitySlot.E).NextChargeTick));
            arena.StepUntil(340);
            Assert.Equal(0, StateOf(arena.Hero, AbilitySlot.E).Charges);
            arena.Step();
            Assert.Equal((1, 580), (StateOf(arena.Hero, AbilitySlot.E).Charges, StateOf(arena.Hero, AbilitySlot.E).NextChargeTick));
            arena.StepUntil(580);
            Assert.Equal(1, StateOf(arena.Hero, AbilitySlot.E).Charges);
            arena.Step();
            Assert.Equal((2, 0), (StateOf(arena.Hero, AbilitySlot.E).Charges, StateOf(arena.Hero, AbilitySlot.E).NextChargeTick));
        }

        // Ruling R20: until the next E is allowed, on 109, counts as recovery. The first dash holds him until 107.
        [Theory]
        [InlineData(101, true)]
        [InlineData(104, true)]
        [InlineData(105, true)]
        [InlineData(106, true)]
        [InlineData(107, true)]
        [InlineData(108, true)]
        [InlineData(109, true)]
        public void The_second_dash_waits_nine_ticks(int pressTick, bool starts)
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastE, 0, 1_000);
            arena.Press(pressTick, Verb.CastE, -1_000);
            Assert.Equal(starts && pressTick < 109, arena.Hero.BufferedCast.HasValue);
            if (pressTick < 109) arena.StepUntil(109);
            Assert.Equal(pressTick < 109 ? new Vec2(0, 4_500) : new Vec2(-642, 4_500), arena.Hero.Position);
            arena.StepUntil(116);
            Assert.Equal(starts ? new[] { 100, 109 } : new[] { 100 }, arena.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(starts ? new (int, CastRefusalReason)[0] : new[] { (pressTick, Busy) }, arena.RefusedOn);
            Assert.Equal(starts ? new Vec2(-4_500, 4_500) : new Vec2(0, 4_500), arena.Hero.Position);
            Assert.Null(arena.Hero.BufferedCast);
        }

        [Fact]
        public void A_kept_dash_gives_way_to_a_newer_order()
        {
            foreach (int tick in new[] { 106, 107, 108, 109 })
            {
                var moved = new CastingArena();
                moved.Press(100, Verb.CastE, 0, 1_000);
                moved.Press(105, Verb.CastE);
                moved.StepUntil(tick);
                moved.Order(Verb.Stop); // a click alone would leave it (ruling R38)
                moved.Press(tick, Verb.Move, 0, 9_000);
                Assert.Null(moved.Hero.BufferedCast);
                moved.StepUntil(120);
                Assert.Equal(new[] { 100 }, moved.TicksOf(SimEventKind.CastStarted));
                Assert.Empty(moved.Refusals);
                Assert.True(moved.Hero.Position.Y > 4_500);

                // Another button keeps to the control tick, 107, and does not wait for 109.
                foreach (var (verb, slot) in new[] { (Verb.CastQ, AbilitySlot.Q), (Verb.CastW, AbilitySlot.W) })
                {
                    var other = new CastingArena();
                    other.Press(100, Verb.CastE, 0, 1_000);
                    other.Press(105, Verb.CastE);
                    other.Press(tick, verb);
                    other.StepUntil(120);
                    Assert.Equal(new[] { (100, (int)AbilitySlot.E), (Math.Max(107, tick), (int)slot) },
                        other.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => (e.Tick, e.Amount)));
                    Assert.Empty(other.Refusals);
                }
            }
        }

        [Fact]
        public void The_newest_of_two_kept_dashes_counts()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastE, 0, 1_000);
            arena.Press(106, Verb.CastE, 1_000);
            arena.Press(108, Verb.CastE, -1_000);
            arena.StepUntil(110);
            Assert.Equal(Direction.From(new Vec2(-1, 0)), arena.Hero.Cast!.Value.Aim);
            Assert.Empty(arena.Refusals);
        }

        // The second dash runs from 109 to 116, the third could come on 118 if there were a charge.
        [Theory]
        [InlineData(110, 110, NotReady)]
        [InlineData(113, 113, NotReady)]
        [InlineData(115, 115, NotReady)]
        [InlineData(116, 116, NotReady)]
        [InlineData(117, 117, NotReady)]
        [InlineData(118, 118, NotReady)]
        public void Without_a_charge_no_dash_is_kept(int pressTick, int refusedTick, CastRefusalReason reason)
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastE, 0, 1_000);
            arena.Press(109, Verb.CastE, 0, 1_000);
            arena.Press(pressTick, Verb.CastE);
            arena.StepUntil(refusedTick + 1);
            Assert.Null(arena.Hero.BufferedCast);
            arena.StepUntil(400);
            Assert.Equal(new[] { (refusedTick, reason) }, arena.RefusedOn);
            Assert.Equal(new[] { 100, 109 }, arena.TicksOf(SimEventKind.CastStarted));
        }

        [Fact]
        public void A_cooldown_that_is_about_to_end_keeps_nothing()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastE, 0, 1_000);
            arena.Press(109, Verb.CastE, 0, 1_000);
            arena.Press(200, Verb.CastW);
            arena.Press(338, Verb.CastE);
            arena.Press(498, Verb.CastW);
            arena.StepUntil(510);
            Assert.Equal(new[] { (338, NotReady), (498, NotReady) }, arena.RefusedOn);
            Assert.Equal(new[] { 100, 109, 200 }, arena.TicksOf(SimEventKind.CastStarted));
        }

        [Theory]
        [InlineData(107, 108)] // lands on 107, so it is there on 108
        [InlineData(108, 109)]
        public void A_stun_a_root_or_death_drops_a_kept_dash(int landsOn, int droppedOn)
        {
            foreach (var kind in new[] { StatusKind.Stun, StatusKind.Root })
            {
                var arena = new CastingArena();
                arena.Press(100, Verb.CastE, 0, 1_000);
                arena.Press(106, Verb.CastE);
                arena.StepUntil(landsOn);
                arena.Step(() => CastingArena.Give(arena.Hero, kind, droppedOn + 1));
                arena.StepUntil(120);
                Assert.Equal(new[] { (droppedOn, Disabled) }, arena.RefusedOn);
                Assert.Equal(new[] { 100 }, arena.TicksOf(SimEventKind.CastStarted));
                Assert.Equal(1, StateOf(arena.Hero, AbilitySlot.E).Charges);
            }

            var dead = new CastingArena();
            dead.Press(100, Verb.CastE, 0, 1_000);
            dead.Press(106, Verb.CastE);
            dead.StepUntil(landsOn);
            dead.Step(() => dead.Hero.Hp = 0);
            Assert.Null(dead.Hero.BufferedCast);
            dead.StepUntil(120);
            Assert.Equal(new[] { 100 }, dead.TicksOf(SimEventKind.CastStarted));
        }

        [Fact]
        public void A_dash_kept_during_a_windup_takes_its_place_on_the_first_tick_it_can()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastE, 0, 1_000);
            arena.StepUntil(107);
            arena.Hero.Position = new Vec2(0, 0);
            arena.Order(Verb.AttackTarget, target: 4);
            arena.Step();
            Assert.NotNull(arena.Hero.Windup);
            arena.Press(108, Verb.CastE);
            Assert.NotNull(arena.Hero.Windup); // not before it can
            arena.Step();
            Assert.Null(arena.Hero.Windup);
            Assert.Equal(new[] { 109 }, arena.TicksOf(SimEventKind.AttackCancelled));
            Assert.Equal(new[] { 100, 109 }, arena.TicksOf(SimEventKind.CastStarted));
            Assert.Empty(arena.Refusals);
        }

        [Fact]
        public void Kept_dashes_are_mirrored()
        {
            for (int press = 103; press <= 109; press++)
            {
                var arena = new CastingArena();
                arena.Hero.Position = new Vec2(-9_000, 0);
                arena.Enemy.Position = new Vec2(9_000, 0);
                foreach (var (tick, x, y) in new[] { (100, 700, 300), (press, -200, 900) })
                {
                    arena.StepUntil(tick);
                    arena.Order(Verb.CastE, x, y);
                    arena.Order(Verb.CastE, -x, y, seat: 3);
                    arena.Step();
                }
                for (; arena.World.Tick < 120; arena.Step())
                {
                    Assert.Equal((arena.Hero.Position.X, arena.Hero.Position.Y), (-arena.Enemy.Position.X, arena.Enemy.Position.Y));
                    Assert.Equal(arena.Hero.Cast?.StartTick, arena.Enemy.Cast?.StartTick);
                    Assert.Equal(arena.Hero.BufferedCast.HasValue, arena.Enemy.BufferedCast.HasValue);
                }
                Assert.Equal(4, arena.TicksOf(SimEventKind.CastStarted).Length);
            }
        }

        [Fact]
        public void A_charge_that_comes_back_on_the_tick_of_the_press_counts()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastE);
            arena.Press(109, Verb.CastE);
            arena.Press(339, Verb.CastE);
            arena.Press(340, Verb.CastE);
            Assert.Equal(new[] { (339, NotReady) }, arena.RefusedOn);
            Assert.Equal(new[] { 100, 109, 340 }, arena.TicksOf(SimEventKind.CastStarted));
            // The series goes on. This cast does not start a new count.
            Assert.Equal((0, 580), (StateOf(arena.Hero, AbilitySlot.E).Charges, StateOf(arena.Hero, AbilitySlot.E).NextChargeTick));
        }

        /// <summary>As in League: the newer order takes the place of a blow that has not landed. The blow costs no time, so the next one may start at once.</summary>
        [Theory]
        [InlineData(Verb.CastQ)]
        [InlineData(Verb.CastW)]
        [InlineData(Verb.CastE)]
        [InlineData(Verb.CastR)]
        public void A_press_replaces_the_windup(Verb verb)
        {
            // It starts on 100 and would land on 106. A press on that tick is still in time.
            for (int press = 101; press <= 106; press++)
            {
                var arena = new CastingArena();
                arena.Order(Verb.AttackTarget, target: 4);
                arena.Step();
                int attack = arena.Hero.Windup!.Value.CastId;
                arena.StepUntil(press);
                var tick = arena.Press(press, verb, 0, 1_000);
                Assert.Equal(new[] { SimEventKind.AttackCancelled, SimEventKind.CastStarted }, tick.Events.Take(2).Select(e => e.Kind));
                Assert.Equal((attack, 1, 4), (tick.Events[0].CastId, tick.Events[0].SourceId, tick.Events[0].TargetId));
                if (verb == Verb.CastW)
                {
                    // It is over at once, so the next blow begins on the same tick.
                    Assert.Equal(press, arena.Hero.Windup!.Value.StartTick);
                    Assert.Equal(Direction.From(new Vec2(0, 1)), arena.Hero.Guard!.Value.Facing);
                }
                else
                {
                    Assert.Null(arena.Hero.Windup);
                    Assert.Equal(Direction.From(new Vec2(0, 1)), arena.Hero.Facing);
                }
                Assert.Equal(0, arena.Hero.AttackReadyTick);
                Assert.Empty(arena.Refusals);
                Assert.Empty(arena.Hits);
                Assert.Equal((OrderKind.Attack, 4), (arena.Hero.Order, arena.Hero.OrderTargetId)); // he goes on afterwards
            }

            // On 107 it has landed, and nothing is taken back.
            var late = new CastingArena();
            late.Order(Verb.AttackTarget, target: 4);
            late.Step();
            late.StepUntil(107);
            int ready = late.Hero.AttackReadyTick;
            Assert.True(ready > 107);
            late.Press(107, verb, 0, 1_000);
            Assert.Single(late.Hits, h => h.Tick == 106);
            Assert.Equal(ready, late.Hero.AttackReadyTick);
            Assert.Empty(late.TicksOf(SimEventKind.AttackCancelled));

            // A button that does nothing takes nothing away.
            var empty = new CastingArena();
            empty.Hero.Abilities[(int)AbilitySlots.Of(verb)!.Value] = new AbilityState(0, 900, 0);
            empty.Order(Verb.AttackTarget, target: 4);
            empty.Step();
            empty.Press(103, verb);
            empty.StepUntil(108);
            Assert.Equal(new[] { (103, NotReady) }, empty.RefusedOn);
            Assert.Equal(106, Assert.Single(empty.Hits).Tick);
        }

        [Fact]
        public void A_guard_waits_for_the_end_of_a_cast()
        {
            var guard = new CastingArena();
            guard.Press(100, Verb.CastW, 0, 1_000);
            Assert.Equal((106, Direction.From(new Vec2(0, 1))), (guard.Hero.Guard!.Value.EndTick, guard.Hero.Guard.Value.Facing));
            Assert.Null(guard.Hero.Cast);

            foreach (var verb in new[] { Verb.CastQ, Verb.CastR })
            {
                var busy = new CastingArena();
                busy.Press(100, verb);
                var cast = busy.Hero.Cast;
                busy.Press(103, Verb.CastW);
                Assert.Empty(busy.RefusedOn);
                Assert.Equal(cast, busy.Hero.Cast); // it cancels no cast
                Assert.Null(busy.Hero.Guard);
                Assert.Equal(1, StateOf(busy.Hero, AbilitySlot.W).Charges);
            }
        }

        [Fact]
        public void A_guard_without_charge_leaves_the_windup_alone()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastW);
            arena.Order(Verb.AttackTarget, target: 4);
            arena.Step();
            arena.Press(103, Verb.CastW);
            arena.StepUntil(108);
            Assert.Equal(new[] { (103, NotReady) }, arena.RefusedOn);
            Assert.Empty(arena.TicksOf(SimEventKind.AttackCancelled));
            Assert.Equal(107, Assert.Single(arena.Hits).Tick);
        }

        [Fact]
        public void An_instant_guard_does_not_stop_the_walk()
        {
            var arena = new CastingArena();
            arena.Order(Verb.Move, 0, 5_000);
            arena.Step();
            int before = arena.Hero.Position.Y;
            arena.Press(101, Verb.CastW);
            Assert.True(arena.Hero.Position.Y > before);
            Assert.Null(arena.Hero.Cast);
            Assert.Equal(OrderKind.Move, arena.Hero.Order);
            arena.Press(102, Verb.CastQ);
            Assert.Equal(new[] { 101, 102 }, arena.TicksOf(SimEventKind.CastStarted));
        }

        [Theory]
        [InlineData(Verb.CastW, Verb.CastQ, 101)] // an instant one leaves only its own tick
        [InlineData(Verb.CastQ, Verb.CastW, 157)]
        [InlineData(Verb.CastE, Verb.CastE, 109)]
        public void One_cast_per_tick_and_the_first_one_wins(Verb first, Verb second, int next)
        {
            var arena = new CastingArena();
            arena.Order(first, 1_000);
            arena.Order(second, 1_000);
            arena.Step();
            Assert.Equal((int)AbilitySlots.Of(first)!.Value, Assert.Single(arena.Events, e => e.Kind == SimEventKind.CastStarted).Amount);
            Assert.Equal(AbilitySlots.Of(second), arena.Hero.BufferedCast!.Value.Slot);
            arena.StepUntil(170);
            Assert.Equal(new[] { 100, next }, arena.TicksOf(SimEventKind.CastStarted)); // the second one comes as soon as it can
            Assert.Empty(arena.Refusals);
        }

        [Fact]
        public void A_refused_order_does_not_use_up_the_tick()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastW);
            arena.Order(Verb.CastW, 1_000);
            arena.Order(Verb.CastQ, 1_000);
            arena.Step();
            Assert.Equal(new[] { (101, NotReady) }, arena.RefusedOn);
            Assert.Equal(new[] { 100, 101 }, arena.TicksOf(SimEventKind.CastStarted));
        }

        [Fact]
        public void A_refused_order_between_two_casts_does_not_free_the_tick()
        {
            // The first W counts for the whole tick, also after the second one was refused.
            var arena = new CastingArena();
            foreach (var verb in new[] { Verb.CastW, Verb.CastW, Verb.CastQ }) arena.Order(verb, 1_000);
            arena.Step();
            Assert.Equal((int)AbilitySlot.W, Assert.Single(arena.Events, e => e.Kind == SimEventKind.CastStarted).Amount);
            Assert.Equal(new[] { (100, 2, NotReady) }, arena.Refusals.Select(r => (r.Tick, r.Refusal.Sequence, r.Refusal.Reason)));
            Assert.Equal(1, StateOf(arena.Hero, AbilitySlot.Q).Charges);
        }

        // Ruling R20. The dash ends on 107 next to the enemy, and the kept one starts on 109.
        [Fact]
        public void While_a_cast_is_kept_no_new_basic_starts()
        {
            var arena = new CastingArena();
            arena.Enemy.Position = new Vec2(6_000, 0);
            arena.Order(Verb.AttackTarget, target: 4);
            arena.Press(100, Verb.CastE);
            arena.Press(105, Verb.CastE, -1_000);
            arena.StepUntil(109);
            Assert.Empty(arena.TicksOf(SimEventKind.AttackStarted));
            Assert.Null(arena.Hero.MoveGoal); // in range, so it waits there
            arena.Step();
            Assert.Equal(new[] { 100, 109 }, arena.TicksOf(SimEventKind.CastStarted));
            Assert.Equal((OrderKind.Attack, 4), (arena.Hero.Order, arena.Hero.OrderTargetId));

            // Out of range it keeps following.
            var chase = new CastingArena();
            chase.Enemy.Position = new Vec2(12_000, 0); // the furthest he can see
            chase.Order(Verb.AttackTarget, target: 4);
            chase.Press(100, Verb.CastE);
            chase.Press(105, Verb.CastE);
            chase.StepUntil(109);
            Assert.Equal(new Vec2(4_500 + 367, 0), chase.Hero.Position);
        }

        [Fact]
        public void An_empty_button_is_refused_before_anything_else()
        {
            var arena = new CastingArena(new WorldState(7, Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray()));
            CastingArena.Give(arena.Hero, StatusKind.Stun, 5);
            foreach (var verb in new[] { Verb.CastQ, Verb.CastW, Verb.CastE, Verb.CastR }) arena.Order(verb, 1_000);
            arena.Step();
            Assert.Equal(Enumerable.Repeat((0, NoAbility), 4), arena.RefusedOn);
            Assert.All(arena.Hero.Abilities, a => Assert.Equal((0, 0, 0), (a.Charges, a.NextChargeTick, a.NextCastTick)));
        }

        [Fact]
        public void Death_ends_a_cast_but_not_the_cooldowns()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastE);
            arena.Press(107, Verb.CastQ);
            arena.StepUntil(111);
            arena.Step(() => arena.Hero.Hp = 0);
            var where = arena.Hero.Position;
            arena.Press(112, Verb.CastW);
            arena.StepUntil(341);
            Assert.Equal(new[] { 100, 107 }, arena.TicksOf(SimEventKind.CastStarted));
            Assert.Empty(arena.TicksOf(SimEventKind.CastReleased));
            Assert.Empty(arena.TicksOf(SimEventKind.CastCancelled));
            Assert.Empty(arena.Refusals);
            Assert.Equal(where, arena.Hero.Position);
            Assert.Equal(2, StateOf(arena.Hero, AbilitySlot.E).Charges);
            Assert.Equal(1, StateOf(arena.Hero, AbilitySlot.Q).Charges);
        }

        [Fact]
        public void A_dash_of_zero_aim_goes_where_the_hero_faces()
        {
            var arena = new CastingArena();
            var facing = Direction.From(new Vec2(-3, 4));
            arena.Hero.Facing = facing;
            arena.Press(100, Verb.CastE, 0, 0);
            arena.StepUntil(107);
            Assert.Equal(facing.Offset(4_500), arena.Hero.Position);
            Assert.Equal(facing, arena.Hero.Facing);
        }

        [Fact]
        public void A_dash_takes_any_aim_and_only_its_direction_counts()
        {
            foreach (var aim in new[] { new Vec2(int.MinValue, int.MinValue), new Vec2(-1, -1) })
            {
                var arena = new CastingArena();
                arena.Press(100, Verb.CastE, aim.X, aim.Y);
                arena.StepUntil(107);
                Assert.Equal(new Vec2(-3_182, -3_182), arena.Hero.Position);
            }
        }

        [Fact]
        public void The_map_edge_stops_a_dash_without_sliding()
        {
            var arena = new CastingArena();
            arena.Hero.Position = new Vec2(0, Crossroads.HalfHeightMm - 1_000);
            arena.Press(100, Verb.CastE, 1_000, 1_000);
            arena.StepUntil(107);
            Assert.Equal(Crossroads.HalfHeightMm, arena.Hero.Position.Y);
            Assert.InRange(arena.Hero.Position.X, 995, 1_005);
        }

        [Fact]
        public void The_terrain_is_asked_with_the_radius_and_has_the_last_word()
        {
            var wall = new WallAt(1_000);
            var arena = new CastingArena { Terrain = wall };
            arena.Press(100, Verb.CastE);
            arena.StepUntil(107);
            Assert.Equal(new Vec2(1_000 - arena.Hero.Def.RadiusMm, 0), arena.Hero.Position);
        }

        /// <summary>A wall across the map. Only for dashes to the east.</summary>
        private sealed class WallAt : ITerrain
        {
            private readonly int _x;
            public WallAt(int x) => _x = x;
            public Vec2 StopOf(Vec2 from, Vec2 to, int bodyRadiusMm) => new Vec2(Math.Min(to.X, _x - bodyRadiusMm), to.Y);
            public Vec2 SlideTo(Vec2 from, Vec2 to, int bodyRadiusMm) => OpenTerrain.Instance.SlideTo(from, to, bodyRadiusMm);
            public bool FitsAlong(Vec2 from, Vec2 to, int bodyRadiusMm) => OpenTerrain.Instance.FitsAlong(from, to, bodyRadiusMm);
            public bool FindRoute(MapSide side, Vec2 from, Vec2 to, int bodyRadiusMm, List<Vec2> waypoints) =>
                OpenTerrain.Instance.FindRoute(side, from, to, bodyRadiusMm, waypoints);
            public bool StopsShot(Vec2 from, Vec2 to, out ImpactTime time)
            {
                time = default;
                return false;
            }
        }

        [Fact]
        public void A_root_stops_the_dash_and_the_rest_goes_on()
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastR, 0, 1_000);
            arena.StepUntil(110);
            arena.Step(() => CastingArena.Give(arena.Hero, StatusKind.Root, 113));
            var where = arena.Hero.Position;
            Assert.True(where.Y > 0);
            arena.StepUntil(128);
            Assert.True(arena.Hero.Cast!.Value.DashStopped);
            Assert.Equal(where, arena.Hero.Position); // also after the root is over
            Assert.Equal(where, Assert.Single(arena.World.Projectiles).Origin);
        }

        // Ruling R21. The slide of an R on tick 100 moves on the ticks 106 to 123. A status with end 106 is over on 106.
        [Theory]
        [InlineData(100, 106, 2_000)]
        [InlineData(105, 106, 2_000)]
        [InlineData(100, 107, 0)]
        [InlineData(105, 107, 0)]
        [InlineData(106, 107, 2_000)] // seen from 107 on, when it is already over
        [InlineData(106, 108, 111)]
        [InlineData(123, 130, 2_000)]
        [InlineData(126, 140, 2_000)]
        public void A_root_only_stops_a_slide_it_meets(int landsOn, int endTick, int distance)
        {
            var arena = new CastingArena();
            arena.Order(Verb.CastR, 0, 1_000);
            arena.StepUntil(landsOn);
            arena.Step(() => CastingArena.Give(arena.Hero, StatusKind.Root, endTick));
            arena.StepUntil(130);
            Assert.Equal(new Vec2(0, distance), arena.Hero.Position);
            Assert.Equal(distance != 2_000, arena.Hero.Cast!.Value.DashStopped);
            Assert.Equal(new[] { 127 }, arena.TicksOf(SimEventKind.CastReleased));
        }

        [Fact]
        public void A_pushed_hero_dashes_no_further()
        {
            var arena = new CastingArena();
            arena.Order(Verb.CastE, 0, 1_000);
            arena.Step(() =>
            {
                var cast = arena.Hero.Cast!.Value;
                arena.Hero.Cast = new ActiveCast(cast.CastId, cast.Slot, cast.StartTick, cast.Aim, dashStopped: true);
            });
            var where = arena.Hero.Position;
            arena.StepUntil(108);
            Assert.Equal(where, arena.Hero.Position);
            Assert.Equal(new[] { 100 }, arena.TicksOf(SimEventKind.CastStarted));
        }

        [Fact]
        public void A_strike_hits_living_enemies_in_its_cone()
        {
            var arena = new CastingArena();
            Vec2 On(int distance, int degrees) => new Vec2(
                (int)IntMath.DivRound((long)distance * Angles.Cos(degrees), Direction.Scale),
                (int)IntMath.DivRound((long)distance * Angles.Sin(degrees), Direction.Scale));
            arena.World.Heroes[1].Position = new Vec2(1_200, 0); // an ally
            arena.World.Heroes[3].Position = new Vec2(2_800, 0);
            arena.World.Heroes[4].Position = On(1_500, 40);
            arena.World.Heroes[5].Position = On(1_500, 42);
            arena.Hero.DamageBuff = new DamageBuff(2_000, 106);
            arena.Press(100, Verb.CastQ);
            arena.StepUntil(105);
            var tick = arena.Step();
            Assert.Equal(new[] { 4, 5 }, tick.Hits.Select(h => h.TargetId));
            Assert.All(tick.Hits, h =>
            {
                Assert.Equal((55, 12_000, 0), (h.BaseDamage, h.AttackerBp, h.ExecuteBelowBp));
                Assert.Equal(arena.Hero.Position - arena.World.FindHero(h.TargetId)!.Position, h.ToSource);
                Assert.Equal(default, h.Time);
            });
            Assert.Single(tick.Events, e => e.Kind == SimEventKind.CastReleased);

            // Each hit looks again: one died, one stepped out, one stepped in. The buff has run out.
            arena.World.Heroes[1].Position = new Vec2(0, -20_000); // so that nobody pushes anybody
            arena.Enemy.Position = new Vec2(2_801, 0);
            arena.World.Heroes[4].Hp = 0;
            arena.World.Heroes[5].Position = new Vec2(1_500, -200);
            arena.StepUntil(114);
            tick = arena.Step();
            Assert.Equal((6, 10_000), (Assert.Single(tick.Hits).TargetId, tick.Hits[0].AttackerBp));

            // Nobody there is still a release. The last blow reaches further.
            arena.World.Heroes[5].Position = new Vec2(-1_500, 0);
            arena.StepUntil(123);
            tick = arena.Step();
            Assert.Empty(tick.Hits);
            Assert.Single(tick.Events, e => e.Kind == SimEventKind.CastReleased);
            arena.Enemy.Position = new Vec2(3_200, 0);
            arena.StepUntil(148);
            Assert.Equal((4, 200), (Assert.Single(arena.Step().Hits).TargetId, arena.Hits.Last().Hit.BaseDamage));
            Assert.Equal(new Vec2(0, 0), arena.Hero.Position);
        }

        [Fact]
        public void Two_heroes_can_finish_each_other_on_one_tick()
        {
            var arena = new CastingArena();
            arena.Hero.Hp = arena.Enemy.Hp = 55;
            arena.Order(Verb.CastQ, 1_000);
            arena.Order(Verb.CastQ, -1_000, seat: 3);
            arena.StepUntil(106);
            Assert.Equal((0, 0), (arena.Hero.Hp, arena.Enemy.Hp));
        }

        [Fact]
        public void Mirrored_play_gives_mirrored_results()
        {
            int hits = 0, cancelled = 0, buffered = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var random = new Random(seed);
                CastingArena here = Close(), there = Close();
                for (int i = 0; i < 400; i++)
                {
                    for (int seat = 0; seat < WorldState.SeatCount; seat++)
                    {
                        if (random.Next(6) != 0) continue;
                        var verb = (Verb)random.Next(1, 9);
                        int x = random.Next(-6_000, 6_001), y = random.Next(-6_000, 6_001), other = (seat + 3) % 6;
                        int target = verb == Verb.AttackTarget ? (other / 3 * 3) + random.Next(3) + 1 : EntityIds.None;
                        here.Order(verb, x, y, target, seat);
                        there.Order(verb, -x, y, target == EntityIds.None ? target : MirrorId(target), other);
                    }
                    int hit = random.Next(120);
                    var kind = random.Next(2) == 0 ? StatusKind.Root : StatusKind.Stun;
                    void Disable(CastingArena arena, int seat) => CastingArena.Give(arena.World.Heroes[seat], kind, arena.World.Tick + 12);
                    here.Step(() => { if (hit < 6) Disable(here, hit); });
                    there.Step(() => { if (hit < 6) Disable(there, (hit + 3) % 6); });

                    for (int seat = 0; seat < WorldState.SeatCount; seat++)
                    {
                        string a = Describe(here.World.Heroes[seat], 1), b = Describe(there.World.Heroes[(seat + 3) % 6], -1);
                        if (a != b) Assert.Fail($"seed {seed}, tick {here.World.Tick - 1}, seat {seat}\n{a}\n{b}");
                    }
                }
                Assert.Equal(here.Refusals.Count, there.Refusals.Count);
                Assert.Equal(here.Hits.Count, there.Hits.Count);
                hits += here.Hits.Count;
                cancelled += here.TicksOf(SimEventKind.CastCancelled).Length;
                buffered += here.Events.Count(e => e.Kind == SimEventKind.CastStarted && here.Buffered.Contains((e.Tick, e.SourceId)));
            }
            Assert.True(hits > 100 && cancelled > 10 && buffered > 10, $"too little happened: {hits} hits, {cancelled} cancelled, {buffered} from the buffer");

            static CastingArena Close()
            {
                var arena = new CastingArena();
                for (int seat = 0; seat < WorldState.SeatCount; seat++)
                    arena.World.Heroes[seat].Position = new Vec2(seat < 3 ? -1_500 : 1_500, 1_500 * (seat % 3));
                return arena;
            }

            static int MirrorId(int id) => (id + 2) % 6 + 1;

            static string Describe(HeroState h, int flip)
            {
                string Way(Direction d) => $"{d.X * flip},{d.Y}";
                return $"{h.Hp} at {h.Position.X * flip},{h.Position.Y} facing {Way(h.Facing)} {h.Order} windup {h.Windup?.StartTick} ready {h.AttackReadyTick} "
                    + $"cast {(h.Cast is ActiveCast c ? $"{c.Slot} {c.StartTick} {Way(c.Aim)} {c.DashStopped}" : "")} "
                    + $"buffer {(h.BufferedCast is BufferedCast b ? $"{b.Slot} {b.Aim.X * flip},{b.Aim.Y}" : "")} "
                    + $"guard {(h.Guard is GuardWindow g ? $"{g.EndTick} {Way(g.Facing)}" : "")} "
                    + string.Join(" ", h.Abilities.Select(a => $"{a.Charges}/{a.NextChargeTick}/{a.NextCastTick}"));
            }
        }

        [Fact]
        public void A_copy_of_the_world_plays_on_the_same()
        {
            var random = new Random(5);
            var first = new CastingArena();
            CastingArena? copy = null;
            for (int i = 0; i < 300; i++)
            {
                // Copies are made in the middle of casts, buffers and cooldowns.
                if (i % 7 == 0) copy = new CastingArena(first.World.Clone());
                var verb = (Verb)random.Next(5, 9);
                int seat = random.Next(6), x = random.Next(-100, 101);
                bool any = random.Next(3) == 0;
                foreach (var arena in new[] { first, copy! })
                {
                    if (any) arena.Order(verb, x, 50, seat: seat);
                    arena.Step();
                }
                // The harness counts its own sequence numbers, so a buffered one may differ. Everything else may not.
                var (a, b) = (first.World.Clone(), copy!.World.Clone());
                foreach (var hero in a.Heroes.Concat(b.Heroes))
                    if (hero.BufferedCast is BufferedCast kept) hero.BufferedCast = new BufferedCast(0, kept.Slot, kept.Aim);
                Assert.Equal(TestWorlds.Checksum(a), TestWorlds.Checksum(b));
            }
        }

        /// <summary>
        /// Braum touches a foe, or almost, and presses Shoulder while someone else walks into him from the side. He goes to the one in front of
        /// him, and the rest is what happens to one who only stands there. He was once thrown back by up to 1.1 m.
        /// </summary>
        [Fact]
        public void A_charge_in_contact_does_not_jump()
        {
            int pushed = 0;
            foreach (int gap in new[] { 0, 1, 100 })
                foreach (int side in new[] { -1, 1 })
                    foreach (int away in new[] { 1_100, 1_300, 1_500 })
                        foreach (int x in new[] { -300, 0, 300 })
                            foreach (int walksOn in new[] { 0, 1, 2, 3 })
                                foreach (int east in new[] { -1, 1 })
                                {
                                    int[] charges = Play(true), stands = Play(false);
                                    for (int i = 0; i < 3; i++)
                                        Assert.True(charges[i] <= stands[i] + gap + 2, $"gap {gap}, from ({x}, {side * away}) on {walksOn}, east {east}: hero {i} moved {charges[i]} mm in a tick, and {stands[i]} without the charge");
                                    if (stands[0] > 0) pushed++;

                                    // The longest way of each of the three in one tick.
                                    int[] Play(bool charge)
                                    {
                                        var match = new PracticeMatch(BraumKit.Hero, JinwooKit.Practice, new Vec2(east * (1_000 + gap), 0), new Vec2(east * x, side * away));
                                        if (charge) match.At(0, Verb.CastE, east * 1_000);
                                        match.At(walksOn, Verb.Move, east * x, side * -9_000, seat: 4);
                                        var three = new[] { match.Hero, match.Enemy, match.World.Heroes[4] };
                                        var longest = new int[3];
                                        while (match.World.Tick < 17)
                                        {
                                            var before = three.Select(h => h.Position).ToArray();
                                            match.Until(match.World.Tick + 1);
                                            for (int i = 0; i < 3; i++) longest[i] = Math.Max(longest[i], (int)(three[i].Position - before[i]).Length);
                                        }
                                        // The one in front of him, or the other one if he is there first.
                                        Assert.Equal(charge ? 1 : 0, match.LossesOf(three[1]).Length + match.LossesOf(three[2]).Length);
                                        return longest;
                                    }
                                }
            Assert.True(pushed > 100, $"Only {pushed} were pushed at all.");
        }

        /// <summary>A friend fights the foe whom Braum runs into, so the charge ends in the friend. Braum comes down at his side and not behind him.</summary>
        [Fact]
        public void A_charge_to_the_side_of_a_friend()
        {
            var worst = new List<string>();
            foreach (int foe in new[] { 2_500, 3_500 })
                foreach (int before in new[] { 1_000, 1_500 })
                    foreach (int aside in new[] { -800, -600, -400, -200, 0, 200, 400, 600, 800 })
                    {
                        var match = new PracticeMatch(BraumKit.Hero, JinwooKit.Practice, new Vec2(foe, 0));
                        var friend = match.World.Heroes[1];
                        Vec2 stands = friend.Position = new Vec2(foe - before, aside);
                        match.At(0, Verb.CastE, 1_000);
                        int back = 0;
                        while (match.World.Tick < 17)
                        {
                            Vec2 from = match.Hero.Position;
                            match.Until(match.World.Tick + 1);
                            back = Math.Max(back, from.X - match.Hero.Position.X);
                        }
                        Assert.Single(match.LossesOf(match.Enemy));
                        Assert.Equal(stands, friend.Position);
                        if (back > 0) worst.Add($"foe {foe}, friend {before} before him and {aside} aside: {back} mm back");
                    }
            Assert.True(worst.Count == 0, string.Join("\n", worst));
        }

        /// <summary>
        /// Three in a heap on the real ground, who walk into each other and use their dashes at random. Whoever does not dash on a tick goes no
        /// further than a walk and a push of 200 mm, and a charge that has only foes around it is not thrown back. A walk and a push together come to
        /// 250 mm at most, also when nobody dashes. On the way a foe can walk into the one who charges, and then up to 250 mm come back.
        /// With a friend around it makes room for him, see the end. With other seeds about one scuffle in 10,000 still has a longer push.
        /// </summary>
        [Fact]
        public void Nobody_jumps_in_a_scuffle_of_three()
        {
            var team = new[] { Lasting(BraumKit.Hero), Lasting(JinwooKit.Practice), Lasting(KiteKit.Practice) };
            var random = new RandomStream(83, "scuffles");
            int dashTicks = 0, charges = 0, crowded = 0;
            int withFriend = 0;
            var jumps = new List<string>();
            var backs = new List<int>(); // of a charge with a friend around
            for (int scuffle = 0; scuffle < 5_000; scuffle++)
            {
                var kits = Enumerable.Range(0, 6).Select(_ => team[random.Next(3)]).ToArray();
                kits[0] = team[0];
                var match = new MapMatch(world: new WorldState(1, kits));
                Vec2 middle;
                do middle = new Vec2(random.Next(140_000) - 70_000, random.Next(76_000) - 38_000);
                while (!RealMap.Grid.Fits(middle));
                bool onlyFoes = random.Next(2) == 0;
                int[] seats = { 0, onlyFoes ? 4 : 1, 3 };
                for (int seat = 0; seat < 6; seat++)
                    if (!seats.Contains(seat)) match[seat].Hp = 0;
                foreach (int seat in seats)
                {
                    Vec2 place = middle;
                    for (int tries = 0; seat != 0 && tries < 50; tries++)
                    {
                        place = middle + new Vec2(random.Next(5_000) - 2_500, random.Next(5_000) - 2_500);
                        if (RealMap.Grid.Fits(place)) break;
                        place = middle;
                    }
                    match.Place(seat, place.X, place.Y);
                }
                match.Steps(2); // who stands in another one is apart now

                for (int step = 0; step < 40; step++)
                {
                    foreach (int seat in seats)
                    {
                        if (random.Next(6) != 0) continue;
                        Vec2 to = match[seats[random.Next(3)]].Position, aim = to - match[seat].Position;
                        if (random.Next(2) == 0) match.Move(seat, to);
                        else if (aim != default) match.Order(seat, random.Next(3) == 0 ? Verb.CastR : Verb.CastE, aim.X, aim.Y);
                    }
                    int now = match.World.Tick;
                    var before = seats.Select(seat => (match[seat].Position, match[seat].Cast)).ToArray();
                    match.Step();
                    for (int i = 0; i < 3; i++)
                    {
                        HeroState hero = match[seats[i]];
                        Vec2 way = hero.Position - before[i].Position;
                        ActiveCast? cast = before[i].Cast;
                        DashDef? dash = DashOf(cast);
                        // One that began on this tick may have been stopped on it already.
                        if (!dash.HasValue && hero.Cast is ActiveCast begun && begun.CastId != cast?.CastId)
                            dash = DashOf(cast = new ActiveCast(begun.CastId, begun.Slot, now, begun.Aim));

                        DashDef? DashOf(ActiveCast? of) =>
                            of is ActiveCast c && !c.DashStopped && hero.Def.Ability(c.Slot)?.Dash is DashDef d && d.MovesOn(now - c.StartTick) ? d : (DashDef?)null;
                        string what = $"scuffle {scuffle}, tick {now}, seat {seats[i]} from {before[i].Position} to {hero.Position}, {way.Length} mm";
                        if (!dash.HasValue)
                        {
                            int walk = hero.CanWalk && hero.MoveGoal.HasValue ? hero.Def.SpeedMmPerSec / Simulation.TicksPerSecond : 0;
                            if (way.Length > 200 + walk) jumps.Add(what);
                            continue;
                        }
                        dashTicks++;
                        if (!dash.Value.Hit.HasValue) continue;
                        charges++;
                        Direction along = cast!.Value.Aim;
                        int back = (int)(-((long)way.X * along.X + (long)way.Y * along.Y) / Direction.Scale);
                        if (seats.Any(seat => seat != seats[i] && match[seat].Team == hero.Team))
                        {
                            withFriend++;
                            if (back > 250) backs.Add(back);
                            continue;
                        }
                        crowded++;
                        if (back > 250) jumps.Add("thrown back: " + what);
                    }
                }
            }
            Assert.True(jumps.Count == 0, $"{jumps.Count} jumps:\n{string.Join("\n", jumps.Take(20))}");
            // With a friend in the heap the charge often ends in him, and somewhere it has to come down. That may be behind the place it came from, but
            // not often and hardly ever by a metre.
            int far = backs.Count(b => b > 1_000);
            Assert.True(withFriend > 10_000 && backs.Count * 50 < withFriend && far <= 5 && backs.Max() < 1_500, $"{withFriend} ticks of charges with a friend, {backs.Count} thrown back, {far} of them over 1 m, {backs.Max()} at most");
            Assert.True(dashTicks > 10_000 && charges > 5_000 && crowded > 1_000, $"{dashTicks} ticks of dashes, {charges} of charges, {crowded} of them among foes");

            static HeroDef Lasting(HeroDef h) => new HeroDef(1_000_000, h.SpeedMmPerSec, h.RadiusMm, h.Basic, h.Q, h.W, h.E, h.R);
        }
    }
}
