using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Relay.Content;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;

namespace Relay.Service
{
    /// <summary>
    /// The other side of <see cref="ProcessServers"/>: one process, one match. It ends with its match, when it is told to, and when the service is gone,
    /// however that ended: then the system closes the pipe.
    /// </summary>
    internal static class MatchServer
    {
        /// <summary>The word in the command line that makes this program a match server.</summary>
        public const string Word = "match";

        private const int BeatMs = 1000;

        /// <param name="open">Opens the door through which the players come. After the match it is closed.</param>
        /// <param name="gone">The service is gone. Null: this process ends at once, whatever it is doing.</param>
        public static int Run(TextReader input, TextWriter output, Func<IMatchDoor> open, Action? gone = null)
        {
            gone ??= () => Environment.Exit(ParentWatch.ExitCode);
            if (input.ReadLine() is not string first || MatchLine.Read(first) is not { Word: MatchWord.Play, Order: MatchOrder order }) return 2;
            void Say(MatchLine line)
            {
                lock (output)
                {
                    output.WriteLine(line);
                    output.Flush();
                }
            }

            bool isOver = false;
            var told = new ConcurrentQueue<MatchLine>();
            new Thread(() =>
            {
                try
                {
                    while (input.ReadLine() is string text)
                        if (MatchLine.Read(text) is MatchLine line) told.Enqueue(line);
                }
                catch (IOException) { }
                Volatile.Write(ref isOver, true);
                gone();
            }) { IsBackground = true, Name = "the service" }.Start();

            var settings = new MatchSettings
            {
                MatchId = order.MatchId, Seed = order.Seed, StartPlayers = order.People, Map = MatchMaps.FullCrossroads, Heroes = HeroPicks.Of(string.Join(',', order.Heroes)),
                Bots = BotSkill.Find(order.Bots) ?? throw new ArgumentException($"There are no {order.Bots} bots."), TickLimit = order.TickLimit ?? MatchReplay.MaxTicks,
            };
            var notes = new NoteLimit(text => Say(new MatchLine(MatchWord.Note, Text: text)));
            var host = new MatchHost(settings, notes.Say);
#if RELAY_DEV
            WarmStart.Play(settings);
#endif
            var gate = new SeatGate();
            using var door = open();
            door.MayCome = gate.IsExpected;
            // Steam takes a moment. If it never comes, the service ends this.
            while (!door.IsOpen && !Volatile.Read(ref isOver)) Thread.Sleep(5);
            if (Volatile.Read(ref isOver)) return ParentWatch.ExitCode;
            var clock = Stopwatch.StartNew();
            long nextBeat = 0;
            bool hasEnded = false;
            bool hasStarted = false;
            var seats = new int[WorldState.SeatCount]; // the number of whoever the service was told of last, by seat
            Say(new MatchLine(MatchWord.Ready, Port: door.Port, Steam: door.Steam));
            while (host.State != HostState.Done && !Volatile.Read(ref isOver))
            {
                long now = clock.ElapsedMilliseconds;
                while (told.TryDequeue(out var line))
                {
                    if (line is not { Word: MatchWord.Ticket, Hash: string hash }) continue;
                    gate.Expect(line.Seat, line.Name ?? "", hash, line.LifeMs, now, line.Steam);
                    Say(new MatchLine(MatchWord.Ticketed, Hash: hash));
                }
                while (door.TryAccept(out var channel, out ulong who)) gate.Add(channel, now, who);
                foreach (var channel in gate.LetIn(now)) host.Add(channel);
                host.Advance(now);
                notes.Pass(now);
                var taken = host.TakenSeats;
                foreach (bool isIn in new[] { false, true })
                {
                    for (int seat = 0; seat < seats.Length; seat++)
                    {
                        int number = taken[seat] ? gate.NumberOf(seat) : 0;
                        if (number == seats[seat] || number != 0 != isIn) continue;
                        seats[seat] = number;
                        Say(new MatchLine(isIn ? MatchWord.Seated : MatchWord.Unseated, Seat: seat));
                    }
                }
                // After the seats: from here on nobody waits for anybody.
                if (host.State == HostState.Playing && !hasStarted)
                {
                    hasStarted = true;
                    Say(new MatchLine(MatchWord.Started));
                }
                if (host.Result is FinishMessage result && !hasEnded)
                {
                    hasEnded = true;
                    Say(new MatchLine(MatchWord.Ended, Outcome: result.Outcome.ToString(), Reason: result.Reason.ToString(), Tick: result.Tick));
                }
                if (now >= nextBeat)
                {
                    nextBeat = now + BeatMs;
                    Say(new MatchLine(MatchWord.Beat));
                }
                Thread.Sleep(1);
            }
            return 0;
        }

        /// <summary>The log is for people, and a match in trouble can say the same thing a hundred times a second.</summary>
        internal sealed class NoteLimit
        {
            private const int Burst = 40;
            private const long OneMoreMs = 1000;

            private readonly Action<string> _say;
            private long _left = Burst, _nextAt;
            private int _dropped;

            public NoteLimit(Action<string> say) => _say = say;

            public void Say(string text)
            {
                if (_left == 0)
                {
                    _dropped++;
                    return;
                }
                _left--;
                _say(text);
            }

            public void Pass(long nowMs)
            {
                if (nowMs < _nextAt) return;
                _nextAt = nowMs + OneMoreMs;
                _left = Math.Min(Burst, _left + 1);
                if (_dropped == 0) return;
                int dropped = _dropped;
                _dropped = 0;
                Say($"{dropped} more lines are left out");
            }
        }
    }
}
