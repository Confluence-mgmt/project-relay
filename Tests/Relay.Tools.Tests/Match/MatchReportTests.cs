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
            foreach (string part in new[] { "length", "ended by", "sides", "first gate", "kills", "comebacks", "half of the matches are over at", "reach 15:00", "ahead by 1 rank", "who has more gold at 8:00", "what they did" })
                Assert.Contains(part, text);
            string Number(double number, string format) => number.ToString(format, CultureInfo.InvariantCulture);
            string row = text.Split('\n').Single(l => l.StartsWith("     5 ", StringComparison.Ordinal));
            var cells = row.Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);
            var expected = new List<string> { "5", $"{records.Count(r => r.Gold.Count > 6)}" };
            for (int role = 0; role < 3; role++) expected.Add(Number(records.Average(r => (r.Gold[5][role] + r.Gold[5][role + 3]) / 2.0), "0"));
            for (int role = 0; role < 3; role++) expected.Add(Number(records.Average(r => (r.Ranks[5][role] + r.Ranks[5][role + 3]) / 2.0), "0.0"));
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
        public void Chooses_heroes()
        {
            var writer = new StringWriter();
            Assert.Equal(0, new MatchCommand(writer).Run(new[] { "--count", "1", "--heroes", "braum,jinwoo,jinwoo", "--other-heroes", "jinwoo,braum,braum" }));
            string text = writer.ToString();
            foreach (string row in new[] { "braum   solo", "jinwoo  solo", "braum   jungle", "jinwoo  jungle", "braum   carry", "jinwoo  carry" }) Assert.Contains(row, text);
            Assert.Contains("braum, jinwoo, jinwoo", text);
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
