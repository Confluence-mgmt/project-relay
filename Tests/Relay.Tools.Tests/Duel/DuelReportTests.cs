using System.Text.RegularExpressions;
using Relay.DevNet;
using Relay.Server;
using Relay.Sim;

namespace Relay.Tools.Tests
{
    public class DuelReportTests
    {
        /// <summary>The pretend clock and network give the same duels every time, so these are no lucky numbers.</summary>
        [Fact]
        public void Three_delays()
        {
            // Three times as many as at first: the largest 5% of ten duels are a matter of luck. Over 300 duels with the rules of relay-1.10 it is one snap in
            // 14.8 s at 140 ms, and 95% of the corrections stay under 715 mm.
            var results = DuelReport.Play(duels: 30, seed: 1000, isPractice: true);
            var output = new StringWriter();
            DuelReport.Print(output, results);
            string text = output.ToString();

            Assert.Equal(new[] { 30, 80, 140 }, results.Select(r => r.RoundTripMs));
            Assert.Equal(3, Regex.Matches(text, @"^ *\d+ ms: guards \d+ of \d+ \(\d+%\), corrections \d+ in \d+ s, half up to \d+ mm, 95% up to \d+ mm, largest \d+ mm, snaps \d+", RegexOptions.Multiline).Count);
            foreach (var result in results)
            {
                Assert.True(result.PlayerSeconds > 200, text);
                Assert.True(result.Guards >= 10 && result.Blocks <= result.Guards, text);
                // Whoever sees a hit come can still block it, also from far away.
                Assert.True(result.GuardPercent >= 60, text);
                // It is right most of the time. What is left comes from the other hero, who does what nobody can know.
                Assert.InRange(result.Corrections, 1, result.PlayerSeconds);
                Assert.True(result.SizeOf(50) < 100, text);
            }
            // One snap in so many seconds of fighting at most, and how large 95% of the corrections may be.
            foreach (var (result, seconds, size) in results.Zip(new[] { 100, 40, 12 }, new[] { 450, 500, 750 }))
                Assert.True(result.Snaps * seconds < result.PlayerSeconds && result.SizeOf(95) < size, text);

            var again = new StringWriter();
            DuelReport.Print(again, DuelReport.Play(duels: 1, seed: 1, isPractice: true));
            var andAgain = new StringWriter();
            DuelReport.Print(andAgain, DuelReport.Play(duels: 1, seed: 1, isPractice: true));
            Assert.Equal(again.ToString(), andAgain.ToString());
        }

        /// <summary>Whatever the players press and however bad the line is: the match goes as always, and nobody is drawn far off at the end.</summary>
        [Fact]
        public void Prediction_never_changes_what_is_true()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var settings = new MatchSettings { MatchId = 7, Seed = seed, StartPlayers = 4, PracticeKit = true, TickLimit = 60 * Simulation.TicksPerSecond };
                var link = new LinkConditions(delayMs: 20 * (int)seed, jitterMs: 15, lossPerThousand: 30, reorderPerThousand: 20);
                var match = new BotMatch(settings, seed, link, new[] { 0, 3, 1, 4 }, mashes: i => i % 2 == 1, predicts: true);
                match.Play();
                match.AssertAllAgree();
                foreach (var bot in match.Bots) bot.Client.Update(1_000_000); // a last small error has glided away by then
                foreach (var bot in match.Bots) Assert.Equal(match.Host.World.Heroes[bot.Client.Seat].Position, bot.Client.Own!.Position);
            }
        }

        [Fact]
        public void The_duel_command_prints_them()
        {
            var folder = Directory.CreateTempSubdirectory("relay-duel-");
            try
            {
                var output = new StringWriter();
                int code = new DuelCommand(output).Run(new[] { "--ticks", "60", "--duels", "1", "--replay", Path.Combine(folder.FullName, "duel.replay") });
                Assert.True(code == 0, output.ToString());
                foreach (int delay in DuelReport.RoundTrips) Assert.Matches($@"(?m)^ *{delay} ms: guards \d+ of \d+", output.ToString());
                Assert.Equal(2, new DuelCommand(new StringWriter()).Run(new[] { "--duels", "many" }));
            }
            finally
            {
                folder.Delete(true);
            }
        }
    }
}
