using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    public class ServerNewsTests
    {
        /// <summary>Who took a hero down is public at once (ruling R115), also when nobody of the other team sees him.</summary>
        [Fact]
        public void The_taker_has_a_name()
        {
            var units = new ScriptedUnits
            {
                EachTick = (world, tick) =>
                {
                    if (world.Tick == 60) ScriptedUnits.Hit(world, tick, 1, 5, 100_000);
                    if (world.Tick == 70) ScriptedUnits.Hit(world, tick, 6, 2, 10);
                    if (world.Tick == 80) ScriptedUnits.Hit(world, tick, 16, 2, 100_000); // a gate has the last blow, and he who hurt him before gets the takedown
                    if (world.Tick == 90) ScriptedUnits.Hit(world, tick, 13, 6, 100_000); // nobody had a hand in it
                },
            };
            var rig = ScriptedUnits.Rig(units, players: 2, economy: new EconomyStage());
            var clients = new[] { 0, 3 }.Select(seat => rig.Seated(seat, acknowledges: true)).ToArray();
            while (rig.Host.World.Tick < 120) rig.Run(5);
            foreach (var client in clients)
            {
                Assert.Equal(new[] { (5, 1), (2, 6), (6, EntityIds.None) },
                    client.Received.OfType<AnnouncementMessage>().Where(a => a.Kind == MatchEventKind.HeroFell).Select(a => (a.UnitId, a.OtherId)));
            }
            Assert.Null(clients[1].Views[^1].Find(1));
        }
    }
}
