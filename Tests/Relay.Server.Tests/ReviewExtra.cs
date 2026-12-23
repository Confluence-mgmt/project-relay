using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Server.Tests
{
    public class ReviewExtra
    {
        private readonly ITestOutputHelper _output;
        private static Vec2 SpawnOf(int seat) => (Vec2)typeof(Crossroads).GetMethod("SpawnOf", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!.Invoke(null, new object[] { seat })!;
        public ReviewExtra(ITestOutputHelper output) => _output = output;

        private static string Dump(MatchSnapshot m, bool all) => string.Join("\n", m.Units.Select(u => $"{u.Id} {u.Kind} {u.Team} {u.Camp} {u.Position} {u.Facing.X} {u.Facing.Y} {u.Hp} {u.Attack?.TargetId} {u.Attack?.LandTick} {u.Mode}"))
            + $"{m.Phase.Status} {m.Phase.RingHolder} {m.Phase.RingTicks} " + string.Join(";", m.Timers.Select(t => $"{t.CampId} {t.Kind} {t.ReturnTick}")) + string.Join(";", m.Returns.Select(t => $"{t.HeroId} {t.Tick}")) + (all ? m.Gold : 0);

        private static HostRig Real(int players, HeroDef[]? heroes = null) => new(new MatchSettings { MatchId = 7, StartPlayers = players, Map = MatchMaps.FullCrossroads, Heroes = heroes ?? Enumerable.Repeat(JinwooKit.Practice, 6).ToArray() });

        [Fact]
        public void Hostile_bytes()
        {
            var rig = Real(3);
            var good = rig.Connect(RawClient.JoinFor(0)); good.Acknowledges = true;
            rig.Connect(RawClient.JoinFor(3)); rig.Connect(RawClient.JoinFor(4)); rig.Run(12_000);
            var random = new RandomStream(9, "h"); int sent = 0, dropped = 0;
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            RawClient? bad = null; int seq = 0;
            for (int i = 0; i < 60_000; i++)
            {
                if (bad == null || bad.IsClosed) { if (bad != null) { dropped++; rig.Clients.Remove(bad); } rig.Run(40); bad = rig.Connect(RawClient.JoinFor(5)); rig.Run(60); seq = 0; }
                Message m = random.Next(4) switch
                {
                    0 => new SnapshotAckMessage(random.Next(5) == 0 ? -1 : random.Next(3_000)),
                    1 => new CommandMessage(7, Enumerable.Range(0, 1 + random.Next(4)).Select(k => new CommandIntent(seq + k + 1, random.Next(100), Verb.AttackTarget, 101 + random.Next(65_000), 0, 0)).ToArray()),
                    2 => new CommandMessage(7, new[] { new CommandIntent(++seq, random.Next(100), Verb.Recall, random.Next(2) == 0 ? 0 : 1 + random.Next(6), random.Next(9_000), 5) }),
                    _ => new CommandMessage(7, new[] { new CommandIntent(++seq, 0, Verb.AttackTarget, random.Next(4) switch { 0 => 11 + random.Next(6), 1 => 21 + random.Next(6), 2 => 1 + random.Next(6), _ => 31 }, 0, 0) }),
                };
                if (MessageCodec.Encode(m, buffer, out int length) != MessageRefusal.None) continue;
                if (random.Next(3) == 0) for (int k = 1 + random.Next(3); k > 0; k--) buffer[random.Next(length)] = (byte)random.Next(256);
                bad.Channel.Send(ChannelLane.Unreliable, buffer.AsSpan(0, random.Next(20) == 0 ? 1 + random.Next(length) : length)); sent++;
                if (i % 12 == 0) rig.Run(35);
                if (good.Views.Count > 300) good.Views.RemoveRange(0, 100);
            }
            _output.WriteLine($"REPORT hostile {sent} sent, dropped {dropped}, state {rig.Host.State}, tick {rig.Host.World.Tick}, crash {rig.Log.Any(l => l.Contains("failed"))}, ex {string.Join("/", rig.Log.Where(l => l.Contains("Exception")).Distinct().Take(3))}");
            Assert.Equal(HostState.Playing, rig.Host.State); Assert.False(good.IsClosed);
            Assert.DoesNotContain(rig.Log, l => l.Contains("Exception"));
        }


        [Fact]
        public void Stop_and_press_every_tick()
        {
            var rig = Real(6); var clients = Enumerable.Range(0, 6).Select(s => { var c = rig.Connect(RawClient.JoinFor(s)); c.Acknowledges = true; return c; }).ToArray();
            rig.Run(1_000);
            for (int s = 0; s < 6; s++) rig.Host.World.Heroes[s].Position = new Vec2(s * 1_500 - 4_000, 0);
            foreach (var c in clients) { c.Packets.Clear(); c.Received.Clear(); }
            var seq = new int[6]; int last = 0;
            for (int i = 0; i < 6_000; i++) { rig.Run(5); if (rig.Host.World.Tick == last) continue; last = rig.Host.World.Tick;
                foreach (int s in new[] { 3, 4, 5 }) { clients[s].Order(++seq[s], Verb.Stop); clients[s].Order(++seq[s], Verb.Recall); } }
            _output.WriteLine($"REPORT spam: blue gets {clients[0].Packets.Sum(p => p.Length) / 30} B/s, {clients[0].Received.Count(m => m is AnnouncementMessage) / 30} announcements/s, closed {clients.Count(c => c.IsClosed)}, {rig.Host.State}");
            Assert.All(clients, c => Assert.False(c.IsClosed));
        }

        [Fact]
        public void A_friend_on_the_same_spot()
        {
            foreach (int me in new[] { 0, 3 })
            {
                var rig = Real(6); var clients = Enumerable.Range(0, 6).Select(s => rig.Connect(RawClient.JoinFor(s))).ToArray(); rig.Run(1_000);
                var w = rig.Host.World; w.Heroes[me].Position = new Vec2(me == 0 ? -40_000 : 40_000, 0); w.Heroes[me + 1].Position = SpawnOf(me);
                clients[me].Order(1, Verb.Recall); rig.Run(7_000);
                _output.WriteLine($"REPORT spot: {rig.Host.State} {w.Heroes[me].Position} {w.Heroes[me + 1].Position}");
                Assert.Equal(HostState.Playing, rig.Host.State);
            }
        }

        [Fact]
        public void Braum_may_go_home_after_a_perfect_block()
        {
            var w = new WorldState(1, Enumerable.Repeat(BraumKit.Hero, 6).ToArray());
            var units = new ScriptedUnits { EachTick = (world, tick) => { if (world.Tick == 53) ScriptedUnits.Hit(world, tick, 4, 1, 50); } };
            var sim = new Simulation(w, new StageSet { Lanes = units, Camps = units, Economy = units, Ending = units }, MatchMaps.FullCrossroads.Map);
            w.Heroes[0].Position = new Vec2(0, 0); w.Heroes[3].Position = new Vec2(1_500, 0); int seq = 0;
            TickData last = null!;
            while (w.Tick < 60)
            {
                var o = new List<StampedCommand>();
                if (w.Tick == 50) o.Add(new StampedCommand(50, new Command(0, ++seq, 0, Verb.CastW, 0, 1_000, 0)));
                if (w.Tick == 58) o.Add(new StampedCommand(58, new Command(0, ++seq, 0, Verb.Recall, 0, 0, 0)));
                last = sim.Step(o);
                if (w.Tick == 59) _output.WriteLine($"REPORT braum: hp {w.Heroes[0].Hp}, recall {w.Heroes[0].RecallStartTick}, refused {string.Join(',', last.CastRefusals.Select(r => r.Reason))}, cast {w.Heroes[0].Cast?.DashStopped}");
            }
            Assert.NotNull(w.Heroes[0].RecallStartTick);
        }
    }
}
