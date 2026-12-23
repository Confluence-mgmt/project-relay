using Relay.Sim;

namespace Relay.Sim.Tests.Match
{
    public class WaveScheduleTests
    {
        // Minute and second of every wave, by hand. One wave each 25 s, until play ends at 15:00 (ruling R5).
        private static readonly (int Minute, int Second, int Rams)[] Waves =
        {
            (0, 0, 0), (0, 25, 0), (0, 50, 0), (1, 15, 0), (1, 40, 0), (2, 5, 0),
            (2, 30, 0), (2, 55, 0), (3, 20, 0), (3, 45, 0), (4, 10, 0), (4, 35, 0),
            (5, 0, 0), (5, 25, 0), (5, 50, 0), (6, 15, 0), (6, 40, 0), (7, 5, 0),
            (7, 30, 0), (7, 55, 0), (8, 20, 0), (8, 45, 0), (9, 10, 0), (9, 35, 0),
            (10, 0, 1), (10, 25, 0), (10, 50, 1), (11, 15, 0), (11, 40, 1), (12, 5, 0),
            (12, 30, 1), (12, 55, 0), (13, 20, 1), (13, 45, 0), (14, 10, 1), (14, 35, 0),
        };

        [Fact]
        public void Every_wave_of_a_match()
        {
            var seen = new List<(int Minute, int Second, int Rams)>();
            for (int tick = 0; tick <= 16 * 60 * 30 + 1000; tick++)
            {
                var wave = WaveSchedule.At(tick);
                if (wave == null) continue;
                Assert.Equal(0, tick % 30);
                Assert.Equal(3, wave.Value.Melee);
                Assert.Equal(2, wave.Value.Ranged);
                seen.Add((tick / 1800, tick / 30 % 60, wave.Value.Rams));
            }
            Assert.Equal(Waves, seen);
        }

        [Fact]
        public void No_tick_before_the_match() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => WaveSchedule.At(-1));
    }
}
