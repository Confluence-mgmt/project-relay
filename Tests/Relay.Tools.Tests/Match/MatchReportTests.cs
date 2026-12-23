using System.Globalization;
using Relay.Sim;

namespace Relay.Tools.Tests.Matches
{
    public class MatchReportTests
    {
        [Fact]
        public void Tells_the_curves()
        {
            var records = WholeMatchTests.Records.Value;
            var writer = new StringWriter();
            MatchReport.Print(writer, records);
            string text = writer.ToString();

            // Worked out again from the records.
            Assert.Contains($"{records.Count} matches", text);
            foreach (string part in new[] { "length", "ended by", "sides", "first gate", "takedowns", "comebacks", "half of the matches are over at", "reach 15:00", "ahead by 1 level", "who has more gold at 8:00", "what they did" })
                Assert.Contains(part, text);
            string Number(double number, string format) => number.ToString(format, CultureInfo.InvariantCulture);
            string row = text.Split('\n').Single(l => l.StartsWith("     5 ", StringComparison.Ordinal));
            var cells = row.Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);
            var expected = new List<string> { "5", $"{records.Count(r => r.Gold.Count > 6)}" };
            for (int role = 0; role < 3; role++) expected.Add(Number(records.Average(r => (r.Gold[5][role] + r.Gold[5][role + 3]) / 2.0), "0"));
            for (int role = 0; role < 3; role++) expected.Add(Number(records.Average(r => (r.Levels[5][role] + r.Levels[5][role + 3]) / 2.0), "0.0"));
            expected.Add(Number(records.Average(r => Math.Abs(r.Gold[5].Take(3).Sum() - r.Gold[5].Skip(3).Sum())), "0"));
            Assert.All(records, r => Assert.True(r.Gold.Count > 6));
            Assert.Equal(expected, cells.Take(expected.Count));
            foreach (string role in new[] { "solo", "jungle", "carry" }) Assert.Contains($"jinwoo  {role}", text);
            string camps = Number(records.Average(r => (r.Camps[1] + r.Camps[4]) / 2.0), "0.0");
            Assert.Contains(camps, text.Split('\n').Single(l => l.StartsWith("jinwoo  jungle", StringComparison.Ordinal)));

            // The gold of the last minute is what the match really ended with.
            Assert.All(records, r => Assert.Equal(r.Ticks / 1_800 + 2, r.Gold.Count));
        }

        [Fact]
        public void Reads_records_the_right_way_round()
        {
            // By hand. Blue wins the first three: by the core after it broke the first gate, at 15:00 after it lost it, and in the ring after it broke it. The last is a draw.
            var a = new BotCrewSheet("a", BotSkill.Regular);
            var b = new BotCrewSheet("b", BotSkill.Strong);
            var records = new[]
            {
                Match(MatchStatus.BlueWins, 12 * 1_800, 300, a, b) with { CoreFell = true, Gates = new[] { (9_000, Team.Red), (9_100, Team.Blue) }, WorstBehind = new[] { 3_500, 9_000 } },
                Match(MatchStatus.BlueWins, 27_000, -300, b, a) with { Gates = new[] { (12_600, Team.Blue) }, WorstBehind = new[] { 6_500, 9_000 } },
                Match(MatchStatus.BlueWins, 27_300, 300, a, b) with { HadOvertime = true, Gates = new[] { (9_000, Team.Red) }, WorstBehind = new[] { 100, 9_000 } },
                Match(MatchStatus.Draw, 28_800, 0, b, a) with { HadOvertime = true, WorstBehind = new[] { 9_000, 9_000 } },
            };
            Assert.Equal(new[] { 3_500, 6_500, 100, 0 }, records.Select(r => r.CameBackFrom));
            Assert.Equal(new[] { 300, -300, 300, 0 }, records.Select(r => r.Lead(8)));
            Assert.Equal(new[] { 3, -3, 3, 0 }, records.Select(r => r.LevelLead(8)));
            Assert.Equal(9_000, (Match(MatchStatus.RedWins, 27_000, 0, a, b) with { WorstBehind = new[] { 1, 9_000 } }).CameBackFrom);

            string text = Printed(records);
            Assert.Contains("half by 15:10,", Line("length"));
            Assert.Contains("core 25%, structures at 15:00 25%, ring 25%, draw 25%", Line("ended by"));
            Assert.Contains("blue 75%, red 0%", Line("sides"));
            Assert.Contains("won 50%", Line("crew a"));
            Assert.Contains("won 25%", Line("crew b"));
            Assert.Contains("in 75%", Line("first gate"));
            Assert.Contains("who took it won 67%, gates per match 1.0", text);
            Assert.Contains("behind by 1,000 gold 67%, 3,000 67%, 6,000 33%", text);
            Assert.Contains("who has more gold at 8:00 wins 67% of 3", text);
            Assert.Contains("ahead by 1 level a hero or more at 8:00 wins 67% of 3", text);
            Assert.Contains("with more levels at 8:00, one in all is enough, wins 67% of 3", text);
            Assert.Contains("over at 15:10, 75% reach 15:00", text);

            string Line(string start) => text.Split('\n').Single(l => l.StartsWith(start, StringComparison.Ordinal));
        }

