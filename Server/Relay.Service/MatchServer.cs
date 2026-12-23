using System;
using System.IO;
#if RELAY_DEV
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Threading;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
#endif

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

#if RELAY_DEV
        private const int BeatMs = 1000;

        public static int Run(TextReader input, TextWriter output)
        {
            if (input.ReadLine() is not string first || MatchLine.Read(first) is not { Word: MatchWord.Play, Order: MatchOrder order }) return 2;
            void Say(MatchLine line)
            {
                lock (output)
                {
                    output.WriteLine(line);
                    output.Flush();
                }
            }

            var told = new ConcurrentQueue<MatchLine>();
            new Thread(() =>
            {
                try
                {
                    while (input.ReadLine() is string text)
                        if (MatchLine.Read(text) is MatchLine line) told.Enqueue(line);
                }
                catch (IOException) { }
                Environment.Exit(ParentWatch.ExitCode);
            }) { IsBackground = true, Name = "the service" }.Start();

            var settings = new MatchSettings
            {
                MatchId = order.MatchId, Seed = order.Seed, StartPlayers = order.People, Map = MatchMaps.FullCrossroads, Heroes = HeroPicks.Of(string.Join(',', order.Heroes)),
                Bots = BotSkill.Find(order.Bots) ?? throw new ArgumentException($"There are no {order.Bots} bots."), TickLimit = order.TickLimit ?? MatchReplay.MaxTicks,
            };
            var host = new MatchHost(settings, text => Say(new MatchLine(MatchWord.Note, Text: text)));
            WarmStart.Play(settings);
            using var listener = new UdpDevListener(new IPEndPoint(IPAddress.Loopback, 0));
            var gate = new SeatGate();
            var clock = Stopwatch.StartNew();
            long nextBeat = 0;
            bool hasEnded = false;
            var isTaken = new bool[WorldState.SeatCount];
            Say(new MatchLine(MatchWord.Ready, Port: listener.LocalEndPoint.Port));
            while (host.State != HostState.Done)
            {
                long now = clock.ElapsedMilliseconds;
                while (told.TryDequeue(out var line))
                {
                    if (line is not { Word: MatchWord.Ticket, Hash: string hash }) continue;
                    gate.Expect(line.Seat, line.Name ?? "", hash, line.LifeMs, now);
                    Say(new MatchLine(MatchWord.Ticketed, Hash: hash));
                }
                while (listener.TryAccept(out var channel)) host.Add(gate.Guard(channel));
                host.Advance(now);
                for (int seat = 0; seat < isTaken.Length; seat++)
                {
                    bool isNow = host.TakenSeats[seat];
                    if (isNow && !isTaken[seat]) Say(new MatchLine(MatchWord.Seated, Seat: seat));
                    isTaken[seat] = isNow;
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
#else
        public static int Run(TextReader input, TextWriter output)
        {
            Console.Error.WriteLine("relay-service: this release build has no network for matches yet. Steam comes later.");
            return 1;
        }
#endif
    }
}
