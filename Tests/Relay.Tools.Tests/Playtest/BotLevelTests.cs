using Relay.Sim;
using Relay.Tools.Playtest;

namespace Relay.Tools.Tests.Playtests
{
    public class BotLevelTests
    {
        [Fact]
        public void Average_people_beat_the_beginner_and_fight_the_regular_as_equals()
        {
            // The average player of the playtest, three of him. scripts/playtest.sh plays 40 of each. Here a few show that nobody has turned the levels round.
            (int Won, int Kills, int Deaths) Play(string name, int count)
            {
                var table = Table.All(HeroSheet.All).Single(t => t.Name == name);
                var records = Enumerable.Range(9_800, count).AsParallel().Select(seed => table.Play(seed, new PersonProfile())).ToArray();
                return (records.Count(r => r.Winner == Team.Blue), records.Sum(r => r.Kills.Take(3).Sum()), records.Sum(r => Enumerable.Range(0, 3).Sum(r.DeathsOf)));
            }
            var beginner = Play("team-beginner", 24);
            // They win 64 of 100 (160 matches with relay-1.42, 67 with 1.37). With 8 matches and 5 to win, chance alone decided three times in ten. Half of 24 is a fair line.
            Assert.True(beginner.Won >= 12, $"{beginner}");
            Assert.True(beginner.Kills > beginner.Deaths, $"{beginner}");
            var regular = Play("team-regular", 8);
            Assert.True(regular.Kills * 10 >= regular.Deaths * 7, $"{regular}");
        }
    }
}
