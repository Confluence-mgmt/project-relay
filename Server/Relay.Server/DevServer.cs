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
            MatchSettings settings;
            MatchHost host;
            try
            {
                settings = Read(args, out port, out replayPath);
                host = new MatchHost(settings, Say);
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException || e is OverflowException)
            {
                Console.Error.WriteLine($"relay-server: {e.Message}\n{Usage}");
                return 2;
            }

            // Before the port is open, so nobody waits in a match that stutters.
            var watch = Stopwatch.StartNew();
            var tried = WarmStart.Play(settings);
            Say($"ready after {tried.World.Tick} ticks of trying out with {string.Join(' ', tried.World.Heroes.Select(h => HeroPicks.NameOf(h.Def)))} and {tried.BotSeats.Count(b => b)} bots, {watch.ElapsedMilliseconds} ms");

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
                Heroes = HeroPicks.Of(heroes ?? (bots == null ? "jinwoo,jinwoo,jinwoo" : HeroPicks.Usual), isPractice) };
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
                if (ticks > 0) timing.Add(start, clock.ElapsedTicks, ticks, host.State == HostState.Playing);
                Thread.Sleep(1);
            }
            Say(timing.ToString());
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
