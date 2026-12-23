using Relay.Tools.Matrix;

namespace Relay.Tools.Tests
{
    /// <summary>
    /// The short version of `relay-tools ping --long` (docs/design/PING.md). It sees only large mistakes: a rule that goes back in time for
    /// whoever lags, or an order that counts from when it was given. An edge of a few points only the long version finds.
    /// The pretend clock and line give the same duels every time, so a red test is never bad luck, but a change of the rules plays other duels.
    /// </summary>
    public class PingTests
    {
        private const int Duels = 16;
        private const int BandDuels = 32; // for each two heroes, so each hero plays 128 times and guards about 55 times at 80 ms. With half of that chance alone reached 75%

        // Three times the standard error instead of twice: with this many rows, one in twenty would be red after every change of a hero.
        private const double Sure = 3 / 1.96;

        [Fact]
        public void Nobody_gains()
        {
            var tricks = new[] { LagSwitch.All[0], LagSwitch.All[5], LagSwitch.All[9] };
            var report = PingReport.Play(Duels, longerMs: new[] { 80, 200 }, tricks: tricks, bandMs: Array.Empty<int>());
            int pairs = Roster.All.Count * Roster.All.Count;
            Assert.Equal((pairs, 2 * pairs, 3 * pairs), (report.Fair.Count, report.Lines.Count, report.Switches.Count));

            var sums = PingReport.Together(report.Lines.Concat(report.Switches));
            string text = string.Join("\n", sums.Cast<object>().Concat(report.Lines).Concat(report.Switches));
            Assert.Equal(5, sums.Count);
            Assert.All(sums, s => Assert.False(Gains(s), text));
            Assert.All(report.Lines.Concat(report.Switches), r => Assert.True(r.HpGain <= Sure * r.HpGainError, text));
        }

        /// <summary>
        /// Whoever plays against a line that is shut most of the time must win more, and the count has to show it. Also when other pairs lose
        /// so much that the average of all of them is a loss.
        /// </summary>
        [Fact]
        public void A_gain_is_seen()
        {
            var shut = new LagSwitch("shut", Held.Both, 2_500, 3_000);
            var hero = Roster.All[0];
            PingRow Play(string name, LagSwitch? mine, LagSwitch? his, PingRow? fair) => new PingRow(name, hero.Id, hero.Id,
                Enumerable.Range(1, 40).Select(seed => PingDuel.Play(new PingSide(hero, PingReport.GoodMs, mine), new PingSide(hero, PingReport.GoodMs, his), (ulong)seed)).ToArray(), fair);
            var fair = Play("fair", null, null, null);
            var (gain, loss) = (Play("line", null, shut, fair), Play("line", shut, null, fair));
            Assert.True(Gains(new PingSum("", new[] { gain })), gain.ToString());

            Assert.Equal(2, PingReport.WhoGains(new[] { gain }).Count); // the average and the pair
            Assert.True(PingReport.Together(new[] { gain, loss, loss }).Single().Gain < 0, $"{gain}\n{loss}");
            Assert.Equal("line (jinwoo against jinwoo)", Assert.Single(PingReport.WhoGains(new[] { gain, loss, loss })));
            Assert.Empty(PingReport.WhoGains(new[] { fair, loss }));
        }

        [Fact]
        public void Within_the_bands()
        {
            var report = PingReport.Play(BandDuels, longerMs: Array.Empty<int>(), tricks: Array.Empty<LagSwitch>(), bandMs: new[] { 30, 80, 140 });
            string text = string.Join("\n", report.Bands);
            Assert.Equal(3 * Roster.All.Count, report.Bands.Count);
            foreach (var row in report.Bands)
            {
                // The limits of PING.md. Whether ticket T-085 lets an error glide or not, it counts.
                var (errors, size, guards) = row.RoundTripMs <= 80 ? (1.5, 550, 80) : (4.5, 900, 75);
                Assert.True(row.Corrections > 0 && row.BigErrors <= errors && row.Most <= size, text);
                // 90% block in the long run, and 32 duels are off by 4 points. The limit is for the long run too, so here one standard error is allowed.
                double chance = 100 * Math.Sqrt(guards / 100.0 * (1 - guards / 100.0) / Math.Max(1, row.Guards));
                Assert.True(row.Guards >= 30 && row.GuardPercent >= guards - chance, text);
            }
        }

        [Fact]
        public void The_same_seed_plays_the_same_duel()
        {
            string Play() { var d = PingDuel.Play(new PingSide(Roster.All[1], 80, LagSwitch.All[8]), new PingSide(Roster.All[2], 20), 7); return $"{d.Ticks} {d.Winner} {d.A.HpLeftBp} {d.B.HpLeftBp} {string.Join(",", d.A.Corrections.Select(c => c.SizeMm))}"; }
            Assert.Equal(Play(), Play());
        }

        /// <summary>What was held comes afterwards, all of it and in order, and only the side that is held waits.</summary>
        [Theory]
        [InlineData(Held.Sent)]
        [InlineData(Held.Received)]
        [InlineData(Held.Both)]
        public void A_switch_delays_and_loses_nothing(Held what)
        {
            var line = new OpenLine();
            var channel = new SwitchedChannel(line, new LagSwitch("", what, 100, 1_000), 0);
            var got = new List<byte>();
            for (int ms = 1_900; ms <= 2_200; ms += 10)
            {
                byte mark = (byte)((ms - 1_900) / 10);
                line.Arrived.Enqueue(mark);
                channel.Poll(ms);
                channel.Send(Relay.Protocol.ChannelLane.Unreliable, new[] { mark });
                while (channel.TryReceive(out var message)) got.Add(message.Payload.Span[0]);
                bool isShut = ms >= 2_000 && ms < 2_100;
                Assert.Equal(isShut && what.HasFlag(Held.Sent) ? 10 : mark + 1, line.Sent.Count);
                Assert.Equal(isShut && what.HasFlag(Held.Received) ? 10 : mark + 1, got.Count);
            }
            Assert.Equal(got.OrderBy(m => m), got);
            Assert.Equal(line.Sent.OrderBy(m => m), line.Sent);
        }

        [Fact]
        public void The_command_prints_and_refuses()
        {
            Assert.Equal(2, new PingCommand(new StringWriter()).Run(new[] { "--duels", "1" }));
            Assert.Equal(2, new PingCommand(new StringWriter()).Run(new[] { "--seed" }));
            Assert.Equal(2, new PingCommand(new StringWriter()).Run(new[] { "--what" }));
        }

        private static bool Gains(PingSum sum) => sum.HpGain > Sure * sum.HpGainError;

        private sealed class OpenLine : Relay.Protocol.IChannel
        {
            public Queue<byte> Arrived { get; } = new();
            public List<byte> Sent { get; } = new();
            public Relay.Protocol.ChannelState State => Relay.Protocol.ChannelState.Open;
            public Relay.Protocol.ChannelCloseReason CloseReason => Relay.Protocol.ChannelCloseReason.None;
            public void Poll(long nowMs) { }

            public Relay.Protocol.ChannelSendResult Send(Relay.Protocol.ChannelLane lane, ReadOnlySpan<byte> message)
            {
                Sent.Add(message[0]);
                return Relay.Protocol.ChannelSendResult.Accepted;
            }

            public bool TryReceive(out Relay.Protocol.ChannelMessage message)
            {
                message = Arrived.TryDequeue(out byte mark) ? new Relay.Protocol.ChannelMessage(Relay.Protocol.ChannelLane.Unreliable, new[] { mark }) : default;
                return message.Payload.Length > 0;
            }

            public void Close() { }
            public void Dispose() { }
        }
    }
}
