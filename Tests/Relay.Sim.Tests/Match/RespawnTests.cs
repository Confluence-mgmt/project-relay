using Relay.Sim;

namespace Relay.Sim.Tests.Match
{
    public class RespawnTests
    {
        // The elapsed second from which each time holds, by hand.
        private static readonly (int FromSecond, int WaitSeconds)[] Table =
        {
            (0, 8), (45, 9), (90, 10), (135, 11), (180, 12), (225, 13), (270, 14), (315, 15), (360, 16),
            (405, 17), (450, 18), (495, 19), (540, 20), (585, 21), (630, 22), (675, 23), (720, 24), (765, 25),
        };

        [Fact]
        public void Longer_waits()
        {
            for (int second = 0; second <= 16 * 60; second++)
            {
                int wait = Table.Last(row => row.FromSecond <= second).WaitSeconds;
                Assert.Equal(wait * 30, RespawnRules.WaitTicks(second * 30));
                Assert.Equal(wait * 30, RespawnRules.WaitTicks(second * 30 + 29)); // a second that is not over does not count
            }
            Assert.Equal(25 * 30, RespawnRules.WaitTicks(2 * 60 * 60 * 30));
            Assert.Throws<ArgumentOutOfRangeException>(() => RespawnRules.WaitTicks(-1));
        }
    }
}
