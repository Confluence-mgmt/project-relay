using Relay.Content;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Tools.Tests.Matches
{
    // Six bots on the real map, from 0:00 to the end. A match is some seconds of work, so the check plays a few of them and
    // RELAY_MATCHES=200 plays as many as the ticket asks for (scripts/remote.sh).
    public class WholeMatchTests
    {
        // 24 and not 8: a core falls in 32 of 100 of these matches (23 before the specs), and with 8 chance alone would say every fourth time that it is too rarely.
        private static readonly int Count = int.TryParse(Environment.GetEnvironmentVariable("RELAY_MATCHES"), out int count) ? count : 24;

        // Played once for all tests of matches.
        internal static readonly Lazy<IReadOnlyList<MatchRecord>> Records = new(() => MatchReport.Play(Count, 6_600, BotSkill.Regular, BotSkill.Regular));

        private readonly ITestOutputHelper _output;

        public WholeMatchTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void They_all_end()
        {
            var records = Records.Value;
            Assert.Equal(Count, records.Count);
            Assert.All(records, r => Assert.InRange(r.Ticks, 1, 28_800));
            // Half a minute and more of nothing by six bots would be a bot that is stuck.
            Assert.All(records.SelectMany(r => r.Orders.Select(o => (Orders: o, r.Ticks))), o => Assert.True(o.Orders > o.Ticks / 30 / 6, $"{o.Orders} orders in {o.Ticks} ticks"));
            int before = records.Count(r => r.Winner != null && r.Ticks < 28_800);
            _output.WriteLine($"{before} of {Count} have a winner before 16:00");
            Assert.True(before * 10 >= Count * 9);
            // They play: everybody farms, camps die, heroes die, and gates are hurt.
            Assert.All(records, r =>
            {
                // By the minute, because a match can be over after ten.
                int minutes = r.Ticks / 1_800;
                // Of 800 matches the worst had 1.3 a minute: a lane lost, some deaths, and a minute with the Smith. Below one he does nothing.
                Assert.All(new[] { 0, 2, 3, 5 }, seat => Assert.True(r.LastHits[seat] >= minutes, $"seat {seat} has {r.LastHits[seat]} last hits in {minutes} minutes"));
                // A jungler who fights and defends all the time may have 3 camps in 15 minutes: of 400 four had less than one in four minutes, the fewest
                // was one in seven. One who does nothing shows up here, and whether they farm at all in the average below.
                Assert.All(new[] { 1, 4 }, seat => Assert.True(r.Camps[seat] * 8 >= minutes, $"seat {seat} has {r.Camps[seat]} camps in {minutes} minutes"));
                Assert.True(r.Takedowns.Sum() >= 2);
                Assert.Contains(r.StructureHp, hp => hp != LaneNumbers.Of(UnitKind.Gate).MaxHp && hp != LaneNumbers.Of(UnitKind.Core).MaxHp);
            });
            // Two a minute is normal. In 800 matches 3 seats of 100 had less (T-124), before the Smith 1 or 2, so among 32 of them there is often one.
            var lanes = records.SelectMany(r => new[] { 0, 2, 3, 5 }.Select(seat => r.LastHits[seat] / (r.Ticks / 1_800.0))).ToArray();
            Assert.True(lanes.Count(a => a < 2) * 10 <= lanes.Length, $"{lanes.Count(a => a < 2)} of {lanes.Length} have less than two last hits a minute");
            Assert.True(lanes.Average() >= 2.5, $"{lanes.Average():0.0} last hits a minute");
            Assert.True(records.Average(r => (r.Camps[1] + r.Camps[4]) / 2.0) >= 6);
            // Equal teams end some of them themselves, and do not all wait for 15:00.
            Assert.InRange(records.Count(r => r.CoreFell) * 100 / Count, 25, 100);
        }

        [Fact]
        public void No_side_has_an_edge()
        {
            // The same match with the sides swapped goes the same way, down to the last coin and HP. So neither side can have an edge.
            for (int i = 0; i < Math.Max(2, Count / 10); i++)
            {
                MatchRecord one = Records.Value[i], two = WholeMatch.Play(one.Seed, one.Crews[1], one.Crews[0], isSwapped: true);
                Assert.Equal(one.Ticks, two.Ticks);
                Assert.Equal(one.Winner is Team w ? 1 - w : null, two.Winner);
                Assert.Equal(one.Gold.Select(Swapped), two.Gold);
                Assert.Equal(Swapped(one.LastHits.ToArray()), two.LastHits);
                Assert.Equal(Swapped(one.StructureHp.ToArray()), two.StructureHp);
            }

            // And over many matches blue wins about half: three times the usual spread of coin throws, in whole matches.
            int decided = Records.Value.Count(r => r.Winner != null), blue = Records.Value.Count(r => r.Winner == Team.Blue);
            _output.WriteLine($"blue won {blue} of {decided}");
            Assert.True((2 * blue - decided) * (2 * blue - decided) <= 9 * decided);

            static int[] Swapped(int[] bySide) => bySide.Skip(3).Concat(bySide.Take(3)).ToArray();
        }

        [Fact]
        public void The_same_seed_is_the_same_match()
        {
            MatchRecord first = Records.Value[0], again = WholeMatch.Play(first.Seed, first.Crews[0], first.Crews[1]);
            Assert.Equal(first.Checksum, again.Checksum);
            Assert.NotEqual(first.Checksum, Records.Value[2].Checksum);
        }

        /// <summary>T-131: bots buy items by themselves, and what those do happens in the match.</summary>
        [Fact]
        public void They_use_what_they_buy()
        {
            var heroes = new[] { HeroSheet.Braum, HeroSheet.Jinwoo, HeroSheet.Kite };
            ChoiceNode? left = new ChoiceNode(ChoiceSide.Left), right = new ChoiceNode(ChoiceSide.Right);
            var bought = new HashSet<ItemPassive>();
            int crits = 0, stings = 0, saved = 0, storms = 0;
            WholeMatch.Play(6_700, new BotCrewSheet("a", BotSkill.Regular, heroes, new[] { left, right, left }), new BotCrewSheet("b", BotSkill.Regular, heroes, new[] { right, left, right }), (simulation, tick) =>
            {
                crits += tick.Events.Count(e => (e.Flags & SimEventFlags.Crit) != 0);
                stings += tick.Events.Count(e => (e.Flags & SimEventFlags.Passive) != 0);
                saved += tick.Events.Count(e => e.Kind == SimEventKind.ShieldGained);
                foreach (var hero in simulation.World.Heroes)
                {
                    foreach (var passive in Enum.GetValues<ItemPassive>()) if (hero.Owned.Has(passive)) bought.Add(passive);
                    if (hero.Passives.StormStacks(simulation.World.Tick) == ItemTable.StormMostStacks) storms++;
                }
            });
            _output.WriteLine($"{string.Join(", ", bought)}: {crits} crits, {stings} hits by passives, {saved} shields, {storms} ticks of a full Storm");
            Assert.True(bought.Count >= 4 && crits > 5 && stings > 10 && saved > 0 && storms > 0, $"{string.Join(", ", bought)}: {crits} crits, {stings} hits by passives, {saved} shields, {storms} ticks of a full Storm");
        }

        [Fact]
        public void Stronger_wins()
        {
            // Far more than half, but not all: the hero and the rules are the same for both.
            Assert.InRange(WonBy(BotSkill.Strong, BotSkill.Beginner), 75, 100);
            if (Count < 60) return; // the smaller steps need more matches than the check has time for
            Assert.InRange(WonBy(BotSkill.Regular, BotSkill.Beginner), 60, 100);
            Assert.InRange(WonBy(BotSkill.Strong, BotSkill.Regular), 55, 95);
        }

        [Fact]
        public void A_tie_is_played_out_in_the_ring()
        {
            // Everybody sleeps until 14:40. Then both sides are still equal, and they go for the ring.
            var map = MatchMaps.FullCrossroads.Map;
            var simulation = new Simulation(3, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray(), map);
            var world = simulation.World;
            // A crew that reacts worse, or both do the same and nobody ever has the ring alone.
            var bots = new MatchBots(map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), s < 3 ? BotSkill.Strong : BotSkill.Beginner, 3, $"p{s}")).ToArray());
            bool overtime = false;
            while (!world.IsOver)
            {
                simulation.Step(world.Tick < 26_400 ? Array.Empty<StampedCommand>() : bots.Think(world));
                overtime |= world.Status == MatchStatus.Overtime;
                Assert.True(world.Tick <= 28_801);
            }
            Assert.True(overtime);
            Assert.NotEqual(MatchStatus.Draw, world.Status);
        }

        private int WonBy(BotSkill skill, BotSkill other)
        {
            var records = MatchReport.Play(Math.Max(8, Count), 6_600, skill, other);
            int won = records.Count(r => r.Winner is Team w && r.Crews[(int)w].Name == "a") * 100 / records.Count(r => r.Winner != null);
            _output.WriteLine($"{skill} against {other}: {won}%");
            return won;
        }
    }
}
