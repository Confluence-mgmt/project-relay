#if RELAY_DEV
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading;
using Relay.Client;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;

namespace Relay.Load
{
    /// <summary>What one match cost its server. Bytes are those of our own messages, for all players together, as the server saw them.</summary>
    /// <param name="WorkMs">All the time in which it was busy with ticks.</param>
    /// <param name="WorkByMinute">The average tick of each minute, in milliseconds.</param>
    /// <param name="MissedByMinute">Ticks that began a whole tick late or more. In the first minute .NET still compiles what is used often.</param>
    /// <param name="CpuMs">Of the whole process while it played, with the network and the cleaning of memory.</param>
    /// <param name="StartMs">Of processor time, before it was ready.</param>
    public sealed record LoadResult(bool IsOver, long Ticks, long Late, long Missed, int GivenUp, double WorstLateMs, double WorkMs, double WorstWorkMs, double[] WorkByMinute, long[] MissedByMinute, double CpuMs, double StartMs,
        long MemoryBytes, double Seconds, int Players, long SentBytes, long SentPackets, long HeardBytes, long HeardPackets, string End)
    {
        /// <summary>Of one core.</summary>
        public double CpuShare => CpuMs / (1000 * Seconds);
    }

    /// <summary>
    /// One match in a process of its own, with the same host, network and loop as the real match server, and with a clock beside it. The first tenth of a second after the
    /// start does not count.
    /// </summary>
    internal static class LoadServer
    {
        public const string Word = "serve", Ready = "ready ", Result = "result ";
        private const int WarmTicks = 300, FirstTicks = 3;

        public static int Run(string[] args)
        {
            ParentWatch.Start();
            int[] numbers = args.Select(a => int.Parse(a, CultureInfo.InvariantCulture)).ToArray();
            var (seed, seconds, people, burnMs) = (numbers[0], numbers[1], numbers[2], numbers[3]);
            var settings = new MatchSettings
            {
                Seed = (ulong)seed, StartPlayers = people, Map = MatchMaps.FullCrossroads, Bots = people < WorldState.SeatCount ? BotSkill.Regular : null, Heroes = HeroPicks.Of(HeroPicks.Usual),
                TickLimit = seconds == 0 ? MatchReplay.MaxTicks : seconds * Simulation.TicksPerSecond,
            };
            WarmUp(settings);

            var host = new MatchHost(settings);
            using var listener = new UdpDevListener(new IPEndPoint(IPAddress.Loopback, 0));
            using var self = Process.GetCurrentProcess();
            double startMs = self.TotalProcessorTime.TotalMilliseconds;
            Console.Out.WriteLine($"{Ready}{listener.LocalEndPoint.Port}");

            var lines = new List<CountingChannel>();
            var clock = Stopwatch.StartNew();
            var ticks = new TickClock();
            var byMinute = new List<double>();
            var missedByMinute = new List<long>();
            double workMs = 0, worstWork = 0, minuteWork = 0, cpuBefore = 0, beganMs = 0;
            long minuteTicks = 0;
            bool isCounting = false;
            while (host.State != HostState.Done)
            {
                double before = clock.Elapsed.TotalMilliseconds;
                while (listener.TryAccept(out var channel))
                {
                    var line = new CountingChannel(channel);
                    lines.Add(line);
                    host.Add(line);
                }
                bool isPlaying = host.State == HostState.Playing;
                int done = host.Advance((long)before);
                if (done > 0)
                {
                    for (double end = clock.Elapsed.TotalMilliseconds + burnMs * done; clock.Elapsed.TotalMilliseconds < end;) { }
                    ticks.Did(before, done, done == MatchHost.MaxTicksPerAdvance);
                    double work = clock.Elapsed.TotalMilliseconds - before;
                    if (!isCounting && isPlaying && host.World.Tick >= FirstTicks)
                    {
                        isCounting = true;
                        ticks.Forget();
                        foreach (var line in lines) line.Forget();
                        self.Refresh();
                        (cpuBefore, beganMs) = (self.TotalProcessorTime.TotalMilliseconds, before);
                    }
                    else if (isCounting && isPlaying)
                    {
                        workMs += work;
                        minuteWork += work;
                        worstWork = Math.Max(worstWork, work);
                        minuteTicks += done;
                        if (minuteTicks >= 60 * Simulation.TicksPerSecond) EndMinute();
                    }
                }
                Thread.Sleep(1);
            }
            if (minuteTicks > 0) EndMinute();
            self.Refresh();
            double lasted = (clock.Elapsed.TotalMilliseconds - beganMs) / 1000;
            var result = new LoadResult(host.Result!.Outcome != MatchOutcome.Void, ticks.Ticks, ticks.Late, ticks.Missed, ticks.GivenUp, ticks.WorstMs, workMs, worstWork, byMinute.ToArray(), missedByMinute.ToArray(),
                self.TotalProcessorTime.TotalMilliseconds - cpuBefore, startMs, OwnMemory(self), lasted, people,
                lines.Sum(l => l.SentBytes), lines.Sum(l => l.SentPackets), lines.Sum(l => l.HeardBytes), lines.Sum(l => l.HeardPackets), $"{host.Result.Outcome} {host.Result.Reason} on tick {host.World.Tick}");
            Console.Out.WriteLine(Result + JsonSerializer.Serialize(result));
            return 0;

            void EndMinute()
            {
                byMinute.Add(minuteWork / minuteTicks);
                missedByMinute.Add(ticks.Missed - missedByMinute.Sum());
                (minuteWork, minuteTicks) = (0, 0);
            }
        }

