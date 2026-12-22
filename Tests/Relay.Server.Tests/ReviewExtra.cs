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
        public ReviewExtra(ITestOutputHelper output) => _output = output;

        private static string Dump(MatchSnapshot m, bool all) => string.Join("\n", m.Units.Select(u => $"{u.Id} {u.Kind} {u.Team} {u.Camp} {u.Position} {u.Facing.X} {u.Facing.Y} {u.Hp} {u.Attack?.TargetId} {u.Attack?.LandTick} {u.Mode}"))
            + $"{m.Phase.Status} {m.Phase.RingHolder} {m.Phase.RingTicks} " + string.Join(";", m.Timers.Select(t => $"{t.CampId} {t.Kind} {t.ReturnTick}")) + string.Join(";", m.Returns.Select(t => $"{t.HeroId} {t.Tick}")) + (all ? m.Gold : 0);

        private static HostRig Real(int players, HeroDef[]? heroes = null) => new(new MatchSettings { MatchId = 7, StartPlayers = players, Map = MatchMaps.FullCrossroads, Heroes = heroes ?? Enumerable.Repeat(JinwooKit.Practice, 6).ToArray() });

        [Fact]
        public void Lost_late_doubled_and_rejoin()
        {
            var rig = Real(6);
            var bad = new LinkConditions(delayMs: 60, jitterMs: 60, lossPerThousand: 300, reorderPerThousand: 200);
            var clients = Enumerable.Range(0, 6).Select(s => { var c = rig.Connect(RawClient.JoinFor(s), s is 0 or 3 ? bad : null); c.Acknowledges = s != 1 && s != 4; return c; }).ToArray();
            var random = new RandomStream(4, "x");
            var seq = new int[6]; int rejoins = 0, compared = 0;
            var full = new Dictionary<(Team, int), string>();
            for (int i = 0; i < 1_500; i++)
            {
                rig.Run(50);
                for (int s = 0; s < 6; s++)
                {
                    if (clients[s].Channel.State != ChannelState.Open || clients[s].Views.Count == 0) continue;
                    if (random.Next(4) == 0) clients[s].Order(++seq[s], random.Next(3) == 0 ? Verb.CastQ + random.Next(4) : Verb.AttackTarget, target: random.Next(2) == 0 ? 101 + random.Next(80) : 14 - 3 * (s / 3), x: 1_000, y: 20);
                }
                if (i % 300 == 299)
                {
                    clients[0].Channel.Close(); rig.Run(500);
                    foreach (var v in clients[0].Views.Where(v => v.Tick > 0)) { if (full.TryGetValue((Team.Blue, v.Tick), out var f)) { Assert.Equal(f, Dump(v.Match!, false)); compared++; } }
                    clients[0] = rig.Connect(RawClient.JoinFor(0), bad); clients[0].Acknowledges = true; seq[0] = 0; rejoins++;
                }
                foreach (int s in new[] { 1, 4 }) foreach (var v in clients[s].Views.TakeLast(3)) full[(s == 1 ? Team.Blue : Team.Red, v.Tick)] = Dump(v.Match!, false);
            }
            foreach (int s in new[] { 2, 3, 5 }) foreach (var v in clients[s].Views.Where(v => v.Tick > 0)) if (full.TryGetValue((s < 3 ? Team.Blue : Team.Red, v.Tick), out var f)) { Assert.Equal(f, Dump(v.Match!, false)); compared++; }
            Assert.Equal(HostState.Playing, rig.Host.State);
            _output.WriteLine($"REPORT rejoin {rejoins}, compared {compared}, tick {rig.Host.World.Tick}");
            Assert.True(compared > 2_000, $"{compared}");
            var verdict = ReplayVerifier.Verify(rig.Host.ToReplay(), RulesVersion.Current, MatchMaps.FullCrossroads);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }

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
                Message m = random.Next(3) switch
                {
                    0 => new SnapshotAckMessage(random.Next(5) == 0 ? -1 : random.Next(3_000)),
                    1 => new CommandMessage(7, Enumerable.Range(0, 1 + random.Next(4)).Select(k => new CommandIntent(seq + k + 1, random.Next(100), Verb.AttackTarget, 101 + random.Next(65_000), 0, 0)).ToArray()),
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
        public void Fuzz_server_messages()
        {
            var rig = Real(6); var c = Enumerable.Range(0, 6).Select(s => rig.Connect(RawClient.JoinFor(s))).ToArray(); c[0].Acknowledges = true; c[1].Acknowledges = true;
            rig.Run(30_000);
            var packets = c[0].Packets.Concat(c[1].Packets).Where((_, i) => i % 5 == 0).ToArray(); var random = new RandomStream(2, "f"); int ok = 0, no = 0, applied = 0;
            var bases = c[0].Views.TakeLast(400).ToArray(); var buffer = new byte[MessageCodec.MaxMessageBytes];
            for (int i = 0; i < 1_000_000; i++)
            {
                var p = (byte[])packets[random.Next(packets.Length)].Clone();
                for (int k = 1 + random.Next(4); k > 0; k--) { int at = random.Next(4) == 0 ? random.Next(p.Length) : 4 + random.Next(p.Length - 4); p[at] = random.Next(2) == 0 ? (byte)(p[at] ^ 1 << random.Next(8)) : (byte)random.Next(256); }
                if (MessageCodec.Decode(p, MessageSender.Server, out var m) != MessageRefusal.None) { no++; continue; }
                ok++;
                Assert.Equal(MessageRefusal.None, MessageCodec.Encode(m!, buffer, out int length));
                Assert.True(buffer.AsSpan(0, length).SequenceEqual(p), $"{m!.Type} two ways {Convert.ToHexString(p)} {Convert.ToHexString(buffer, 0, length)}");
                if (m is SnapshotMessage { IsFull: false } d && bases.FirstOrDefault(b => b.Tick == d.BaseTick) is SnapshotMessage b) { var whole = d.ApplyTo(b); _ = whole.Match!.Units.Select(u => u.MaxHp).Sum(); applied++; }
            }
            _output.WriteLine($"REPORT fuzz ok {ok}, refused {no}, applied {applied}");
        }

        [Theory]
        [InlineData(300)]
        [InlineData(700)]
        public void Worst_size(int minions)
        {
            var random = new RandomStream(80, "w");
            var units = new ScriptedUnits
            {
                EachTick = (world, tick) =>
                {
                    // Half are unseen or dead, so that ids and targets are far from each other.
                    if (world.Tick % 60 == 0) foreach (var m in world.Minions.Where(_ => random.Next(3) != 0).ToArray()) ScriptedUnits.Hit(world, tick, 1, m.Id, 10_000);
                    for (int i = world.Minions.Length; i < minions; i++) ScriptedUnits.Spawn(world, (Team)random.Next(2), random.Next(14_000) - 7_000, random.Next(8_000) - 4_000, UnitKind.MeleeMinion + random.Next(3));
                    for (int i = 0; i < world.Minions.Length; i++)
                    {
                        world.Minions[i].Place = new Vec2(random.Next(14_000) - 7_000, random.Next(8_000) - 4_000);
                        world.Minions[i].Facing = Direction.From(new Vec2(random.Next(100) + 1, random.Next(100) - 50));
                        if (random.Next(3) == 0) tick.AddEvent(world, SimEventKind.AttackStarted, world.TakeCastId(), world.Minions[i].Id, world.Minions[random.Next(world.Minions.Length)].Id);
                    }
                },
            };
            var real = JinwooKit.Practice; var tough = new HeroDef(5_000_000, real.SpeedMmPerSec, real.RadiusMm, real.Basic, real.Q, real.W, real.E, real.R);
            var rig = ScriptedUnits.Rig(units, hero: tough); var clients = Enumerable.Range(0, 6).Select(s => rig.Seated(s, acknowledges: s % 2 == 0)).ToList();
            for (int s = 0; s < 6; s++) rig.Host.World.Heroes[s].Position = new Vec2(-5_000 + 2_000 * s, 1_000 * (s % 3));
            var seq = new int[6];
            for (int i = 0; i < 150; i++) { rig.Run(100); for (int s = 0; s < 6; s++) clients[s].Order(++seq[s], random.Next(2) == 0 ? Verb.CastQ + random.Next(4) : Verb.AttackTarget, target: s < 3 ? 4 : 1, x: 100, y: 5); }
            _output.WriteLine($"REPORT size {minions}: {clients.Max(c => c.Packets.Max(p => p.Length))} bytes, units {clients[0].Views[^1].Match!.Units.Count}, closed {clients.Count(c => c.IsClosed)}, {rig.Host.State}, per second {clients.Max(c => c.Packets.Sum(p => (long)p.Length)) * 1000 / rig.Now}, reliable others {clients.Max(c => c.Received.Count(m => m is not SnapshotMessage))} log {string.Join("/", rig.Log.TakeLast(2))}");
            Assert.Equal(HostState.Playing, rig.Host.State);
            Assert.All(clients, c => Assert.All(c.Packets, p => Assert.InRange(p.Length, 1, 1_100)));
        }

        [Theory]
        [InlineData("score")]
        [InlineData("ring")]
        [InlineData("draw")]
        public void Ends_for_real(string how)
        {
            var real = JinwooKit.Hero; var strong = new HeroDef(60_000, real.SpeedMmPerSec, real.RadiusMm, new BasicAttackDef(100, 2_000, 30, 6, 0), real.Q, real.W, real.E, real.R);
            var rig = Real(2, new[] { strong, real, real, real, real, real });
            var blue = rig.Seated(0, acknowledges: true); var red = rig.Seated(3, acknowledges: true); int seq = 0; int next = 0;
            var world = rig.Host.World;
            while (rig.Host.State == HostState.Playing && world.Tick <= MatchClock.DrawTick + 5)
            {
                rig.Run(500);
                foreach (var c in new[] { blue, red }) if (c.Views.Count > 400) { c.Views.RemoveRange(0, 200); c.Received.Clear(); c.Packets.Clear(); }
                if (world.Tick < next) continue; next = world.Tick + 60;
                if (how == "score" && world.Structures[4].State.Hp > 1_000) blue.Order(++seq, Verb.AttackTarget, target: 15);
                else if (how == "ring" && world.Tick > 26_500) blue.Order(++seq, Verb.Move, x: 0, y: 0);
                else blue.Order(++seq, Verb.Move, x: -66_000, y: 0);
            }
            rig.Run(2_000);
            var last = blue.Views[^1];
            _output.WriteLine($"REPORT end {how}: tick {world.Tick} {world.Status} {rig.Host.Result?.Outcome} {rig.Host.Result?.Reason}, told {blue.Finish?.Outcome} {blue.Finish?.Reason} {red.Finish?.Outcome}, view {last.Match!.Phase.Status} ring {last.Match.Phase.RingTicks}, hp {string.Join(' ', world.Structures.Select(s => s.State.Hp))} log {rig.Log[^1]}");
            var verdict = ReplayVerifier.Verify(rig.Host.ToReplay(), RulesVersion.Current, MatchMaps.FullCrossroads);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
            Assert.Equal(rig.Host.Result!.Outcome, blue.Finish!.Outcome);
        }
    }
}
