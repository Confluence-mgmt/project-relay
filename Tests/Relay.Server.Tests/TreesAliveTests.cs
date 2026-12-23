using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>The choice at 2:00 and 6:00 as players make it: over the line, and who may know of it when.</summary>
    public class TreesAliveTests
    {
        private const int SpecOpens = 3_600, SpecCounts = 4_050, UpgradeOpens = 10_800, UpgradeCounts = 11_250;
        private static readonly ChoiceNode Left = new(ChoiceSide.Left), Right = new(ChoiceSide.Right);

        private static ChoiceNode? Known(RawClient client, int seat) => client.Views[^1].Match!.Specs[seat].Node;

        private static (HostRig, RawClient Blue, RawClient Friend, RawClient Red) Start(HeroDef? hero = null)
        {
            var rig = ScriptedUnits.Rig(new ScriptedUnits(), players: 3, hero: hero);
            return (rig, rig.Seated(0, acknowledges: true), rig.Seated(1, acknowledges: false), rig.Seated(3, acknowledges: true));
        }

        private static void Until(HostRig rig, int tick)
        {
            while (rig.Host.World.Tick < tick)
            {
                rig.Run(5);
                Assert.True(rig.Host.State == HostState.Playing, string.Join("\n", rig.Log));
            }
        }

        [Fact]
        public void Chosen_and_secret()
        {
            var (rig, blue, friend, red) = Start();
            Until(rig, SpecOpens - 20);
            blue.Order(1, Verb.Choose, 2);
            rig.Run(200);
            blue.Order(2, Verb.Choose, 5);
            blue.Order(3, Verb.Choose, 4); // no upgrade yet
            rig.Run(800);
            Assert.Equal(new[] { (1, OrderRefusal.CannotChoose), (2, OrderRefusal.NoSuchChoice), (3, OrderRefusal.CannotChoose) }, blue.Received.OfType<OrderRefusedMessage>().Select(r => (r.Sequence, r.Reason)));
            Assert.Null(Known(blue, 0));

            // The numbers of the choices are those of heroes too. Nobody has to see hero 1 or 2 for it.
            red.Order(1, Verb.Choose, 2);
            blue.Order(4, Verb.Choose, 2);
            rig.Run(200);
            blue.Order(5, Verb.Choose, 1);
            rig.Run(200);
            Assert.Equal((5, OrderRefusal.CannotChoose), blue.Received.OfType<OrderRefusedMessage>().Select(r => (r.Sequence, r.Reason)).Last()); // it is final
            Assert.Equal((Right, Right, (ChoiceNode?)null), (Known(blue, 0), Known(friend, 0), Known(red, 0)));
            Assert.Equal((Right, (ChoiceNode?)null), (Known(red, 3), Known(blue, 3)));

            // Nobody of the other team hears of it before it counts, not even that something was chosen.
            Until(rig, SpecCounts - 10);
            Assert.Empty(red.Received.OfType<OrderRefusedMessage>());
            Assert.All(red.Views, v => Assert.Null(v.Match!.Specs[0].Node));
            Assert.All(blue.Views, v => Assert.Null(v.Match!.Specs[3].Node));
            Assert.All(red.Views, v => Assert.All(v.Heroes, h => Assert.Null(h.Node)));
            Until(rig, SpecCounts + 10);
            foreach (var client in new[] { blue, friend, red })
                Assert.Equal(new ChoiceNode?[] { Right, Left, Left, Right, Left, Left }, client.Views[^1].Match!.Specs.Select(s => s.Node));
            Assert.All(red.Views.Where(v => v.Match!.Specs[0].Node != null), v => Assert.True(v.Tick >= SpecCounts));
            Assert.Equal(Right, blue.Views[^1].Find(1)!.Value.Node);

            // The upgrades. Whoever comes late knows what everybody on his side knows.
            Until(rig, UpgradeOpens + 5);
            blue.Order(6, Verb.Choose, 4);
            rig.Run(300);
            Assert.Equal((new ChoiceNode(ChoiceSide.Right, ChoiceSide.Right), Right), (Known(friend, 0), Known(red, 0)));
            var late = rig.Seated(2, acknowledges: true);
            Assert.Equal((new ChoiceNode(ChoiceSide.Right, ChoiceSide.Right), Right), (Known(late, 0), Known(late, 3)));
            var lateRed = rig.Seated(4, acknowledges: true);
            Assert.Equal(Right, Known(lateRed, 0));
            Until(rig, UpgradeCounts + 10);
            Assert.Equal(new ChoiceNode(ChoiceSide.Right, ChoiceSide.Right), Known(lateRed, 0));
            Assert.All(red.Views.Where(v => v.Match!.Specs[0].Node?.Upgrade != null), v => Assert.True(v.Tick >= UpgradeCounts));
            Assert.Equal(new HeroSpec(SpecId.KillingBlow, UpgradeId.Next), rig.Host.World.Heroes[0].Spec);
        }

        [Fact]
        public void The_dead_choose_too()
        {
            var (rig, blue, friend, _) = Start();
            Until(rig, SpecOpens + 5);
            rig.Host.World.Heroes[0].Hp = 0;
            blue.Order(1, Verb.Choose, 2);
            rig.Run(200);
            Assert.False(rig.Host.World.Heroes[0].IsAlive);
            Assert.Equal((Right, Right), (Known(blue, 0), Known(friend, 0)));
            Until(rig, SpecCounts + 1);
            Assert.Equal(SpecId.KillingBlow, rig.Host.World.Heroes[0].Spec.Spec);
        }

        [Fact]
        public void A_duel_has_no_choice()
        {
            var rig = new HostRig();
            var client = rig.Seat(0);
            client.Order(1, Verb.Choose, 1);
            rig.Run(300);
            Assert.Equal(OrderRefusal.UnknownVerb, Assert.Single(client.Received.OfType<OrderRefusedMessage>()).Reason);
        }

        /// <summary>The hunt is told to all, also when nobody sees her: kills are public.</summary>
        [Fact]
        public void The_hunt_is_public()
        {
            var (rig, blue, friend, red) = Start(KiteKit.Practice);
            var kite = rig.Host.World.Heroes[0];
            kite.Take(new HeroSpec(SpecId.Hunter), rig.Host.World.Tick);
            SpecRules.EndTick(kite.ForSpecs!.Value, new[] { 5 }, hasDied: false);
            rig.Run(200);
            Assert.Null(red.Views[^1].Find(1));
            foreach (var client in new[] { blue, friend, red })
            {
                var hunt = client.Views[^1].Match!.Specs[0];
                Assert.Equal((0, false, true, false), (hunt.HuntsFinished, hunt.HasHead(0), hunt.HasHead(1), hunt.HasHead(2)));
            }
        }
    }
}
