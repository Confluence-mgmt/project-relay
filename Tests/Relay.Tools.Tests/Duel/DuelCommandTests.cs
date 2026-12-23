using System.Diagnostics;
using System.Text.RegularExpressions;
using Relay.Content;
using Relay.Protocol;
using Relay.Server;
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
                // Long enough to walk from the fountains to the middle and land some hits, on any machine: it counts ticks, not time.
                int code = new DuelCommand(output).Run(new[] { "--ticks", "540", "--seed", "10", "--replay", replay });
                var text = output.ToString();
                Assert.True(code == 0, text);

                // The server's line about everything, and next to it one for each team, which is exactly what that player says.
                var finals = Regex.Matches(text, @"^(server: |blue: |red: |server: blue knows |server: red knows )(final tick \d+ hp [\d,-]+ .*)", RegexOptions.Multiline);
                var lines = finals.ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.Trim());
                Assert.Equal(5, lines.Count);
                foreach (var side in new[] { "blue", "red" }) Assert.Equal(lines[$"server: {side} knows "], lines[$"{side}: "]);
                // Each knows its own team in full. The whole truth has no gaps.
                Assert.Matches(@"^final tick 540 hp \d+,\d+,\d+,[\d-]+,-,- ", lines["blue: "]);
                Assert.Matches(@"^final tick 540 hp -?\d*,-,-,\d+,\d+,\d+ ", lines["red: "]);
                Assert.Matches(@"^final tick 540 hp \d+(,\d+){5} ", lines["server: "]);
                // Casts, blocks and the result are in that line too, and the replay says the same.
                var tally = new MatchTally();

                Assert.Equal(ReplayReadStatus.Ok, ReplayLoader.TryLoad(replay, out var match, out var problem));
                Assert.Equal("", problem);
                Assert.Equal(MatchMaps.Crossroads.Name, match!.MapName);
                Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(match!, RulesVersion.Current, MatchMaps.Crossroads).Outcome);
                var player = new ReplayPlayer(match!, MatchMaps.Crossroads);
                // How far each got at any time: who is low walks back out of the fight, and by the end he may be far from the middle.
                int blueCame = int.MinValue, redCame = int.MaxValue;
                while (!player.IsAtEnd)
                {
                    foreach (var e in player.Step().Events) tally.Add(CombatEventMessage.From(e));
                    blueCame = Math.Max(blueCame, player.World.Heroes[0].Position.X);
                    redCame = Math.Min(redCame, player.World.Heroes[3].Position.X);
                }
                Assert.Contains($" {tally} ", lines["server: "]);
                // Which buttons depends on how fast this machine is, so DuelTests looks at that with a pretend clock.
                Assert.All(new[] { 0, 3 }, seat => Assert.True(Enum.GetValues<AbilitySlot>().Sum(slot => tally.Casts(seat, slot)) > 0, tally.ToString()));
                Assert.InRange(player.World.Heroes[3].Hp, 1, 1199);
                Assert.True(blueCame > -10_000, "blue walked");
                Assert.True(redCame < 10_000, "red walked");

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
            Assert.Equal(2, new DuelCommand(output).Run(new[] { "--kit", "best" }));
            Assert.Equal(2, new DuelCommand(output).Run(new[] { "--seed" }));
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
