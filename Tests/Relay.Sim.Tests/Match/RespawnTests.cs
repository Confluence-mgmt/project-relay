using Relay.Sim;

namespace Relay.Sim.Tests.Match
{
    public class RespawnTests
    {
        // The elapsed second from which each time holds, by hand.
        private static readonly (int FromSecond, int WaitSeconds)[] Table =
        {
            (0, 5), (90, 6), (180, 7), (270, 8), (360, 9), (450, 10),
            (540, 11), (630, 12), (720, 13), (810, 14), (900, 15),
        };

        [Fact]
        public void Every_second()
        {
            for (int second = 0; second <= 16 * 60; second++)
            {
                int wait = Table.Last(row => row.FromSecond <= second).WaitSeconds;
                Assert.Equal(wait * 30, RespawnRules.WaitTicks(second * 30));
                Assert.Equal(wait * 30, RespawnRules.WaitTicks(second * 30 + 29)); // a second that is not over does not count
            }
            Assert.Equal(15 * 30, RespawnRules.WaitTicks(2 * 60 * 60 * 30));
            Assert.Throws<ArgumentOutOfRangeException>(() => RespawnRules.WaitTicks(-1));
        }
    }
}
