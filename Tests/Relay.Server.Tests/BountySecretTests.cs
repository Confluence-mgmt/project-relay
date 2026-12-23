using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>The price on a hero (T-076) says how much gold he earned, and gold is nobody's business but its owner's.</summary>
    public class BountySecretTests
    {
        /// <summary>Out of sight one red hero earns himself a price and a rank. Blue gets the same bytes as if it had been another one.</summary>
        [Fact]
        public void The_other_team_gets_not_one_byte_of_it()
        {
            (string[] Blue, HostRig Rig) Play(bool farms)
            {
                var units = new ScriptedUnits
                {
                    EachTick = (world, tick) =>
                    {
                        if (world.Tick % 10 != 5) return;
                        int id = ScriptedUnits.Spawn(world, Team.Blue, 40_000, 10_000);
                        // The same minion dies on the same tick by a red hero whom blue does not see. Only which one is different.
                        ScriptedUnits.Hit(world, tick, farms ? 5 : 6, id, 5_000);
                    },
                };
                var rig = ScriptedUnits.Rig(units, economy: new EconomyStage());
                var clients = Enumerable.Range(0, 6).Select(seat => rig.Seated(seat, acknowledges: seat != 1)).ToList();
                while (rig.Host.World.Tick < 2_800) rig.Run(5); // farming alone makes a bounty slowly
                Assert.All(clients, c => Assert.False(c.IsClosed));
                return (clients.Take(3).SelectMany(c => c.Packets).Select(Convert.ToHexString).ToArray(), rig);
            }

            var quiet = Play(false);
            var busy = Play(true);
            Assert.True(quiet.Blue.Length > 3 * 300, $"{quiet.Blue.Length}");
            Assert.Equal(quiet.Blue, busy.Blue);

            // It proves something only if there was something to hide.
            var memory = busy.Rig.Host.World.EconomyMemory;
            Assert.True(memory.GoldOf(4) > quiet.Rig.Host.World.EconomyMemory.GoldOf(4) + 1_000);
            Assert.True(memory.BountyOf(4).ShownGold > quiet.Rig.Host.World.EconomyMemory.BountyOf(4).ShownGold, $"{memory.BountyOf(4).ShownGold}");
            Assert.True(busy.Rig.Host.World.Heroes[4].Level > 1);

            // He knows his own, and his team does not either.
            Assert.Equal(memory.GoldOf(4), busy.Rig.Clients[4].Views[^1].Match!.Gold);
            Assert.All(busy.Rig.Clients.Where((_, seat) => seat != 4), c => Assert.DoesNotContain(c.Received.OfType<AnnouncementMessage>(), a => a.Kind == MatchEventKind.GoldEarned && a.UnitId == 5));
            Assert.Equal(quiet.Rig.Clients[3].Views[^1].Match!.Gold, busy.Rig.Clients[3].Views[^1].Match!.Gold);
        }
    }
}
