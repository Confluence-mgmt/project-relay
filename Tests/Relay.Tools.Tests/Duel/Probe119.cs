using Relay.Client;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using System.Net;

namespace Relay.Tools.Tests
{
    /// <summary>
    /// The real server and the real client: he holds F at the Smith, and his connection goes. Nobody claims who is not there (SPEC sections 10 and 22), and
    /// whoever is there can still claim.
    /// </summary>
    public class Probe119(Xunit.Abstractions.ITestOutputHelper o)
    {
        private const ulong MatchId = 7;

        /// <summary>The Smith has come some ticks ago, and his next strike is far away.</summary>
        private const int Kneels = 4_520;

        public enum Loss
        {
            /// <summary>He leaves, and the server hears it.</summary>
            Closed,

            /// <summary>The cable is out. His game goes on and notices nothing yet.</summary>
            Cut,

            /// <summary>The window is gone, without a word to anyone.</summary>
            Killed,
        }

        private sealed class Player
        {
            public Player(MatchHost host, int seat, LinkConditions? link, Action<IChannel>? late = null)
            {
                var (near, far) = MemoryChannel.CreatePair(link ?? LinkConditions.Perfect, (ulong)seat + 1);
                (late ?? host.Add)(far);
                Wire = new Wire(near);
                Client = new MatchClient(Wire, MatchId, seat);
            }

            public Wire Wire { get; }
            public MatchClient Client { get; }
            public bool IsKilled { get; set; }
        }

        /// <summary>Nothing gets through while it is cut, not even what the channel itself says.</summary>
        private sealed class Wire : IChannel
        {
            private readonly IChannel _inner;
            public Wire(IChannel inner) => _inner = inner;
            public bool IsCut { get; set; }
            public ChannelState State => _inner.State;
            public ChannelCloseReason CloseReason => _inner.CloseReason;
            public void Close() => _inner.Close();
            public void Dispose() => _inner.Dispose();
            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> bytes) => IsCut ? ChannelSendResult.Accepted : _inner.Send(lane, bytes);
            public bool TryReceive(out ChannelMessage message) => _inner.TryReceive(out message);

            public void Poll(long nowMs)
            {
                if (!IsCut) _inner.Poll(nowMs);
            }
        }

        /// <summary>Blue and red beside the kneeling Smith, everybody else at home.</summary>
        private sealed class Pit
        {
            private readonly List<Player> _players = new();
            private long _now;

            public Pit(LinkConditions? link = null, BotSkill? bots = null)
            {
                Host = new MatchHost(new MatchSettings { MatchId = MatchId, StartPlayers = 2, Map = MatchMaps.FullCrossroads, Bots = bots }, Log.Add);
                Blue = Add(0, link);
                Red = Add(3);
                while (World.Tick < Kneels) Run(100);
                PlacedAt = World.Tick;
                foreach (int seat in new[] { 0, 3 })
                {
                    World.Heroes[seat].Position = new Vec2(0, seat == 0 ? 2_000 : -2_000);
                    World.Heroes[seat].ImmuneEndTick = 99_999;
                }
                World.SmithMemory = Kneeling();
                Run(300);
                Assert.True(Blue.Client.State.Newest!.Smith!.IsKneeling);
            }

            public MatchHost Host { get; }
            public List<string> Log { get; } = new();
            public WorldState World => Host.World;
            public Player Blue { get; }
            public Player Red { get; }

            /// <summary>What everybody hears of him.</summary>
            public List<SmithEventMessage> Heard { get; } = new();

            public IEnumerable<int> Claiming => World.SmithMemory.Claims.Select(c => c.HeroId);

            /// <summary>Another try at the seat.</summary>
            public Player Add(int seat, LinkConditions? link = null)
            {
                var player = new Player(Host, seat, link);
                _players.Add(player);
                return player;
            }

            public Dictionary<int, SmithState> Tampered { get; } = new();
            public int Stall { get; set; }
            /// <summary>The recording on a fresh simulation, with the same hand in the world at the same moment.</summary>
            public string Replayed(Action<int, WorldState>? more = null)
            {
                var replay = Host.ToReplay(); var sim = new Simulation(replay.Seed, replay.HeroDefs, MatchMaps.FullCrossroads.Map); int i = 0;
                while (sim.World.Tick < replay.FinalTick)
                {
                    if (sim.World.Tick == PlacedAt) { foreach (int seat in new[] { 0, 3 }) { sim.World.Heroes[seat].Position = new Vec2(0, seat == 0 ? 2_000 : -2_000); sim.World.Heroes[seat].ImmuneEndTick = 99_999; } sim.World.SmithMemory = Kneeling(); }
                    more?.Invoke(sim.World.Tick, sim.World);
                    var now = new List<StampedCommand>(); while (i < replay.Commands.Count && replay.Commands[i].ReadTick == sim.World.Tick) now.Add(replay.Commands[i++].Stamped);
                    sim.Step(now);
                }
                ulong Of(WorldState w) { var h = new StateHasher(); w.WriteTo(h); return h.Checksum; }
                return $"replay {(Of(sim.World) == Of(World) ? "SAME" : "DIFFERENT")} on tick {World.Tick}";
            }
            public int PlacedAt;
            public void Run(int ms)
            {
                for (long end = _now + ms; _now < end;)
                {
                    _now += 5;
                    foreach (var player in _players) if (!player.IsKilled) player.Client.Update(_now);
                    if (Stall > 0) Stall -= 5; else Host.Advance(_now);
                    while (_players.Count > 1 && _players[1].Client.State.TryTakeSmithEvent(out var said)) Heard.Add(said!);
                }
                Assert.True(Host.State is HostState.Waiting or HostState.Playing, string.Join("\n", Log));
            }