        [Fact]
        public void Counts_what_happened()
        {
            // The structures at the end say which gates and cores fell, whatever was counted on the way.
            var records = WholeMatchTests.Records.Value;
            Assert.All(records, r =>
            {
                Assert.Equal(r.StructureHp.Skip(1).Take(2).Count(hp => hp == 0), r.Gates.Count(g => g.Owner == Team.Blue));
                Assert.Equal(r.StructureHp.Skip(4).Take(2).Count(hp => hp == 0), r.Gates.Count(g => g.Owner == Team.Red));
                Assert.Equal(r.StructureHp[0] == 0 || r.StructureHp[3] == 0, r.CoreFell);
                Assert.Equal(r.Deaths.Sum(), r.Takedowns.Sum() + r.UnpaidDeaths);
                Assert.Equal(r.Takedowns.Sum(), r.TakedownTicks.Count);
                Assert.InRange(r.Takedowns.Take(3).Sum(), r.Deaths.Skip(3).Sum() - r.UnpaidDeaths, r.Deaths.Skip(3).Sum());
                Assert.InRange(r.Takedowns.Skip(3).Sum(), r.Deaths.Take(3).Sum() - r.UnpaidDeaths, r.Deaths.Take(3).Sum());
            });
            Assert.Contains(records, r => r.CoreFell);

            // Once more by hand: who was paid the most for a hero, and the gold on every single tick.
            var worst = new int[2];
            var taken = new int[6];
            var gates = new List<(int, Team)>();
            var first = records[0];
            var again = WholeMatch.Play(first.Seed, first.Crews[0], first.Crews[1], (simulation, tick) =>
            {
                int lead = Enumerable.Range(0, 6).Sum(s => simulation.World.EconomyMemory.GoldOf(s) * (s < 3 ? 1 : -1));
                worst[0] = Math.Max(worst[0], -lead);
                worst[1] = Math.Max(worst[1], lead);
                gates.AddRange(tick.Deaths.Where(d => d.Kind == UnitKind.Gate).Select(d => (simulation.World.Tick - 1, d.Place.X < 0 ? Team.Blue : Team.Red)));
                foreach (var death in tick.Deaths.Where(d => d.Kind == UnitKind.Hero))
                {
                    var paid = tick.Announcements.Where(e => e.Kind == MatchEventKind.GoldEarned && e.OtherId == death.VictimId).ToArray();
                    if (paid.Length > 0) taken[(EntityIds.IsHero(death.KillerId) ? death.KillerId : paid.MaxBy(p => p.Amount).UnitId) - 1]++;
                }
            });
            Assert.Equal(worst, again.WorstBehind);
            Assert.Equal(taken, again.Takedowns);
            Assert.NotEmpty(gates);
            Assert.Equal(gates, again.Gates);
        }

        private static string Printed(IReadOnlyList<MatchRecord> records)
        {
            var writer = new StringWriter();
            MatchReport.Print(writer, records);
            return writer.ToString();
        }

        /// <summary>Blue has this much more gold at every minute, and a rank a hero more or less with it.</summary>
        private static MatchRecord Match(MatchStatus status, int ticks, int lead, BotCrewSheet blue, BotCrewSheet red)
        {
            int minutes = ticks / 1_800 + 2, up = Math.Sign(lead);
            return new MatchRecord
            {
                Status = status, Ticks = ticks, Crews = new[] { blue, red },
                Gold = Enumerable.Repeat(new[] { 1_000 + lead, 1_000, 1_000, 1_000, 1_000, 1_000 }, minutes).ToArray(),
                Levels = Enumerable.Repeat(new[] { 2 + up, 2 + up, 2 + up, 2, 2, 2 }, minutes).ToArray(),
            };
        }

        [Fact]
        public void Chooses_heroes()
        {
            var writer = new StringWriter();
            Assert.Equal(0, new MatchCommand(writer).Run(new[] { "--count", "1", "--heroes", "braum,jinwoo,kite", "--other-heroes", "jinwoo,braum,braum" }));
            string text = writer.ToString();
            foreach (string row in new[] { "braum   solo", "jinwoo  solo", "braum   jungle", "jinwoo  jungle", "braum   carry", "kite    carry" }) Assert.Contains(row, text);
            Assert.Contains("braum, jinwoo, kite", text);
        }

        [Fact]
        public void Refuses_wrong_options()
        {
            foreach (var wrong in new[] { new[] { "--count", "0" }, new[] { "--count" }, new[] { "--skill", "perfect" }, new[] { "--seed", "-1" }, new[] { "--fast", "1" },
                new[] { "--heroes", "jinwoo" }, new[] { "--heroes", "jinwoo,braum,nobody" }, new[] { "--other-heroes", "jinwoo,braum,jinwoo,braum" } })
            {
                var writer = new StringWriter();
                Assert.Equal(2, new MatchCommand(writer).Run(wrong));
                Assert.StartsWith("usage: relay-tools match", writer.ToString());
            }
        }
    }
}
