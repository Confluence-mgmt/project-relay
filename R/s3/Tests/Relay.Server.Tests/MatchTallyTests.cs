using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    public class MatchTallyTests
    {
        private static CombatEventMessage Event(SimEventKind kind, int source, int target, int amount) =>
            new(1, 1, 1, source, target, kind, amount, SimEventFlags.None);

        /// <summary>Not everything that fights has to be a hero, and the tally runs outside the net that catches a fault in the rules.</summary>
        [Theory]
        [InlineData(EntityIds.None)]
        [InlineData(-1)]
        [InlineData(WorldState.SeatCount + 1)]
        [InlineData(int.MaxValue)]
        [InlineData(int.MinValue)]
        public void Ids_that_are_no_hero_are_not_counted(int stranger)
        {
            var tally = new MatchTally();
            var empty = tally.ToString();
            tally.Add(Event(SimEventKind.CastStarted, stranger, EntityIds.None, (int)AbilitySlot.W));
            tally.Add(Event(SimEventKind.Blocked, 1, stranger, 10));
            tally.Add(Event(SimEventKind.Damage, stranger, 1, 10));
            tally.Add(Event(SimEventKind.Executed, stranger, 1, 10));
            Assert.Equal(empty, tally.ToString());

            // Only the side that is counted has to be a hero.
            tally.Add(Event(SimEventKind.Damage, WorldState.SeatCount, stranger, 10));
            tally.Add(Event(SimEventKind.Blocked, stranger, 1, 10));
            tally.Add(Event(SimEventKind.CastStarted, 1, EntityIds.None, (int)AbilitySlot.R));
            Assert.Equal((10, 1, 1), (tally.Damage(WorldState.SeatCount - 1), tally.Blocks(0), tally.Casts(0, AbilitySlot.R)));
        }
    }
}
