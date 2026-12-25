using System.Collections;
using System.Reflection;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Loop
{
    public class ZzGuardTests
    {
        /// <summary>Every list, also one that somebody adds later and no match of the tests ever fills.</summary>
        [Fact]
        public void Restart_empties_every_list()
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var world = TestWorlds.New();
            var tick = new TickData(world, OpenTerrain.Instance);
            var lists = typeof(TickData).GetProperties(all).Where(p => typeof(IList).IsAssignableFrom(p.PropertyType) && !p.PropertyType.IsArray).ToArray();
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
