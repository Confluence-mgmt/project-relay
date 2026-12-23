using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Server.Tests
{
    public class ZReview
    {
        private readonly ITestOutputHelper _o;
        public ZReview(ITestOutputHelper o) => _o = o;
        static void Gold(WorldState w, int seat) => typeof(EconomyState).GetMethod("AddGold", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(w.EconomyMemory, new object[] { seat, 9000 });

        // blue sees the dead red; he buys, sells, takes back; blue looks away and back; another blue comes in between; both plays must be the same bytes for blue
        [Theory]
        [InlineData(true)] [InlineData(false)]
        public void Dead_and_shopping(bool hadSome)
        {
            (string[] Blue, string[] Late, int[] Max, int Own, string Kept) Play(bool buys)
            {
                var units = new ScriptedUnits { EachTick = (w, t) => { if (w.Tick == 100) ScriptedUnits.Hit(w, t, 1, 4, 50_000); } };
                var rig = ScriptedUnits.Rig(units, players: 2, hero: JinwooKit.Hero, economy: new EconomyStage());
                var blue = rig.Seated(0, true); var red = rig.Seated(3, true); var world = rig.Host.World; var mate = rig.Seated(4, true);
                Gold(world, 3);
                int q = 0;
                red.Order(++q, hadSome ? Verb.Buy : Verb.Stop, hadSome ? (int)ItemId.HeartStone : 0);
                while (world.Tick < 80) rig.Run(5);
                world.Heroes[0].Position = new Vec2(0, 26_000); world.Heroes[3].Position = new Vec2(5_000, 26_000);
                while (world.Tick < 130) rig.Run(5);
                Assert.False(world.Heroes[3].IsAlive);
                var max = new List<int>();
                void Say() => max.Add(blue.Views[^1].Find(4)?.MaxHp ?? -1);
                Say();
                red.Order(++q, buys ? Verb.Buy : Verb.Stop, buys ? (int)ItemId.Slowheart : 0); rig.Run(200); Say();
                int own = mate.Views[^1].Find(4)!.Value.MaxHp;
                Assert.Equal(world.Heroes[3].MaxHp, own); Assert.Equal(world.Heroes[3].MaxHp, red.Views[^1].Find(4)!.Value.MaxHp);
                var late = rig.Seated(1, true);
                world.Heroes[0].Position = new Vec2(-60_000, -26_000); rig.Run(400); Say();
                world.Heroes[0].Position = new Vec2(0, 26_000); rig.Run(300); Say();
                red.Order(++q, buys ? Verb.UndoTrade : Verb.Stop); rig.Run(200); Say();
                red.Order(++q, buys ? Verb.Buy : Verb.Stop, buys ? (int)ItemId.HeartStone : 0); rig.Run(200); Say();
                red.Order(++q, buys ? Verb.Sell : Verb.Stop, buys ? 1 : 0); rig.Run(200); Say();
                red.Order(++q, buys ? Verb.Buy : Verb.Stop, buys ? (int)ItemId.Slowheart : 0); rig.Run(200); Say();
                Assert.False(world.Heroes[3].IsAlive);
                var res = (blue.Packets.Select(Convert.ToHexString).ToArray(), late.Packets.Select(Convert.ToHexString).ToArray(), max.ToArray(), own, "");
                // back: whoever sees him then sees what he has
                while (!world.Heroes[3].IsAlive) rig.Run(5);
                rig.Run(100);
                world.Heroes[3].Position = new Vec2(3_000, 26_000); rig.Run(200);
                Assert.Equal((world.Heroes[3].MaxHp, true), (blue.Views[^1].Find(4)!.Value.MaxHp, blue.Views[^1].Find(4)!.Value.Hp > 0));
                Assert.True(rig.Host.State == HostState.Playing, string.Join("\n", rig.Log));
                return res;
            }
            var a = Play(false); var b = Play(true);
            _o.WriteLine($"blue is told {string.Join(" ", b.Max)}; own team {b.Own}; without buying {string.Join(" ", a.Max)}");
            Assert.Equal(a.Max, b.Max);
            Assert.Equal(a.Late, b.Late);
            Assert.Equal(a.Blue, b.Blue);
        }
    }
}
