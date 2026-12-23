#if RELAY_DEV
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>
    /// The debug server: one match over the local-only network. The clock, the socket and the disk are here, and nowhere else.
    /// Exit code 0: the match has a result. 1: it is void, or something could not be opened or saved. 2: wrong options.
    /// </summary>
    internal static class DevServer
    {
        private const string Usage = "options: --port <0 to 65535, 0 picks one> --players <1 to 6> --ticks <limit> --match <id> --seed <number> --kit <real or practice> --map <duel or full> --bots beginner|regular|strong --heroes <3 names for both teams, or 6: jinwoo, braum, kite> --replay <file>";

        public static int Run(string[] args)
        {
            int port;
            string? replayPath;
            MatchHost host;
            try
            {
                host = new MatchHost(Read(args, out port, out replayPath), Say);
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException || e is OverflowException)
            {
                Console.Error.WriteLine($"relay-server: {e.Message}\n{Usage}");
                return 2;
            }

            UdpDevListener listener;
            try
            {
                listener = new UdpDevListener(new IPEndPoint(IPAddress.Loopback, port));
            }
            catch (SocketException e)
            {
                Console.Error.WriteLine($"relay-server: port {port} on this machine cannot be opened: {e.Message}");
                return 1;
            }
            Warm();
            using (listener) Play(host, listener);

            Say(host.Tally.FinalLine(host.World.Tick, host.World.Heroes.Select(h => h.Hp), host.Result!));
            foreach (var team in new[] { Team.Blue, Team.Red }) Say($"{KnownBy(team)}{host.FinalLineOf(team)}");
            if (replayPath != null && !Save(host, replayPath)) return 1;
            return host.Result!.Outcome == MatchOutcome.Void ? 1 : 0;
        }

        /// <summary>The match these options ask for.</summary>
        internal static MatchSettings Read(string[] args, out int port, out string? replayPath)
        {
            port = 47600;
            replayPath = null;
            ulong match = 1, seed = 1;
            int? players = null;
            int ticks = MatchReplay.MaxTicks;
            bool isPractice = false, isFull = false;
            BotSkill? bots = null;
            string? heroes = null;
            for (int i = 0; i < args.Length; i++)
            {
                string Value() => ++i < args.Length ? args[i] : throw new ArgumentException($"{args[^1]} needs a value.");
                switch (args[i])
                {
                    case "--port": port = Number(Value()); break;
                    case "--players": players = Number(Value()); break;
                    case "--ticks": ticks = Number(Value()); break;
                    case "--match": match = ulong.Parse(Value(), NumberStyles.None, CultureInfo.InvariantCulture); break;
                    case "--seed": seed = ulong.Parse(Value(), NumberStyles.None, CultureInfo.InvariantCulture); break;
                    case "--kit":
                        isPractice = Value() switch { "real" => false, "practice" => true, _ => throw new ArgumentException("A kit is real or practice.") };
                        break;
                    case "--map":
                        isFull = Value() switch { "duel" => false, "full" => true, _ => throw new ArgumentException("A map is duel or full.") };
                        break;
                    case "--bots": bots = BotSkill.Find(Value()) ?? throw new ArgumentException("Bots are beginner, regular or strong."); break;
                    case "--heroes": heroes = Value(); break;
                    case "--replay": replayPath = Value(); break;
                    case ParentWatch.Option: ParentWatch.Start(); break;
                    default: throw new ArgumentException($"Unknown option {args[i]}.");
                }
            }
            if (port > IPEndPoint.MaxPort) throw new ArgumentException("A port is 0 to 65535.");
            // With bots nobody has to wait for a second player.
            return new MatchSettings { MatchId = match, Seed = seed, StartPlayers = players ?? (bots == null ? 2 : 1), TickLimit = ticks, Bots = bots,
                Map = isFull ? MatchMaps.FullCrossroads : MatchMaps.Crossroads,
                Heroes = Lineup.Of(heroes ?? (bots == null ? "jinwoo,jinwoo,jinwoo" : Lineup.Usual), isPractice) };
        }

        private static long _jit; private static double _jitMs; private static int _gc;
        private static readonly System.Collections.Generic.List<string> Slow = new();
        private static int _over8, _over33;
        private static void Rev(int tick, int ticks, double ms)
        {
            long n = System.Runtime.JitInfo.GetCompiledMethodCount(true); double t = System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds; int g = GC.CollectionCount(0);
            if (ms > 8) _over8++; if (ms > 33) _over33++;
            if (ms > 15) Slow.Add($"tick {tick} ({ticks}): {ms:0} ms, {n - _jit} methods compiled on this thread in {t - _jitMs:0} ms, gc {g - _gc}");
            _jit = n; _jitMs = t; _gc = g;
        }

        private static void Warm()
        {
            string how = Environment.GetEnvironmentVariable("REV_WARM") ?? "", clean = "";
            var watch = Stopwatch.StartNew();
            int.TryParse(Environment.GetEnvironmentVariable("REV_TICKS") ?? "900", out int n);
            var settings = Read(new[] { "--map", "full", "--bots", "strong", "--seed", "99" }, out _, out _);
            if (how == "sim")
            {
                var sim = new Simulation(99, settings.Heroes, settings.Map!.Map);
                var bots = new BotSeats(settings.Map.Map, BotSkill.Strong, 99, _ => { });
                for (int i = 0; i < n; i++) sim.Step(bots.Think(sim.World, new bool[6]));
            }
            if (how == "host")
            {
                var host = new MatchHost(settings);
                var (client, server) = MemoryChannel.CreatePair(LinkConditions.Perfect, 1);
                host.Add(server);
                var buffer = new byte[MessageCodec.MaxMessageBytes];
                bool joined = false; int q = 0;
                void Send(Message m) { MessageCodec.Encode(m, buffer, out int l); client.Send(ChannelLane.Reliable, buffer.AsSpan(0, l)); }
                for (long now = 0; host.World.Tick < n; now += 17)
                {
                    client.Poll(now);
                    if (!joined && client.State == ChannelState.Open) { Send(new JoinMessage(GameVersion.Build, GameVersion.RulesHash, 1, SeatToken.For(0))); joined = true; }
                    while (client.TryReceive(out var m)) if (MessageCodec.Decode(m.Payload.Span, MessageSender.Server, out var r) == MessageRefusal.None && r is SnapshotMessage { IsFull: true } s) { Send(new SnapshotAckMessage(s.Tick)); Send(new CommandMessage(1, new[] { new CommandIntent(++q, 0, Verb.Move, 0, 0, 26_000) })); }
                    host.Advance(now);
                }
            }
            Say($"warm-up {how} {n}: {watch.ElapsedMilliseconds} ms{clean}");
        }

        private static void Play(MatchHost host, UdpDevListener listener)
        {
            bool stop = false;
            void OnSignal(PosixSignalContext context)
            {
                context.Cancel = true;
                Volatile.Write(ref stop, true);
            }
            using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnSignal);
            using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSignal);

            Say($"listening on {listener.LocalEndPoint}, this machine only. Ctrl+C stops it");
            var clock = Stopwatch.StartNew();
            var timing = new TickTiming();
            while (host.State != HostState.Done)
            {
                if (Volatile.Read(ref stop)) host.Stop();
                long start = clock.ElapsedTicks;
                while (listener.TryAccept(out var channel)) host.Add(channel);
                int ticks = host.Advance(clock.ElapsedMilliseconds);
                if (ticks > 0 && host.State == HostState.Playing) Rev(host.World.Tick, ticks, (clock.ElapsedTicks - start) * 1000.0 / Stopwatch.Frequency);
                if (ticks > 0) timing.Add(start, clock.ElapsedTicks, ticks, host.State == HostState.Playing);
                Thread.Sleep(1);
            }
            Say(timing.ToString()); foreach (var l in Slow) Say(l); Say($"over 8 ms: {_over8}, over 33 ms: {_over33}");
        }

        private static bool Save(MatchHost host, string path)
        {
            try
            {
                var full = Path.GetFullPath(path);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllBytes(full, host.ToReplay().ToBytes());
                Say($"replay saved to {full}");
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                Console.Error.WriteLine($"relay-server: the replay could not be saved: {e.Message}");
                return false;
            }
        }

        /// <summary>What the line begins with that says how the match ended for a team. The duel looks for it.</summary>
        private static string KnownBy(Team team) => $"{team.ToString().ToLowerInvariant()} knows ";

        private static int Number(string text) => int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);

        private static void Say(string line) => Console.Out.WriteLine(line);

        /// <summary>How long the work of a tick takes and how even the ticks come, while playing.</summary>
        private sealed class TickTiming
        {
            private long _calls, _ticks, _work, _worstWork, _worstGap, _lastStart = -1;

            public void Add(long start, long end, int ticks, bool isPlaying)
            {
                if (!isPlaying)
                {
                    _lastStart = -1;
                    return;
                }
                _calls++;
                _ticks += ticks;
                _work += end - start;
                _worstWork = Math.Max(_worstWork, end - start);
                if (_lastStart >= 0) _worstGap = Math.Max(_worstGap, start - _lastStart);
                _lastStart = start;
            }

            public override string ToString() => _calls == 0 ? "timing: no ticks played" : string.Create(CultureInfo.InvariantCulture,
                $"timing: {_ticks} ticks, work {Ms(_work) / _calls:0.000} ms on average and {Ms(_worstWork):0.000} ms at worst, longest gap {Ms(_worstGap):0.0} ms of 33.3");

            private static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;
        }
    }
}
#endif
