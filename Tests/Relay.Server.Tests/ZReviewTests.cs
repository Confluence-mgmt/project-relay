using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Server.Tests
{
    public class ZReviewTests
    {
        private readonly ITestOutputHelper _out;
        public ZReviewTests(ITestOutputHelper o) => _out = o;


        // Whoever claims, in either team, with the other team at home in the fog
        [Theory]
        [InlineData(0, SmithLane.Upper)] [InlineData(0, SmithLane.Lower)] [InlineData(3, SmithLane.Upper)] [InlineData(3, SmithLane.Lower)]
        public void Anyone_can_ping(int seat, SmithLane lane)
        {
            var rig = ScriptedUnits.Rig(new ScriptedUnits(), players: 2);
            var c = new[] { 0, 3 }.ToDictionary(s => s, s => rig.Seated(s, acknowledges: true));
            var w = rig.Host.World;
            void Until(int t) { while (w.Tick < t) { rig.Run(5); Assert.True(rig.Host.State == HostState.Playing, string.Join("\n", rig.Log)); } }
            int q = 0;
            int sx = seat == 0 ? 1 : -1;
            foreach (int s in new[] { 0, 1 })
            {
                Until(4_650 + s * 240 - 40); w.Heroes[seat].Position = new Vec2(0, 5_000); Until(4_650 + s * 240);
                w.Heroes[seat].Abilities[(int)AbilitySlot.W] = new AbilityState(1, 0, 0);
                c[seat].Order(++q, Verb.CastW, x: sx * 1_000); rig.Run(200);
            }
            Assert.True(w.SmithMemory.IsKneeling);
            Until(w.Tick + 40); w.Heroes[seat].Position = new Vec2(0, 2_000);
            c[seat].Order(++q, Verb.Claim); rig.Run(200);
            c[seat].Order(++q, Verb.PingLane, target: (int)lane); rig.Run(200);
            _out.WriteLine($"refusals: {string.Join(",", c[seat].Received.OfType<OrderRefusedMessage>().Select(r => r.Reason))}");
            Assert.Equal(lane, Assert.Single(c[seat].Views[^1].Smith!.Claims).Ping);
        }

        // Six who do everything wildly near him, a whole match, replay the same, nobody dropped
        [Theory]
        [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)]
        public void Wild(int seed)
        {
            var random = new RandomStream((ulong)seed, "wild");
            var rig = new HostRig(new MatchSettings { MatchId = 7, StartPlayers = 6, Map = MatchMaps.FullCrossroads });
            var clients = Enumerable.Range(0, 6).Select(s => rig.Seated(s, acknowledges: true)).ToArray();
            var w = rig.Host.World;
            var next = new int[6]; var seq = new int[6];
            var kinds = new Dictionary<SmithEventKind, int>(); var last = new int[6]; int most = 0; var truth = new int[6];
            var first = new bool[6];
            while (rig.Host.State == HostState.Playing && w.Tick < 17_000)
            {
                rig.Run(33);
                for (int s = 0; s < 6; s++)
                {
                    var c = clients[s];
                    foreach (var p in c.Packets) most = Math.Max(most, p.Length);
                    foreach (var m in c.Received.OfType<SmithEventMessage>())
                    {
                        if (last[s] >= 0) Assert.Equal(last[s] + 1, m.Number);
                        last[s] = m.Number; if (s == 0) kinds[m.Kind] = kinds.GetValueOrDefault(m.Kind) + 1;
                    }
                    c.Received.Clear(); c.Packets.Clear(); if (c.Views.Count > 400) c.Views.RemoveRange(0, 200);
                    if (w.Tick < next[s]) continue;
                    next[s] = w.Tick + 1 + random.Next(12);
                    var smith = w.SmithMemory;
                    if (smith.IsKneeling && Ranges.InRange(default, w.Heroes[s].Position, 3_000))
                    {
                        int r = random.Next(20);
                        if (r < 9) c.Order(++seq[s], Verb.Claim);
                        else if (r < 14) c.Order(++seq[s], Verb.PingLane, target: random.Next(5));
                        else if (r < 15) c.Order(++seq[s], Verb.LetGo);
                        else if (r < 16) c.Order(++seq[s], Verb.CastQ + random.Next(4), x: random.Next(200) - 100, y: 50);
                        continue;
                    }
                    var at = w.Heroes[s].Position;
                    int age = (w.Tick - 4_500 + 54_000) % 5_400;
                    int left = (150 - age % 240 + 240) % 240; // to the next strike
                    if (smith.IsHere && !smith.IsKneeling && at.LengthSquared < 81_000_000)
                    {
                        if (s % 2 == 1 && left is > 200 or 1) { c.Order(++seq[s], random.Next(5) == 0 ? Verb.LetGo : Verb.Claim); next[s] = w.Tick + 1 + random.Next(4); continue; }
                        if (left is > 1 and < 80) { next[s] = w.Tick + left - 1; continue; }
                        c.Order(++seq[s], left <= 1 ? Verb.CastW : Verb.Move, x: 1_000, y: s % 2 == 1 ? 1_000 + s * 300 : 2_000 + s * 1_000);
                    }
                    else c.Order(++seq[s], Verb.Move, x: random.Next(4_000) - 2_000, y: random.Next(4_000) - 2_000);
                }
            }
            _out.WriteLine($"tick {w.Tick} {rig.Host.State} most bytes {most} " + string.Join(" ", kinds.Select(k => $"{k.Key}:{k.Value}")));
            Assert.True(rig.Host.Result?.Outcome != MatchOutcome.Void, string.Join("\n", rig.Log));
            Assert.All(clients, c => Assert.False(c.IsClosed && rig.Host.State == HostState.Playing));
            var verdict = ReplayVerifier.Verify(rig.Host.ToReplay(), RulesVersion.Current, MatchMaps.FullCrossroads);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }

        // One leaves in the middle of a claim and comes back
        [Fact]
        public void Who_leaves_while_claiming()
        {
            var rig = ScriptedUnits.Rig(new ScriptedUnits(), players: 2);
            var a = rig.Seated(0, acknowledges: true); var b = rig.Seated(3, acknowledges: true);
            var w = rig.Host.World; int q = 0;
            void Until(int t) { while (w.Tick < t) rig.Run(5); }
            foreach (int s in new[] { 0, 1 })
            {
                Until(4_650 + s * 240 - 40); w.Heroes[0].Position = new Vec2(0, 5_000); Until(4_650 + s * 240);
                w.Heroes[0].Abilities[(int)AbilitySlot.W] = new AbilityState(1, 0, 0);
                a.Order(++q, Verb.CastW, x: 1_000); rig.Run(200);
            }
            Until(w.Tick + 40); w.Heroes[0].Position = new Vec2(0, 2_000);
            a.Order(++q, Verb.Claim); rig.Run(200);
            Assert.Single(w.SmithMemory.Claims);
            a.Channel.Close(); rig.Run(300);
            var again = rig.Seated(0, acknowledges: true);
            _out.WriteLine($"claims after leaving {w.SmithMemory.Claims.Count}, in view {again.Views[^1].Smith?.Claims.Count}");
            again.Order(1, Verb.LetGo); rig.Run(200);
            _out.WriteLine($"after LetGo {w.SmithMemory.Claims.Count}");
            again.Order(2, Verb.Claim); rig.Run(200);
            Assert.Single(w.SmithMemory.Claims);
        }
    }
}
