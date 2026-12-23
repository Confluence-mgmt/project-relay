using Relay.Sim;

namespace Relay.Sim.Tests.Casting
{
    /// <summary>
    /// What happens to a cast that waits in the buffer (ruling R38). Q is pressed on tick 100 and gives control back on 157, so a
    /// cast pressed before that waits for it.
    /// </summary>
    public class KeptCastTests
    {
        private static readonly Verb[] Clicks = { Verb.Move, Verb.AttackTarget };

        private static CastingArena Waiting(Verb kept = Verb.CastE, int press = 153)
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastQ);
            arena.Press(press, kept, 0, 1_000);
            Assert.NotNull(arena.Hero.BufferedCast);
            return arena;
        }

        private static void Click(CastingArena arena, Verb verb) =>
            arena.Order(verb, verb == Verb.Move ? -9_000 : 0, 0, verb == Verb.AttackTarget ? 4 : EntityIds.None);

        [Fact]
        public void A_click_keeps_the_waiting_cast()
        {
            // Also on the same tick as the press, on several ticks, and on the very tick on which it starts.
            foreach (var verb in Clicks)
            foreach (var kept in new[] { Verb.CastW, Verb.CastE, Verb.CastR })
            foreach (var clicks in new[] { new[] { 153 }, new[] { 154 }, new[] { 157 }, new[] { 153, 154, 155, 156, 157 } })
            {
                var arena = new CastingArena();
                arena.Press(100, Verb.CastQ);
                arena.StepUntil(153);
                arena.Order(kept, 0, 1_000);
                for (int tick = 153; tick <= 157; tick++)
                {
                    if (clicks.Contains(tick)) Click(arena, verb);
                    arena.Step();
                }
                Assert.Equal(new[] { (100, 0), (157, (int)AbilitySlots.Of(kept)!.Value) },
                    arena.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => (e.Tick, e.Amount)));
                Assert.Empty(arena.Refusals);
                Assert.DoesNotContain(arena.TicksOf(SimEventKind.AttackStarted), t => t < 157);
                Assert.Null(arena.Hero.BufferedCast);
                if (kept != Verb.CastW) Assert.Equal(Direction.From(new Vec2(0, 1)), arena.Hero.Cast!.Value.Aim); // as it was pressed
                Assert.Equal(verb == Verb.Move ? OrderKind.Move : OrderKind.Attack, arena.Hero.Order);
            }
        }

        [Fact]
        public void The_click_counts_too()
        {
            // He walks west from the click on, dashes north, and walks on.
            var arena = Waiting();
            arena.Press(154, Verb.Move, -9_000, 0);
            arena.StepUntil(157);
            Assert.Equal(new Vec2(-550, 0), arena.Hero.Position);
            arena.StepUntil(164);
            Assert.Equal(new Vec2(-550, 4_500), arena.Hero.Position);
            arena.Step();
            Assert.True(arena.Hero.Position.X < -550);

            // The same between two dashes, where nothing holds him from 107 to 109.
            var dash = new CastingArena();
            dash.Press(100, Verb.CastE, 0, 1_000);
            dash.Press(105, Verb.CastE, 1_000);
            dash.Press(106, Verb.Move, -9_000, 4_500);
            dash.StepUntil(109);
            Assert.Equal(new Vec2(-367, 4_500), dash.Hero.Position);
            dash.StepUntil(116);
            Assert.Equal(new[] { 100, 109 }, dash.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(new Vec2(4_133, 4_500), dash.Hero.Position);
        }

        // The stun is over on 110. A press in its last four ticks comes out on 110, as it would after his own recovery (ruling R73).
        [Theory]
        [InlineData(105, false)]
        [InlineData(106, true)]
        [InlineData(109, true)]
        [InlineData(110, true)]
        public void Kept_through_a_stun(int press, bool starts)
        {
            foreach (var (kind, verb) in new[] { (StatusKind.Stun, Verb.CastQ), (StatusKind.Stun, Verb.CastW), (StatusKind.Stun, Verb.CastE), (StatusKind.Root, Verb.CastE) })
            {
                var arena = new CastingArena();
                CastingArena.Give(arena.Hero, kind, 110);
                arena.Press(press, verb, 0, 1_000);
                Click(arena, Verb.AttackTarget); // a click does not eat it here either, and no basic comes before it
                arena.StepUntil(120);
                Assert.Equal(starts ? new[] { 110 } : new int[0], arena.TicksOf(SimEventKind.CastStarted));
                Assert.Equal(starts ? new (int, CastRefusalReason)[0] : new[] { (press, CastRefusalReason.Disabled) }, arena.RefusedOn);
                Assert.Null(arena.Hero.BufferedCast);
                if (starts && kind == StatusKind.Stun) Assert.DoesNotContain(arena.TicksOf(SimEventKind.AttackStarted), t => t < 110);
            }
        }

        [Fact]
        public void The_checksum_knows_what_a_kept_cast_waits_for()
        {
            ulong Of(int until)
            {
                var world = World.TestWorlds.New();
                world.Heroes[0].BufferedCast = new BufferedCast(1, AbilitySlot.Q, default, until);
                return World.TestWorlds.Checksum(world);
            }
            Assert.NotEqual(Of(0), Of(110));
        }

        [Fact]
        public void What_clears_one_kept_through_a_stun()
        {
            CastingArena Stunned(int again = 0, StatusKind kind = StatusKind.Stun)
            {
                var arena = new CastingArena();
                CastingArena.Give(arena.Hero, StatusKind.Stun, 110);
                arena.Press(107, Verb.CastE, 0, 1_000);
                Assert.Equal(110, arena.Hero.BufferedCast!.Value.DisabledUntil);
                if (again > 0) arena.Step(() => CastingArena.Give(arena.Hero, kind, again));
                return arena;
            }

            // Another stun that holds him longer, by however little. One that is over sooner changes nothing.
            foreach (var kind in new[] { StatusKind.Stun, StatusKind.Root })
            {
                foreach (int end in new[] { 111, 130 })
                {
                    var arena = Stunned(end, kind);
                    arena.StepUntil(140);
                    Assert.Equal(new[] { (109, CastRefusalReason.Disabled) }, arena.RefusedOn);
                    Assert.Empty(arena.TicksOf(SimEventKind.CastStarted));
                }
                var same = Stunned(110, kind);
                same.StepUntil(140);
                Assert.Equal(new[] { 110 }, same.TicksOf(SimEventKind.CastStarted));
            }

            // Stop, and another button.
            var stopped = Stunned();
            stopped.Press(108, Verb.Stop);
            stopped.StepUntil(140);
            Assert.Empty(stopped.TicksOf(SimEventKind.CastStarted));
            var other = Stunned();
            other.Press(109, Verb.CastQ);
            other.StepUntil(140);
            Assert.Equal(new[] { (110, (int)AbilitySlot.Q) }, other.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => (e.Tick, e.Amount)));

            // Without a charge there is nothing to keep, and the player hears of it at once.
            var empty = new CastingArena();
            empty.Press(100, Verb.CastW);
            CastingArena.Give(empty.Hero, StatusKind.Stun, 110);
            empty.Press(108, Verb.CastW);
            Assert.Equal(new[] { (108, CastRefusalReason.NotReady) }, empty.RefusedOn);

            // Stunned in the recovery of Q, which lasts longer than the stun: that is what he waits for.
            var recovers = new CastingArena();
            recovers.Press(100, Verb.CastQ);
            recovers.StepUntil(149);
            CastingArena.Give(recovers.Hero, StatusKind.Stun, 154);
            recovers.Press(151, Verb.CastE);
            recovers.Press(153, Verb.CastE);
            recovers.StepUntil(170);
            Assert.Empty(recovers.RefusedOn);
            Assert.Equal(new[] { 100, 157 }, recovers.TicksOf(SimEventKind.CastStarted));
        }

        [Fact]
        public void What_clears_it()
        {
            // Another cast takes its place.
            var other = Waiting(Verb.CastR);
            Click(other, Verb.Move);
            other.Press(155, Verb.CastE, -1_000);
            Assert.Equal(AbilitySlot.E, other.Hero.BufferedCast!.Value.Slot);
            other.StepUntil(158);
            Assert.Equal(new[] { (100, 0), (157, 2) }, other.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => (e.Tick, e.Amount)));
            Assert.Empty(other.Refusals);

            // Stop and hold, also on the tick on which it would start, and a click after them does not bring it back.
            foreach (var verb in new[] { Verb.Stop, Verb.Hold })
            foreach (int tick in new[] { 153, 155, 157 })
            {
                var arena = new CastingArena();
                arena.Press(100, Verb.CastQ);
                arena.StepUntil(153);
                arena.Order(Verb.CastE, 0, 1_000);
                arena.StepUntil(tick);
                arena.Order(verb);
                Click(arena, Verb.Move);
                arena.StepUntil(170);
                Assert.Equal(new[] { 100 }, arena.TicksOf(SimEventKind.CastStarted));
                Assert.Empty(arena.Refusals);
            }

            // A stun, even one that is over before the cast could start. It is refused by its own number, so the player hears of it.
            foreach (int end in new[] { 156, 170 })
            {
                var arena = Waiting();
                arena.Step(() => CastingArena.Give(arena.Hero, StatusKind.Stun, end));
                arena.StepUntil(180);
                Assert.Equal(new[] { 100 }, arena.TicksOf(SimEventKind.CastStarted));
                var (tick, refusal) = Assert.Single(arena.Refusals);
                Assert.Equal((155, 2, CastRefusalReason.Disabled), (tick, refusal.Sequence, refusal.Reason));
                Assert.Empty(arena.TicksOf(SimEventKind.CastCancelled)); // Q itself was past its last hit
            }

            var dead = Waiting();
            dead.Step(() => dead.Hero.Hp = 0);
            Assert.Null(dead.Hero.BufferedCast);
            dead.StepUntil(170);
            Assert.Equal(new[] { 100 }, dead.TicksOf(SimEventKind.CastStarted));
        }

        /// <summary>Between two charges, with no cast running: four ticks early waits, five is refused at once (ruling R20).</summary>
        [Theory]
        [InlineData(105, false)]
        [InlineData(106, true)]
        public void Between_two_charges_only_the_last_four_ticks_count(int press, bool starts)
        {
            var arena = new CastingArena();
            arena.Hero.Abilities[(int)AbilitySlot.E] = new AbilityState(1, 0, 110);
            arena.Press(press, Verb.CastE, 1_000);
            arena.StepUntil(130);
            Assert.Equal(starts ? new[] { 110 } : new int[0], arena.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(starts ? new (int, CastRefusalReason)[0] : new[] { (press, CastRefusalReason.NotReady) }, arena.RefusedOn);
            // The client and the sign on the button ask the same question before the server has answered.
            Assert.Equal(starts ? (CastRefusalReason?)null : CastRefusalReason.NotReady, KeptCasts.WhyNot(press, 0, 0, new AbilityState(1, 0, 110)));
        }

        /// <summary>
        /// E waits in Q. A root that ends before Q does not matter, but a new stun takes the press away, also one that ends before the root: what counts is
        /// what he was in when he pressed, not what came later (ruling R73).
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_stun_after_a_root_takes_it_away(bool isStunned)
        {
            var arena = new CastingArena();
            arena.Press(100, Verb.CastQ);
            arena.Press(110, Verb.CastE, 0, 1_000);
            arena.StepUntil(150);
            arena.Step(() => CastingArena.Give(arena.Hero, StatusKind.Root, 156));
            arena.StepUntil(152);
            if (isStunned) arena.Step(() => CastingArena.Give(arena.Hero, StatusKind.Stun, 155));
            arena.StepUntil(180);
            Assert.Equal(isStunned ? new[] { 100 } : new[] { 100, 157 }, arena.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(isStunned ? new[] { (153, CastRefusalReason.Disabled) } : new (int, CastRefusalReason)[0], arena.RefusedOn);
        }
    }
}
