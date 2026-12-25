using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Tools.Tests.Matches
{
    /// <summary>T-137: whole matches with a Vex in them, at the levels that people meet. Whether his buttons can be used at all is another question than whether anybody uses them.</summary>
    public class VexMatchTests
    {
        private static readonly int Count = int.TryParse(Environment.GetEnvironmentVariable("RELAY_MATCHES"), out int count) ? count : 6;
        private static readonly int From = int.TryParse(Environment.GetEnvironmentVariable("RELAY_FROM"), out int from) ? from : 9_100;

        private readonly ITestOutputHelper _output;

        public VexMatchTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void Bots_of_every_level_play_his_whole_kit()
        {
            // Over 48 matches a beginner follows 39 marks with Lunge, a regular bot 52 and a strong one 59. Afterimage comes after 4, 10 and 15 Lunges, so in a few matches a beginner may
            // not get to it at all.
            // In the upper lane, where he meets people all the time. Of 100 marks, how many a bot follows with Lunge, and of 100 Lunges with Afterimage.
            foreach (var (skill, leastLeaps, leastEchoes) in new[] { (BotSkill.Beginner, 20, 0), (BotSkill.Regular, 30, 2), (BotSkill.Strong, 40, 5) })
            {
                var played = Many(skill, 0);
                int Sum(Func<Kit, int> of) => played.Sum(of);
                int marks = Sum(p => p.Marks), leaps = Sum(p => p.Casts[2]), echoes = Sum(p => p.Casts[3]);
                Say(skill, "upper lane", played);
                Assert.True(marks >= 5 * Count, $"{skill}: {marks} marks");
                Assert.True(100 * leaps >= leastLeaps * marks, $"{skill}: {leaps} leaps on {marks} marks");
                Assert.True(100 * echoes >= leastEchoes * leaps, $"{skill}: {echoes} afterimages after {leaps} leaps");
                Assert.True(Sum(p => p.Hits[2]) * 2 >= leaps, $"{skill}: {Sum(p => p.Hits[2])} of {leaps} leaps hit");
            }
        }

        /// <summary>For the page (docs/design/STATS.md): RELAY_MATCHES=200. There he meets few people, so few marks.</summary>
        [Fact]
        public void Bots_play_him_in_the_jungle_too()
        {
            foreach (var skill in new[] { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong })
            {
                var played = Many(skill, 1);
                Say(skill, "jungle", played);
                Assert.True(played.Sum(p => p.Casts[0]) > 10 * Count);
            }
        }

        private void Say(BotSkill skill, string place, IReadOnlyList<Kit> played) =>
            _output.WriteLine($"{skill}, {place}, {Count} matches: won {played.Count(p => p.IsWon)}, casts {string.Join(" / ", Enumerable.Range(0, 4).Select(s => played.Sum(p => p.Casts[s])))}, "
                + $"hit a hero {string.Join(" / ", Enumerable.Range(0, 4).Select(s => played.Sum(p => p.Hits[s])))}, marks {played.Sum(p => p.Marks)}, kills {played.Sum(p => p.Kills)}, deaths {played.Sum(p => p.Deaths)}");

        private sealed class Kit
        {
            public readonly int[] Casts = new int[AbilitySlots.Count], Hits = new int[AbilitySlots.Count];
            public int Marks, Kills, Deaths;
            public bool IsWon;
        }

        /// <summary>He takes this place in one of two equal teams. He is on either side equally often.</summary>
        private static Kit[] Many(BotSkill skill, int place)
        {
            var usual = new[] { HeroSheet.Braum, HeroSheet.Jinwoo, HeroSheet.Kite };
            var his = usual.ToArray();
            his[place] = HeroSheet.Vex;
            var all = new Kit[Count];
            Parallel.For(0, Count, i =>
            {
                bool isBlue = i % 2 == 0;
                int me = (isBlue ? 0 : 3) + place + EntityIds.FirstHero;
                var kit = all[i] = new Kit();
                var slots = new Dictionary<int, int>();
                BotCrewSheet with = new("vex", skill, his), without = new("usual", skill, usual);
                var record = WholeMatch.Play((ulong)(From + i), isBlue ? with : without, isBlue ? without : with, (_, tick) =>
                {
                    foreach (var e in tick.Events)
                    {
                        if (e.SourceId != me) continue;
                        if (e.Kind == SimEventKind.Marked) kit.Marks++;
                        if (e.Kind == SimEventKind.CastStarted) kit.Casts[slots[e.CastId] = e.Amount]++;
                        if (e.Kind == SimEventKind.Damage && EntityIds.IsHero(e.TargetId) && slots.Remove(e.CastId, out int slot)) kit.Hits[slot]++;
                    }
                    kit.Kills += tick.Deaths.Count(d => d.Kind == UnitKind.Hero && d.KillerId == me);
                    kit.Deaths += tick.Deaths.Count(d => d.VictimId == me);
                });
                kit.IsWon = record.Winner == (isBlue ? Team.Blue : Team.Red);
            });
            return all;
        }
    }
}
