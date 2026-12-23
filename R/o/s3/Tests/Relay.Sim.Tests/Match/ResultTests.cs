using Relay.Sim;

namespace Relay.Sim.Tests.Match
{
    public class ResultTests
    {
        private const int At1500 = 27_000;
        private const int At1600 = 28_800;

        private static readonly StructureHp Full = new StructureHp(4500, 3000, 3000);

        private static MatchStatus Judge(int tick, StructureHp blue, StructureHp red, RingProgress ring = default) =>
            MatchResult.Judge(tick, blue, red, ring);

        /// <summary>The ring after these heroes stood in it for that many ticks.</summary>
        private static RingProgress Stand(RingProgress ring, int fromTick, int ticks, int blue, int red)
        {
            for (int i = 0; i < ticks; i++) ring = ring.Next(fromTick + i, blue, red);
            return ring;
        }

        [Fact]
        public void Every_ending()
        {
            var coreGone = new StructureHp(0, 3000, 0);

            // A core at zero, on any tick. The other side's lead does not matter.
            Assert.Equal(MatchStatus.Playing, Judge(0, Full, Full));
            Assert.Equal(MatchStatus.Playing, Judge(5000, new StructureHp(1, 0, 0), Full));
            Assert.Equal(MatchStatus.BlueWins, Judge(5000, new StructureHp(1, 0, 0), coreGone));
            Assert.Equal(MatchStatus.RedWins, Judge(5000, coreGone, Full));

            // Both cores at zero on one tick. Gates do not break it, not even at 15:00.
            Assert.Equal(MatchStatus.Draw, Judge(5000, coreGone, new StructureHp(0, 0, 0)));
            Assert.Equal(MatchStatus.Draw, Judge(At1500, coreGone, new StructureHp(0, 0, 0)));

            // 15:00 by core HP, whatever the gates say. One tick earlier play goes on.
            var betterCore = new StructureHp(4001, 0, 0);
            var betterGates = new StructureHp(4000, 3000, 3000);
            Assert.Equal(MatchStatus.Playing, Judge(At1500 - 1, betterCore, betterGates));
            Assert.Equal(MatchStatus.BlueWins, Judge(At1500, betterCore, betterGates));
            Assert.Equal(MatchStatus.RedWins, Judge(At1500, betterGates, betterCore));

            // Then by the sum of both gates.
            Assert.Equal(MatchStatus.RedWins, Judge(At1500, new StructureHp(4000, 3000, 0), new StructureHp(4000, 1500, 1501)));
            Assert.Equal(MatchStatus.BlueWins, Judge(At1500, new StructureHp(4000, 1, 0), new StructureHp(4000, 0, 0)));

            // An exact tie starts overtime. Which gate has the HP makes no difference.
            Assert.Equal(MatchStatus.Overtime, Judge(At1500, Full, Full));
            Assert.Equal(MatchStatus.Overtime, Judge(At1500, new StructureHp(4000, 3000, 0), new StructureHp(4000, 1000, 2000)));

            // Five unbroken seconds are 150 ticks.
            var ring = Stand(default, At1500, 149, 1, 0);
            Assert.Equal(MatchStatus.Overtime, Judge(At1500 + 148, Full, Full, ring));
            ring = ring.Next(At1500 + 149, 3, 0);
            Assert.Equal(MatchStatus.BlueWins, Judge(At1500 + 149, Full, Full, ring));
            Assert.Equal(MatchStatus.RedWins, Judge(At1500 + 149, Full, Full, Stand(default, At1500, 150, 0, 1)));

            // T14: contested at 4.9 s, or empty, or taken over: from the start again.
            var almost = Stand(default, At1500, 147, 1, 0);
            Assert.Equal(147, almost.Ticks);
            Assert.Equal(default, almost.Next(At1500 + 147, 3, 1));
            Assert.Equal(default, almost.Next(At1500 + 147, 0, 0));
            Assert.Equal(new RingProgress(Team.Red, 1), almost.Next(At1500 + 147, 0, 1));
            ring = Stand(almost.Next(At1500 + 147, 1, 1), At1500 + 148, 149, 1, 0);
            Assert.Equal(MatchStatus.Overtime, Judge(At1500 + 296, Full, Full, ring));
            Assert.Equal(MatchStatus.BlueWins, Judge(At1500 + 297, Full, Full, ring.Next(At1500 + 297, 1, 0)));

            // The ring is only there in overtime.
            Assert.Equal(default, Stand(default, At1500 - 200, 200, 1, 0));

            // 16:00. A capture on the last tick counts, one on 16:00 itself is too late.
            Assert.Equal(MatchStatus.Overtime, Judge(At1600 - 1, Full, Full));
            Assert.Equal(MatchStatus.BlueWins, Judge(At1600 - 1, Full, Full, Stand(default, At1600 - 150, 150, 1, 0)));
            Assert.Equal(MatchStatus.Draw, Judge(At1600, Full, Full));
            Assert.Equal(MatchStatus.Draw, Judge(At1600, Full, Full, Stand(default, At1600 - 149, 150, 1, 0)));
        }

        [Fact]
        public void Teams_are_equal()
        {
            int[] core = { 0, 1, 4500 }, gate = { 0, 1, 3000 };
            var hps = (from c in core from upper in gate from lower in gate select new StructureHp(c, upper, lower)).ToArray();
            var rings = new List<RingProgress> { default };
            foreach (int ticks in new[] { 1, 149, 150 })
            {
                rings.Add(new RingProgress(Team.Blue, ticks));
                rings.Add(new RingProgress(Team.Red, ticks));
            }
            int[] times = { 0, 5000, At1500 - 1, At1500, At1500 + 149, At1600 - 1, At1600, At1600 + 1 };

            var seen = new HashSet<MatchStatus>();
            foreach (int tick in times)
            foreach (var ring in rings)
            {
                foreach (var blue in hps)
                foreach (var red in hps)
                {
                    var status = Judge(tick, blue, red, ring);
                    Assert.Equal(Swap(status), Judge(tick, red, blue, Swap(ring)));
                    seen.Add(status);
                }
                for (int blue = 0; blue <= 3; blue++)
                for (int red = 0; red <= 3; red++)
                    Assert.Equal(Swap(ring.Next(tick, blue, red)), Swap(ring).Next(tick, red, blue));
            }
            Assert.Equal(5, seen.Count);
        }

        [Fact]
        public void Nonsense_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Judge(-1, Full, Full));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StructureHp(-1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StructureHp(0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StructureHp(0, 0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RingProgress(Team.Blue, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => default(RingProgress).Next(-1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => default(RingProgress).Next(At1500, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => default(RingProgress).Next(At1500, 0, -1));
        }

        private static MatchStatus Swap(MatchStatus status) =>
            status == MatchStatus.BlueWins ? MatchStatus.RedWins :
            status == MatchStatus.RedWins ? MatchStatus.BlueWins : status;

        private static RingProgress Swap(RingProgress ring) =>
            ring.Holder == null ? ring : new RingProgress(ring.Holder == Team.Blue ? Team.Red : Team.Blue, ring.Ticks);
    }
}
