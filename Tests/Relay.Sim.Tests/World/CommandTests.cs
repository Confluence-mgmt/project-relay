using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    public class CommandTests
    {
        // MUST-HOLD 3: a client says what it wants, never what happened. Adding a field here is a decision, not a detail.
        [Fact]
        public void No_outcome_fields()
        {
            Assert.Equal(
                new[] { "AimXMm", "AimYMm", "ClientTick", "Seat", "Sequence", "TargetId", "Verb" },
                typeof(Command).GetProperties().Select(p => p.Name).Order());
            Assert.Empty(typeof(Command).GetFields());
            Assert.Equal(
                new[] { Verb.Move, Verb.AttackTarget, Verb.Stop, Verb.Hold, Verb.CastQ, Verb.CastW, Verb.CastE, Verb.CastR, Verb.Recall, Verb.Claim, Verb.LetGo, Verb.PingLane,
                    Verb.Buy, Verb.Sell, Verb.UndoTrade, Verb.BuyNext, Verb.AttackMove, Verb.HitBack },
                Enum.GetValues<Verb>());
        }

        [Fact]
        public void Values_land_in_their_own_field()
        {
            var command = new Command(2, 45, 99, Verb.AttackTarget, 5, 4500, -10);
            Assert.Equal(2, command.Seat);
            Assert.Equal(45, command.Sequence);
            Assert.Equal(99, command.ClientTick);
            Assert.Equal(Verb.AttackTarget, command.Verb);
            Assert.Equal(5, command.TargetId);
            Assert.Equal(4500, command.AimXMm);
            Assert.Equal(-10, command.AimYMm);
        }

        [Fact]
        public void Cast_verbs_name_a_slot()
        {
            // The numbers are in replays and on the wire.
            Assert.Equal(new[] { 5, 6, 7, 8 }, new[] { Verb.CastQ, Verb.CastW, Verb.CastE, Verb.CastR }.Select(v => (int)v));
            Assert.Equal(new AbilitySlot?[] { null, null, null, null, AbilitySlot.Q, AbilitySlot.W, AbilitySlot.E, AbilitySlot.R },
                Enum.GetValues<Verb>().Where(v => v < Verb.Recall).Select(AbilitySlots.Of));
            Assert.All(new[] { Verb.Recall, Verb.Claim, Verb.LetGo, Verb.PingLane, Verb.Buy, Verb.Sell, Verb.UndoTrade, Verb.BuyNext, Verb.AttackMove, Verb.HitBack }, other => Assert.Null(AbilitySlots.Of(other)));
            Assert.All(new[] { 0, 9, 10, 77, int.MinValue, int.MaxValue }, unknown => Assert.Null(AbilitySlots.Of((Verb)unknown)));
        }

        [Fact]
        public void An_empty_command_has_no_known_verb() => Assert.False(Enum.IsDefined(default(Command).Verb));
    }
}
