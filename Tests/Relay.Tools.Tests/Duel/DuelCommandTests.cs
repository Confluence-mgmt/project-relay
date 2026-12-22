using System.Diagnostics;
using System.Text.RegularExpressions;
using Relay.Sim;

namespace Relay.Tools.Tests
{
    public class DuelCommandTests
    {
        [Fact]
        public void Three_processes_agree()
        {
            var folder = Directory.CreateTempSubdirectory("relay-duel-");
            try
            {
                var replay = Path.Combine(folder.FullName, "new", "duel.replay");
                var output = new StringWriter();
                // Long enough to walk to the middle and land some hits, on any machine: it counts ticks, not time.
                int code = new DuelCommand(output).Run(new[] { "--ticks", "540", "--replay", replay });
                var text = output.ToString();
                Assert.True(code == 0, text);

                var finals = Regex.Matches(text, @"^(server|blue|red): (final tick \d+ hp [\d,]+)", RegexOptions.Multiline);
                Assert.Equal(new[] { "blue", "red", "server" }, finals.Select(m => m.Groups[1].Value).Order());
                Assert.Single(finals.Select(m => m.Groups[2].Value).Distinct());

                Assert.Equal(ReplayReadStatus.Ok, ReplayLoader.TryLoad(replay, out var match, out var problem));
                Assert.Equal("", problem);
                Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(match!, RulesVersion.Current).Outcome);
                var player = new ReplayPlayer(match!);
                while (!player.IsAtEnd) player.Step();
                Assert.InRange(player.World.Heroes[3].Hp, 1, 1199);
                Assert.True(player.World.Heroes[0].Position.X > -10_000, "blue walked");
                Assert.True(player.World.Heroes[3].Position.X < 10_000, "red walked");

                foreach (Match id in Regex.Matches(text, @"started \w+, process (\d+)"))
                    Assert.False(IsRunning(int.Parse(id.Groups[1].Value)), id.Value);
                Assert.Equal(3, Regex.Matches(text, @"started \w+, process (\d+)").Count);
            }
            finally
            {
                folder.Delete(true);
            }
        }

        [Fact]
        public void A_bad_option_starts_nothing()
        {
            var output = new StringWriter();
            Assert.Equal(2, new DuelCommand(output).Run(new[] { "--ticks", "none" }));
            Assert.DoesNotContain("started", output.ToString());
        }

        private static bool IsRunning(int id)
        {
            try
            {
                using var process = Process.GetProcessById(id);
                return !process.HasExited && process.ProcessName.Contains("dotnet");
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
