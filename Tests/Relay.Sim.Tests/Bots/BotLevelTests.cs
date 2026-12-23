using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Bots
{
    // Whole matches on the real map. RELAY_MATCHES=200 plays as many as the ticket asks for (scripts/remote.sh), RELAY_FROM=81000 others than
    // these, which were looked at while the levels were set.
    public class BotLevelTests
    {
        private static readonly int Count = int.TryParse(Environment.GetEnvironmentVariable("RELAY_MATCHES"), out int count) ? count : 8;
        private static readonly int From = int.TryParse(Environment.GetEnvironmentVariable("RELAY_FROM"), out int from) ? from : 970;
        private static readonly HeroDef[] Usual = { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero };

        private readonly ITestOutputHelper _output;

        public BotLevelTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void Beginner_can_be_beaten()
        {
            // Two steady players in the lanes and a beginner bot in the jungle, against three beginner bots.
            var played = Many(BotSkill.Beginner, BotSkill.Beginner, 0, 2);
            int won = played.Count(m => m.Winner == Team.Blue), kills = played.Sum(m => m.Deaths[3] + m.Deaths[4] + m.Deaths[5]), deaths = played.Sum(m => m.Deaths[0] + m.Deaths[2]);
            _output.WriteLine($"won {won} of {Count}, {kills} foes died and {deaths} of the two");
            Assert.True(won * 100 >= Count * (Count < 40 ? 50 : 65), $"won {won} of {Count}"); // 30 of 40 when it was set
            Assert.True(Count < 40 ? kills * 4 >= deaths * 3 : kills > deaths, $"{kills} to {deaths}"); // 1,312 to 1,171 in 200 matches

            // One alone in a lane, two beginners on his side.
            var alone = Many(BotSkill.Beginner, BotSkill.Beginner, 0);
            int foe = alone.Sum(m => m.Deaths[3]), own = alone.Sum(m => m.Deaths[0]);
            _output.WriteLine($"alone: the bot of his lane died {foe} times and he {own}");
            Assert.True(Count < 40 ? foe * 3 >= own * 2 : foe * 10 >= own * 9, $"{foe} to {own}");
        }

        [Fact]
        public void Mistakes_like_a_person()
        {
            var beginners = Many(BotSkill.Beginner, BotSkill.Beginner);
            var exact = Many(BotSkill.Exact, BotSkill.Exact);
            double Of(IReadOnlyList<Played> played, Func<Played, int> what) => played.Sum(what) / played.Sum(p => p.Ticks / 1_800.0) / 6; // a minute and bot
            void Say(string what, Func<Played, int> of) => _output.WriteLine($"{what,-34} beginner {Of(beginners, of):0.00}  exact {Of(exact, of):0.00}");
            Say("blows given up a minute", p => p.GivenUp);
            Say("buttons a minute", p => p.Casts);
            Say("deaths a minute", p => p.Deaths.Sum());
            Say("last hits a minute", p => p.LastHits);

            // What one sees: blows that never land, buttons that stay unused, minions that somebody else gets.
            Assert.True(Of(beginners, p => p.GivenUp) > 2 * Of(exact, p => p.GivenUp));
            Assert.True(Of(beginners, p => p.Casts) < 0.7 * Of(exact, p => p.Casts));
            Assert.True(Of(beginners, p => p.LastHits) < 0.7 * Of(exact, p => p.LastHits));
            Assert.All(beginners, p => Assert.True(p.Casts > 6 * 5));
        }

        [Fact]
        public void No_level_ever_stands_around()
        {
            foreach (var skill in new[] { BotSkill.Beginner, BotSkill.Casual, BotSkill.Regular, BotSkill.Strong })
            {
                var played = Many(skill, skill);
                _output.WriteLine($"{skill}: longest stand {played.Max(p => p.LongestStand)} ticks ({played.OrderBy(p => p.LongestStand).Last().StoodAt}), against a wall {played.Max(p => p.LongestStuck)} ({played.OrderBy(p => p.LongestStuck).Last().StuckAt})");
                Assert.True(played.Count(p => p.LongestStand > 5 * 30) * 20 <= Count, $"{skill}"); // one in twenty matches may have a longer rest
                Assert.All(played, p => Assert.InRange(p.LongestStand, 0, 7 * 30));
                Assert.All(played, p => Assert.InRange(p.LongestStuck, 0, 2 * 30));
            }
        }

        [Fact]
        public void Steps()
        {
            foreach (var (better, worse) in new[] { (BotSkill.Regular, BotSkill.Beginner), (BotSkill.Strong, BotSkill.Regular) })
            {
                int won = WonBy(better, worse);
                _output.WriteLine($"{better} beats {worse} {won} of {Count}");
                // Few matches can only show the direction. The ticket's step is 75 to 90 in 100, give or take what chance does to so many. Regular beats beginner more
                // often than that: a beginner who holds him to 90 also beats average people half of the time, and those come first (docs/design/BOTS.md).
                int least = Count < 100 ? 50 : 72, most = Count < 100 || worse == BotSkill.Beginner ? 100 : 95;
                Assert.InRange(100.0 * won / Count, least, most);
            }
        }

        [Fact]
        public void Every_step_holds() // T-120: casual is between beginner and regular
        {
            // Close to the beginner on purpose, so few matches cannot show it: 40 at least.
            int count = Math.Max(Count, 40), overBeginner = WonBy(BotSkill.Casual, BotSkill.Beginner, count), byRegular = WonBy(BotSkill.Regular, BotSkill.Casual, count);
            _output.WriteLine($"casual beats beginner {overBeginner} of {count}, regular beats casual {byRegular}");
            Assert.True(overBeginner * 2 > count, $"{overBeginner} of {count}");
            Assert.True(byRegular * 100 >= count * 75, $"{byRegular} of {count}");
        }

        [Fact]
        public void Every_step_is_smaller_mistakes()
        {
            var levels = new[] { BotSkill.Beginner, BotSkill.Casual, BotSkill.Regular, BotSkill.Strong, BotSkill.Exact };
            foreach (var mistake in new Func<BotSkill, int>[] { s => s.ThinkTicks, s => s.ReactionTicks, s => s.CommandGapTicks, s => s.LastHitErrorHp, s => s.AimErrorDegrees, s => -s.GuardPercent,
                s => -s.PressPercent, s => s.SlipPercent, s => s.FidgetPercent, s => s.NoticeTicks, s => s.HesitateTicks, s => -s.HomePercent, s => s.RestTicks, s => -s.PlanPercent, s => -s.LatePlanPercent, s => -s.SensePercent,
                s => -s.SmithPercent, s => s.SmithFromTicks })
                for (int i = 1; i < levels.Length; i++) Assert.True(mistake(levels[i]) <= mistake(levels[i - 1]));
            Assert.All(levels, l => Assert.Equal(0, l.ThinkTicks % BotCrew.PeriodTicks));
            Assert.Same(BotSkill.Exact, BotSkill.Find("exact"));
            Assert.Same(BotSkill.Casual, BotSkill.Find("casual"));
            Assert.Null(BotSkill.Find("unfair"));
        }

        private static int WonBy(BotSkill better, BotSkill worse, int? count = null)
        {
            int won = 0;
            Parallel.For(0, count ?? Count, i =>
            {
                bool isBlue = i % 2 == 0;
                var played = Play((ulong)(From + i), isBlue ? better : worse, isBlue ? worse : better, Array.Empty<int>());
                if (played.Winner == (isBlue ? Team.Blue : Team.Red)) Interlocked.Increment(ref won);
            });
            return won;
        }

        private static IReadOnlyList<Played> Many(BotSkill blue, BotSkill red, params int[] steady)
        {
            var all = new Played[Count];
            Parallel.For(0, Count, i => all[i] = Play((ulong)(From + i), blue, red, steady));
            return all;
        }

        private sealed class Played
        {
            public Team? Winner;
            public int Ticks, GivenUp, Casts, LastHits, LongestStand, LongestStuck;
            public string StuckAt = "", StoodAt = "";
            public readonly int[] Deaths = new int[6];
        }

        private static Played Play(ulong seed, BotSkill blue, BotSkill red, IReadOnlyList<int> steady)
        {
            var world = new WorldState(seed, Usual.Concat(Usual).ToArray());
            var simulation = new Simulation(world, TestField.Map);
            var players = steady.Select(s => new SteadyPlayer(s)).ToArray();
            var bots = new MatchBots(TestField.Map, Enumerable.Range(0, 6).Where(s => !steady.Contains(s))
                .Select(s => new BotPlayer(s, MatchBots.RoleOf(s), s < 3 ? blue : red, seed, $"p{s}")).ToArray());
            var played = new Played();
            var stands = new int[6];
            var stuck = new int[6];
            while (!world.IsOver && world.Tick <= MatchClock.DrawTick)
            {
                var orders = bots.Think(world).ToList();
                foreach (var player in players)
                    if (player.Play(world) is Command order) orders.Add(new StampedCommand(world.Tick, order));
                var before = world.Heroes.Select(h => h.Position).ToArray();
                var tick = simulation.Step(orders);

                // Not because somebody fell: his target still stands there.
                played.GivenUp += tick.Events.Count(e => e.Kind == SimEventKind.AttackCancelled && EntityIds.IsHero(e.SourceId) && world.Heroes[e.SourceId - 1].IsAlive
                    && world.TryFind(e.TargetId, out var target) && target.IsAlive);
                played.Casts += tick.Events.Count(e => e.Kind == SimEventKind.CastStarted);
                played.LastHits += tick.Deaths.Count(d => LaneNumbers.IsMinion(d.Kind) && EntityIds.IsHero(d.KillerId));
                foreach (var death in tick.Deaths)
                    if (death.Kind == UnitKind.Hero) played.Deaths[death.VictimId - EntityIds.FirstHero]++;
                foreach (var hero in world.Heroes)
                {
                    int s = hero.Seat;
                    bool isIdle = hero.IsAlive && hero.Position == before[s] && !hero.Windup.HasValue && !hero.Cast.HasValue && !hero.RecallStartTick.HasValue && !hero.Has(StatusKind.Stun)
                        && hero.Order != OrderKind.Attack && hero.Hp == hero.MaxHp | !AtHome(hero);
                    stands[s] = isIdle && world.Tick > 900 && world.Status == MatchStatus.Playing ? stands[s] + 1 : 0;
                    stuck[s] = isIdle && hero.MoveGoal.HasValue ? stuck[s] + 1 : 0;
                    if (steady.Contains(s)) continue;
                    string Where() => $"seed {seed}, tick {world.Tick}, seat {s} at {hero.Position}, {hero.Order}, wants {hero.MoveGoal}, {bots.Bots.Single(b => b.Seat == s).Mode?.GetType().Name}";
                    if (stands[s] > played.LongestStand) played.StoodAt = Where();
                    if (stuck[s] > played.LongestStuck) played.StuckAt = Where();
                    played.LongestStand = Math.Max(played.LongestStand, stands[s]);
                    played.LongestStuck = Math.Max(played.LongestStuck, stuck[s]);
                }
            }
            played.Ticks = world.Tick;
            played.Winner = world.Status switch { MatchStatus.BlueWins => Team.Blue, MatchStatus.RedWins => Team.Red, _ => null };
            return played;
        }

        private static bool AtHome(HeroState hero) => Ranges.InRange(hero.Position, TestField.Map.Field!.Fountain(hero.Team), 5_000);
    }
}