        /// <summary>What this process adds to the machine: pages it shares with other matches count in parts. Only Linux tells.</summary>
        private static long OwnMemory(Process self)
        {
            const string file = "/proc/self/smaps_rollup", name = "Pss:";
            string? line = File.Exists(file) ? File.ReadLines(file).FirstOrDefault(l => l.StartsWith(name, StringComparison.Ordinal)) : null;
            return line == null ? self.WorkingSet64 : 1024 * long.Parse(line[name.Length..].Replace("kB", "").Trim(), CultureInfo.InvariantCulture);
        }

        /// <summary>As the real one: what .NET compiles on the first ticks is compiled before anybody joins.</summary>
        private static void WarmUp(MatchSettings like)
        {
            var host = new MatchHost(new MatchSettings { StartPlayers = 1, Seed = like.Seed ^ 1, Map = like.Map, Heroes = like.Heroes, Bots = like.Bots });
            var (near, far) = MemoryChannel.CreatePair(LinkConditions.Perfect, 1);
            host.Add(new CountingChannel(far));
            var player = new LoadPlayer(new MatchClient(near, like.MatchId, 0), 1);
            for (long now = 0; host.World.Tick < WarmTicks && now < 40_000; now += 17)
            {
                player.Update(now);
                host.Advance(now);
            }
            near.Dispose();
        }
    }

    /// <summary>A connection that counts what goes through it. What the transport adds is not in here.</summary>
    internal sealed class CountingChannel : IChannel
    {
        private readonly IChannel _line;

        public CountingChannel(IChannel line) => _line = line;

        public long SentBytes { get; private set; }
        public long SentPackets { get; private set; }
        public long HeardBytes { get; private set; }
        public long HeardPackets { get; private set; }
        public ChannelState State => _line.State;
        public ChannelCloseReason CloseReason => _line.CloseReason;

        public void Poll(long nowMs) => _line.Poll(nowMs);

        public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message)
        {
            var result = _line.Send(lane, message);
            if (result != ChannelSendResult.Accepted) return result;
            SentBytes += message.Length;
            SentPackets++;
            return result;
        }

        public bool TryReceive(out ChannelMessage message)
        {
            if (!_line.TryReceive(out message)) return false;
            HeardBytes += message.Payload.Length;
            HeardPackets++;
            return true;
        }

        public void Forget() => (SentBytes, SentPackets, HeardBytes, HeardPackets) = (0, 0, 0, 0);

        public void Close() => _line.Close();
        public void Dispose() => _line.Dispose();
    }
}
#endif
