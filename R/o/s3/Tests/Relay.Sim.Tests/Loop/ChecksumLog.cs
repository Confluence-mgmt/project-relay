using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Loop
{
    /// <summary>The checksum after every tick of a match. Entry 0 belongs to tick 0.</summary>
    internal static class ChecksumLog
    {
        /// <summary>Steps through the script. <paramref name="seen"/> gets the outcome of every tick.</summary>
        public static List<ulong> Run(Simulation simulation, IEnumerable<IReadOnlyList<StampedCommand>> script, Action<TickData>? seen = null)
        {
            var log = new List<ulong>();
            foreach (var arrived in script)
            {
                var tick = simulation.Step(arrived);
                seen?.Invoke(tick);
                log.Add(TestWorlds.Checksum(simulation.World));
            }
            return log;
        }

        /// <summary>Fails with the first tick after which the two differ.</summary>
        /// <param name="firstTick">The tick of the first entry.</param>
        public static void AssertSame(IReadOnlyList<ulong> expected, IReadOnlyList<ulong> actual, int firstTick = 0)
        {
            for (int i = 0; i < Math.Min(expected.Count, actual.Count); i++)
            {
                if (expected[i] != actual[i])
                    Assert.Fail($"First difference on tick {firstTick + i}: checksum {expected[i]:x16} against {actual[i]:x16}.");
            }
            Assert.Equal(expected.Count, actual.Count);
        }
    }
}
