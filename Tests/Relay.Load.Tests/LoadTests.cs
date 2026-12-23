namespace Relay.Load.Tests
{
    public class LoadTests
    {
        /// <summary>Two real matches with six players each, every server and all players as processes of their own.</summary>
        [Fact]
        public void Six_players_each()
        {
            var said = new List<string>();
            var results = LoadRun.Play(new LoadPlan(Matches: 2, Seconds: 8), said.Add);
            string text = string.Join('\n', said);
            Assert.Equal(2, results.Count);
            Assert.All(results, r =>
            {
                Assert.True(r.IsOver, text);
                Assert.InRange(r.Ticks, 230, 240);
                Assert.InRange(r.Seconds, 7.5, 12);
                // A client sends 30 times a second and gets a snapshot every second tick.
                Assert.InRange(r.HeardPackets / (6 * r.Seconds), 15, 40);
                Assert.InRange(r.SentPackets / (6 * r.Seconds), 10, 40);
                Assert.True(r.SentBytes > 20 * r.SentPackets && r.HeardBytes > 10 * r.HeardPackets, text);
                Assert.True(r.WorkMs > 0 && r.WorstWorkMs * r.Ticks >= r.WorkMs && r.CpuMs >= r.WorkMs / 4 && r.StartMs > 100 && r.MemoryBytes > 20_000_000, text);
                Assert.Single(r.WorkByMinute);
                Assert.Equal(r.Missed, Assert.Single(r.MissedByMinute));
            });
            Assert.Contains("each player hears", text);
        }

        /// <summary>Servers that waste 40 ms on every tick of 33 cannot keep up, and the report has to say so.</summary>
        [Fact]
        public void Too_much_is_seen()
        {
            var said = new List<string>();
            var results = LoadRun.Play(new LoadPlan(Seconds: 6, WasteMs: 40), said.Add);
            var result = Assert.Single(results);
            Assert.False(LoadRun.IsSmooth(results));
            Assert.True(result.Late > result.Ticks / 2 && result.Missed > 0 && result.WorstLateMs > 100, string.Join('\n', said));
            Assert.Contains("NOT SMOOTH", said[0]);
        }

        [Fact]
        public void Lateness_is_counted_against_the_clock_and_not_against_the_last_tick()
        {
            const double tick = 1000.0 / 30;
            var clock = new TickClock();
            clock.Did(500, 1, false);
            clock.Did(500 + tick + 1, 1, false);
            Assert.Equal((2, 0, 0), (clock.Ticks, clock.Late, clock.Missed));
            clock.Did(500 + 2 * tick + 11, 1, false); // 11 ms
            Assert.Equal((1, 0), (clock.Late, clock.Missed));
            // Three at once: 77.7, 44.3 and 11 ms late.
            clock.Did(500 + 5 * tick + 11, 3, false);
            Assert.Equal((6, 4, 2), (clock.Ticks, clock.Late, clock.Missed));
            Assert.Equal(2 * tick + 11, clock.WorstMs, 3);
            // On time again although the last call was late.
            clock.Did(500 + 6 * tick, 1, false);
            Assert.Equal(4, clock.Late);

            clock.Forget();
            clock.Did(500 + 7 * tick + 20, 1, false);
            Assert.Equal((1, 1, 0), (clock.Ticks, clock.Late, clock.Missed));
        }

        [Fact]
        public void A_host_that_gives_up_moves_its_clock()
        {
            const double tick = 1000.0 / 30;
            var clock = new TickClock();
            clock.Did(0, 1, false);
            clock.Did(1000, 10, true);
            Assert.Equal((1, 11), (clock.GivenUp, clock.Ticks));
            long late = clock.Late;
            clock.Did(1000 + tick, 1, false);
            Assert.Equal(late, clock.Late);
        }

        [Fact]
        public void Smooth_means_all_of_them()
        {
            LoadResult Of(long late = 0, long missed = 0, int givenUp = 0, bool isOver = true) =>
                new(isOver, 10_000, late, missed, givenUp, 0, 0, 0, Array.Empty<double>(), Array.Empty<long>(), 0, 0, 0, 333, 6, 0, 0, 0, 0, "");
            Assert.True(LoadRun.IsSmooth(new[] { Of(), Of(late: 20) })); // one in a thousand of all
            Assert.False(LoadRun.IsSmooth(new[] { Of(), Of(late: 21) }));
            Assert.False(LoadRun.IsSmooth(new[] { Of(), Of(missed: 1) }));
            Assert.False(LoadRun.IsSmooth(new[] { Of(), Of(givenUp: 1) }));
            Assert.False(LoadRun.IsSmooth(new[] { Of(), Of(isOver: false) }));
            Assert.False(LoadRun.IsSmooth(Array.Empty<LoadResult>()));
        }

        [Fact]
        public void Reads_its_options()
        {
            Assert.Equal(new LoadPlan(8, 60, 1, 2, 5), LoadPlan.Read("--matches 8 --seconds 60 --people 1 --core 2 --apart 5".Split(' ')));
            Assert.Equal(new LoadPlan(), LoadPlan.Read(Array.Empty<string>()));
            foreach (string bad in new[] { "--matches", "--matches 0", "--matches x", "--people 7", "--what 1", "--seconds -1" }) Assert.Null(LoadPlan.Read(bad.Split(' ')));
        }
    }
}
