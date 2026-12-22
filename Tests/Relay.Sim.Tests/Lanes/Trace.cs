using Relay.Sim;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Lanes
{
    public class Trace
    {
        readonly ITestOutputHelper _o; public Trace(ITestOutputHelper o) => _o = o;
        [Theory] [InlineData(false)] [InlineData(true)]
        public void Old(bool friends)
        {
            for (int seed = 0; seed < 150; seed++)
                foreach (var team in new[] { Team.Blue, Team.Red })
                {
                    var r = new Random(777_000 + seed * 13); int e = team == Team.Blue ? 1 : -1, enemy = team == Team.Blue ? 3 : 0, friend = 3 - enemy;
                    var m = new LaneMatch(onlyWavesOf: team); for (int o = 0; o < 6; o++) m.Hero(o, 0, 1_500 * o - 4_000);
                    var born = new Dictionary<int, int>(); int n = 0, f = 0; bool traced = false;
                    while (m.World.Tick < 6_500)
                    {
                        int now = m.World.Tick;
                        if (now < 4_000 && now % 250 == 0)
                        {
                            n = r.Next(4); f = friends ? r.Next(3) : 0;
                            for (int k = 0; k < 6; k++)
                            {
                                int seat = k < 3 ? enemy + k : friend + k - 3; bool here = k < 3 ? k < n : k - 3 < f; Vec2 p;
                                do p = new Vec2(-r.Next(41_000, 52_000), 26_000 + r.Next(-3_400, 3_400)); while (!TestField.Map.GridOf(500, 0).Fits(new Vec2(p.X * e, p.Y)));
                                if (r.Next(2) == 0) m.Hero(seat, here ? p.X * e : 0, here ? p.Y : 1_500 * seat - 4_000);
                                else m.Send(seat, Verb.Move, x: here ? p.X * e : 0, y: here ? p.Y : 1_500 * seat - 4_000);
                            }
                        }
                        else if (now < 4_000 && now % 70 == 0 && n > 0) m.Send(enemy + r.Next(n), Verb.Move, x: -r.Next(41_000, 52_000) * e, y: 26_000 + r.Next(-3_400, 3_400));
                        if (now == 4_000) for (int o = 0; o < 6; o++) m.Hero(o, 0, 1_500 * o - 4_000).Send(o, Verb.Stop);
                        m.Step();
                        foreach (var a in m.World.Minions) born.TryAdd(a.Id, now);
                        if (now < 5_400) continue;
                        var stay = m.World.Minions.Where(a => a.Lane == SmithLane.Upper && a.Place.X * e < -41_000 && born[a.Id] < 4_300).ToArray();
                        if (stay.Length == 0) break;
                        if (!traced) _o.WriteLine($"TT seed {seed} {team} friends {friends}");
                        traced = true;
                        if (now < 5_460) foreach (var a in stay) _o.WriteLine($"TT {now} {a.Id} from {a.StartPlace} to {a.Place} face {a.Facing.X},{a.Facing.Y} side {a.Path.Side} detour {a.Path.Detour} until {a.Path.DetourEndTick} wait {a.Path.WaitEndTick}");
                    }
                }
        }
    }
}
