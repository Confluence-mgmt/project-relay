using System.Collections;
using System.Reflection;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Loop
{
    /// <summary>T-144: used-again memory changes nothing that anybody can see.</summary>
    public class ReusedTickTests
    {
        private const int Ticks = 2_400;
        private static readonly int[] AllSeats = { 0, 1, 2, 3, 4, 5 };

        private static WorldState World(ulong seed)
        {
            var team = new[] { JinwooKit.Practice, BraumKit.Practice, KiteKit.Practice };
            return new WorldState(seed, team.Concat(team).ToArray());
        }

        /// <summary>
        /// Two matches take turns on the same stages and give their ticks back, and two others have everything for themselves. Every checksum is the same, and so is
        /// all that a tick says, whatever lists somebody adds to it later.
        /// </summary>
        [Fact]
        public void Nothing_of_an_earlier_tick_is_left()
        {
            var stages = new StageSet();
            var shared = new[] { 5UL, 6UL }.Select(seed => new Simulation(World(seed), stages, RealMap.Map) { IsTickReused = true }).ToArray();
            var alone = new[] { 5UL, 6UL }.Select(seed => new Simulation(World(seed), RealMap.Map)).ToArray();
            var scripts = new[] { 5UL, 6UL }.Select(seed => seed == 5 ? CommandScript.Random(seed, Ticks, AllSeats) : CommandScript.RandomWithCasts(seed, Ticks, AllSeats)).ToArray();
            var lists = typeof(TickData).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(p => typeof(IList).IsAssignableFrom(p.PropertyType)).ToArray();
            Assert.True(lists.Length > 12);
            var filled = new HashSet<string>();
            var first = shared.Select(_ => (TickData?)null).ToArray();
            int routes = 0;
            for (int t = 0; t < Ticks; t++)
                for (int m = 0; m < 2; m++)
                {
                    var tick = shared[m].Step(scripts[m][t]);
                    var expected = alone[m].Step(scripts[m][t]);
                    Assert.Same(first[m] ??= tick, tick);
                    Assert.Equal(TestWorlds.Checksum(alone[m].World), TestWorlds.Checksum(shared[m].World));
                    foreach (var list in lists)
                    {
                        // A hero in a list is the one of his own match.
                        string[] Said(TickData of) => ((IList)list.GetValue(of)!).Cast<object>().Select(o => o is ValueTuple<HeroState, Direction, DashDef> l ? $"{l.Item1.Seat} {l.Item2.X} {l.Item2.Y}" : Describe(o)).ToArray();
                        var (want, got) = (Said(expected), Said(tick));
                        Assert.True(want.SequenceEqual(got), $"{list.Name} on tick {t}: {string.Join(", ", want)} against {string.Join(", ", got)}");
                        if (want.Length > 0) filled.Add(list.Name);
                    }
                    routes += shared[m].World.Heroes.Count(h => h.Route.Length > 1);
                }
            Assert.Superset(new HashSet<string> { "Commands", "Hits", "Events", "Landing", "CastRefusals", "Rejections" }, filled);
            Assert.True(routes > 100);
        }

        /// <summary>Whoever adds a list to <see cref="TickData"/> has to empty it for the next tick too: otherwise the orders of one tick come again on every later one.</summary>
        [Fact]
        public void Every_list_is_emptied()
        {
            var simulation = new Simulation(World(5), RealMap.Map) { IsTickReused = true };
            var tick = simulation.Step(Array.Empty<StampedCommand>());
            var lists = typeof(TickData).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(List<>)).Select(p => (p.Name, List: (IList)p.GetValue(tick)!)).ToArray();
            Assert.True(lists.Length > 12);
            foreach (var (_, list) in lists)
            {
                var item = list.GetType().GetGenericArguments()[0];
                list.Add(item.IsValueType ? Activator.CreateInstance(item) : null);
            }
            Assert.Same(tick, simulation.Step(Array.Empty<StampedCommand>()));
            Assert.Empty(lists.Where(l => l.List.Count > 0).Select(l => l.Name));
        }

        private static string Describe(object said) => said.GetType().IsPrimitive ? $"{said}"
            : string.Join(" ", said.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(p => p.GetIndexParameters().Length == 0).Select(p => $"{p.GetValue(said)}"));

        /// <summary>A list that somebody adds to the tick and forgets in Restart would come back on every later tick.</summary>
        [Fact]
        public void Restart_empties_every_list()
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var world = TestWorlds.New();
            var tick = new TickData(world, OpenTerrain.Instance);
            var lists = typeof(TickData).GetProperties(all).Where(p => typeof(IList).IsAssignableFrom(p.PropertyType) && !p.PropertyType.IsArray).ToArray();
            Assert.NotEmpty(lists);
            foreach (var list in lists)
            {
                var item = list.PropertyType.GetGenericArguments()[0];
                ((IList)list.GetValue(tick)!).Add(item.IsValueType ? Activator.CreateInstance(item) : null);
            }
            typeof(TickData).GetMethod("Restart", all)!.Invoke(tick, new object[] { world, OpenTerrain.Instance });
            Assert.Empty(lists.Where(l => ((IList)l.GetValue(tick)!).Count > 0).Select(l => l.Name));
        }
    }
}
