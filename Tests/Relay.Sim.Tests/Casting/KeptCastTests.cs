using Relay.Sim;

namespace Relay.Sim.Tests.Casting
{
    /// <summary>
    /// What happens to a cast that waits in the buffer (ruling R38). Q is pressed on tick 100 and gives control back on 157, so a
    /// cast pressed on 153 to 156 waits for it.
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
    }
}
