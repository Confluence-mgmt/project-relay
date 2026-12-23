using Relay.Content;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Client.Tests
{
    public class ReviewClient
    {
        private readonly ITestOutputHelper _o; public ReviewClient(ITestOutputHelper o) => _o = o;
        [Theory] [InlineData(20)] [InlineData(140)]
        public void Mashing_B(int ping)
        {
            var server = new SmallServer(ping, map: MatchMaps.FullCrossroads.Map, setUp: w => w.Heroes[0].Position = new Vec2(-50_000, 0));
            server.Run(1_000); int before = server.Own.Snaps; int n = 0;
            server.Run(8_000, () => { if (n++ % 7 == 0) server.Client.Recall(); });
            _o.WriteLine($"REPORT mash {ping}: at {server.Own.Position}, snaps {before} to {server.Own.Snaps}, corrections {string.Join(' ', server.Corrections.Select(c => $"{c.Tick}"))} faults {server.Own.Faults}");
            Assert.Equal((new Vec2(-68_000, 2_000), before), (server.Own.Position, server.Own.Snaps));
        }
    }
}
