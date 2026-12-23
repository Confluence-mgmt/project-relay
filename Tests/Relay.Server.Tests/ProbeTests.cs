using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Server.Tests
{
    public class ProbeTests
    {
        private readonly ITestOutputHelper _o;
        public ProbeTests(ITestOutputHelper o) => _o = o;

        [Fact]
        public void S1_same_bytes_whatever_he_buys_unseen_also_for_one_who_joins_later()
        {
            string[] Play(bool buys)
            {
                var rig = ScriptedUnits.Rig(new ScriptedUnits(), players: 2, hero: JinwooKit.Hero, economy: new EconomyStage());
                var blue = rig.Seated(0, true); var red = rig.Seated(3, true);
                Gold(rig.Host.World, 3);
                rig.Run(500);
                if (buys) red.Order(1, Verb.Buy, (int)ItemId.Slowheart); else red.Order(1, Verb.Stop, 0);
                rig.Run(500);
                var other = rig.Seated(1, true); // comes into the match later, on blue's side
                rig.Run(1500);
                Assert.Equal(buys, !rig.Host.World.Heroes[3].Bag.IsEmpty);
                return blue.Packets.Concat(other.Packets).Select(Convert.ToHexString).ToArray();
            }
            Assert.Equal(Play(false), Play(true));
        }

        [Fact]
        public void S2_dead_beside_blue_and_buys_health()
        {
            var units = new ScriptedUnits { EachTick = (w, t) => { if (w.Tick == 100) ScriptedUnits.Hit(w, t, 1, 4, 50_000); } };
            var rig = ScriptedUnits.Rig(units, players: 2, hero: JinwooKit.Hero, economy: new EconomyStage());
            var blue = rig.Seated(0, true); var red = rig.Seated(3, true); var world = rig.Host.World;
            Gold(world, 3);
            world.Heroes[0].Position = new Vec2(0, 26_000); world.Heroes[3].Position = new Vec2(5_000, 26_000);
            while (world.Tick < 130) rig.Run(5);
            Assert.False(world.Heroes[3].IsAlive);
            int before = blue.Views[^1].Find(4)?.MaxHp ?? -1;
            red.Order(1, Verb.Buy, (int)ItemId.Slowheart);
            rig.Run(400);
            int after = blue.Views[^1].Find(4)?.MaxHp ?? -1;
            _o.WriteLine($"max health of the dead red as blue is told: {before} then {after}");
            Assert.Equal(before, after);
        }
        static void Gold(WorldState w, int seat) => typeof(EconomyState).GetMethod("AddGold", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(w.EconomyMemory, new object[] { seat, 5000 });
    }
}