            public void Lose(Loss how)
            {
                if (how == Loss.Closed) Blue.Client.Close();
                else if (how == Loss.Cut) Blue.Wire.IsCut = true;
                else Blue.IsKilled = true;
            }

            /// <summary>By his own rules: he comes, strikes twice, and hero 2 blocks both.</summary>
            public static SmithState Kneeling()
            {
                var state = new SmithState();
                var heroes = new[] { new SmithHero(2, Team.Blue, new Vec2(0, 5_000), true) };
                for (int tick = 4_500; !state.IsKneeling; tick++)
                {
                    state = state.Strike(tick, heroes).Next;
                    if (state.WaveIsOpen) state = state.Block(tick, 2, heroes[0].Place, Direction.From(new Vec2(0, 1))).Next;
                }
                // The return to come belongs to those strikes.
                return state.Strike(state.Return!.Value.LeaveTick, heroes).Next;
            }
        }


        static string Say(Pit p) => p.Heard.Count == 0 ? "nothing" : $"{p.Heard[^1].Kind} hero {p.Heard[^1].HeroId} {p.Heard[^1].ClaimBreak}";
        [Fact] public void A_HiccupLength()
        {
            foreach (var (name, link) in new (string, LinkConditions?)[] { ("perfect", null), ("70 ms, 20 jitter, 10% loss", new LinkConditions(delayMs: 70, jitterMs: 20, lossPerThousand: 100, reorderPerThousand: 50)) })
            foreach (int gap in new[] { 100, 300, 400, 450, 500, 550, 700 }) { var p = new Pit(link); p.Blue.Client.Claim(); p.Run(600); p.Lose(Loss.Cut); p.Run(gap); p.Blue.Wire.IsCut = false; p.Run(2_000); o.WriteLine($"{name}, gap {gap}: {Say(p)}"); }
        }
        [Fact] public void B_BadLines()
        {
            foreach (int loss in new[] { 100, 200, 300, 500 }) { int ok = 0; for (int i = 0; i < 12; i++) { var p = new Pit(new LinkConditions(delayMs: 60 + i, jitterMs: 30, lossPerThousand: loss, reorderPerThousand: 50)); p.Run(i * 40); p.Blue.Client.Claim(); p.Run(3_500); if (p.Heard.Any(e => e.Kind == SmithEventKind.Claimed && e.HeroId == 1)) ok++; } o.WriteLine($"loss {loss / 10}%: {ok} of 12 claims done"); }
        }
        [Fact] public void C_ServerStall()
        {
            foreach (int stall in new[] { 200, 330, 500, 900, 3000 }) foreach (int gap in new[] { 0, 200 }) { var p = new Pit(); p.Blue.Client.Claim(); p.Run(600); if (gap > 0) { p.Lose(Loss.Cut); p.Run(gap); p.Blue.Wire.IsCut = false; } p.Stall = stall; p.Run(stall + 2_500); o.WriteLine($"server stands {stall} ms, line cut {gap} ms before: {Say(p)}"); }
        }
        [Fact] public void D_WindowHangs() { foreach (int gap in new[] { 300, 600 }) { var p = new Pit(); p.Blue.Client.Claim(); p.Run(600); p.Blue.IsKilled = true; p.Run(gap); p.Blue.IsKilled = false; p.Run(2_000); o.WriteLine($"window hangs {gap}: {Say(p)}"); } }
        [Fact] public void E_BackAtOnce()
        {
            foreach (int wait in new[] { 0, 5, 10, 20, 30, 35, 40, 70 })
            {
                var p = new Pit(); p.Blue.Client.Claim(); p.Run(600); p.Lose(Loss.Closed); p.Run(wait); var again = p.Add(0); p.Run(300);
                string now = p.Claiming.Any() ? "claim STILL RUNS" : "claim over"; p.Run(2_200); o.WriteLine($"back after {wait} ms: {again.Client.Status} {again.Client.State.JoinRefusal}, {now}, at the end {Say(p)}");
            }
        }
        [Fact] public void E2_SameBeat() // the server hears the end of the old one and the join of the new one on one tick
        {
            var p = new Pit(); p.Blue.Client.Claim(); p.Run(600); p.Stall = 100; p.Run(10); p.Blue.Client.Close(); p.Run(20); var again = p.Add(0); p.Run(500);
            string now = p.Claiming.Any() ? "claim STILL RUNS" : "claim over"; p.Run(2_000); o.WriteLine($"{again.Client.Status} {again.Client.State.JoinRefusal}: {now}, he never pressed F, end: {Say(p)}; {p.Replayed()}");
        }
        [Theory] [InlineData(Loss.Closed)] [InlineData(Loss.Cut)] [InlineData(Loss.Killed)] public void F_Moments(Loss how)
        {
            foreach (int at in new[] { 35, 200, 1000, 1400, 1550, 1700, 1900, 1960 }) { var p = new Pit(bots: BotSkill.Regular); p.Blue.Client.Claim(); p.Run(at); p.Lose(how); p.Run(12_000); o.WriteLine($"{how} {at} ms into it: {string.Join(" ", p.Heard.Select(e => e.Kind + ":" + e.HeroId))}; lost orders {p.Host.ToReplay().Commands.Count(c => c.Stamped.Command.Seat == 0 && c.Stamped.Command.Verb == Verb.LetGo)}, bot {p.Host.BotSeats[0]}; {p.Replayed()}"); }
        }
        [Fact] public void G_Both() // both teams claim, one is lost
        { var p = new Pit(); p.Blue.Client.Claim(); p.Run(300); p.Red.Client.Claim(); p.Run(300); o.WriteLine("claiming " + string.Join(",", p.Claiming)); p.Lose(Loss.Killed); p.Run(3000); o.WriteLine(string.Join(" ", p.Heard.Select(e => e.Kind + ":" + e.HeroId + ":" + e.ClaimBreak)) + "; " + p.Replayed()); }
        [Fact] public void H_Numbers() // lost and heard again three times: orders and refusals keep their numbers
        {
            var p = new Pit(); for (int i = 0; i < 3; i++) { p.Blue.Client.Claim(); p.Run(400); int n = p.Claiming.Count(); p.Lose(Loss.Cut); p.Run(800); int m = p.Claiming.Count(); p.Blue.Client.LetGo(); p.Run(70); p.Blue.Wire.IsCut = false; p.Run(300); o.WriteLine($"round {i}: claims {n} then {m}, client's last {p.Blue.Client.State.Newest!.LastSequence}"); }
            p.Blue.Client.Move(new Vec2(300_000, 0)); p.Run(300); bool r = p.Blue.Client.State.TryTakeRefusal(out var no); o.WriteLine($"refusal {r} number {no?.Sequence} {no?.Reason}, last {p.Blue.Client.State.Newest!.LastSequence}"); p.Blue.Client.Claim(); p.Run(2_400); o.WriteLine($"{Say(p)}; {p.Replayed()}");
        }
        [Fact] public void I_RealSockets()
        {
            foreach (var how in new[] { "calm", "window killed", "closed" })
            {
                var host = new MatchHost(new MatchSettings { MatchId = MatchId, StartPlayers = 2, Map = MatchMaps.FullCrossroads }); using var l = new UdpDevListener(new IPEndPoint(IPAddress.Loopback, 0)); var ch = new[] { UdpDevChannel.Connect(l.LocalEndPoint), UdpDevChannel.Connect(l.LocalEndPoint) }; var c = new[] { new MatchClient(ch[0], MatchId, 0), new MatchClient(ch[1], MatchId, 3) }; long now = 0; bool dead = false; var said = new List<string>();
                void Run(int ms) { for (long e = now + ms; now < e;) { now += 5; if (!dead) c[0].Update(now); c[1].Update(now); while (l.TryAccept(out var n)) host.Add(n); host.Advance(now); while (c[1].State.TryTakeSmithEvent(out var x)) said.Add($"{x!.Kind}:{x.HeroId}:{x.ClaimBreak}"); } }
                Run(500); while (host.World.Tick < Kneels) Run(100); host.World.Heroes[0].Position = new Vec2(0, 2_000); host.World.Heroes[3].Position = new Vec2(0, -2_000); foreach (int s in new[] { 0, 3 }) host.World.Heroes[s].ImmuneEndTick = 99_999; host.World.SmithMemory = Pit.Kneeling(); Run(300);
                c[0].Claim(); Run(600); if (how == "closed") c[0].Close(); else dead = how != "calm"; Run(700); c[1].Claim(); Run(2_500); o.WriteLine($"sockets, {how}: {string.Join(" ", said)}"); foreach (var x in ch) x.Dispose();
            }
        }
    }
}
