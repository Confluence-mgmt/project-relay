using Relay.Protocol;
using Xunit.Abstractions;

namespace Relay.Client.Tests
{
    /// <summary>
    /// T-144: guessing ahead makes nothing new on the heap. A fight of six on the whole map is played once, and every snapshot and order of the player is
    /// written down. Then a new own hero gets all of it again, at the same moments, and everything that he makes after the first seconds is counted.
    /// </summary>
    public class QuietGuessTests
    {
        private const int Seconds = RecordedFight.Seconds;

        private readonly ITestOutputHelper _output;

        public QuietGuessTests(ITestOutputHelper output) => _output = output;

        [Theory]
        [InlineData(HeroKind.Jinwoo, 0)]
        [InlineData(HeroKind.Jinwoo, 80)]
        [InlineData(HeroKind.Braum, 80)]
        [InlineData(HeroKind.Kite, 140)]
        public void A_guess_makes_no_garbage(HeroKind hero, int roundTripMs) => Assert.Equal(0, Measure(hero, roundTripMs, false));

        /// <summary>While a wall of Braum stands the ground is made anew on every tick. That is allowed, as long as it stays little.</summary>
        [Fact]
        public void Walls_make_little() => Assert.InRange(Measure(HeroKind.Braum, 80, true), 1, 10_000 * Seconds);

        private long Measure(HeroKind hero, int roundTripMs, bool hasUltimates)
        {
            var fight = new RecordedFight(hero, roundTripMs, hasUltimates);
            fight.Play(); // so that everything is compiled
            var (made, own) = fight.Play();
            _output.WriteLine($"{hero}, {roundTripMs} ms: {made / Seconds} bytes a second; {fight.Snapshots.Count} snapshots, {fight.Orders.Count} orders, {own.Corrections} corrections");
            Assert.True(fight.Orders.Count > 200 && fight.Snapshots.Count > 1_000 && own.Corrections > 0, "that was no fight");
            Assert.Equal(0, own.Faults);
            return made;
        }
    }
}
