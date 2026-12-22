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
            Assert.Equal(new[] { Verb.Move, Verb.AttackTarget, Verb.Stop, Verb.Hold }, Enum.GetValues<Verb>());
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
        public void An_empty_command_has_no_known_verb() => Assert.False(Enum.IsDefined(default(Command).Verb));
    }
}
