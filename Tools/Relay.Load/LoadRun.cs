#if RELAY_DEV
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Relay.Server;

namespace Relay.Load
{
    /// <summary>Starts everything, waits, and says what it cost.</summary>
    internal static class LoadRun
    {
        /// <summary>What UDP and IP add to each packet, and what the local network adds for its own numbering.</summary>
        public const int UdpIpBytes = 28, OwnHeaderBytes = 9;

        /// <summary>At most this share of ticks may be late, and none a whole tick.</summary>
        public const double MostLate = 0.001;

        public static IReadOnlyList<LoadResult> Play(LoadPlan plan, Action<string> say)
        {
            var children = new List<Child>();
            var results = new List<LoadResult>();
            try
            {
                var servers = new List<Child>();
                var ports = new List<int>();
                for (int i = 0; i < plan.Matches; i++)
                {
                    if (i > 0) Thread.Sleep((int)(1000 * plan.ApartSeconds));
                    var server = new Child(plan.Core, LoadServer.Word, i + 1, plan.Seconds, plan.People, plan.WasteMs);
                    children.Add(server);
                    servers.Add(server);
                    string port = (server.Next(LoadServer.Ready) ?? throw new InvalidOperationException("A match server did not start."))[LoadServer.Ready.Length..];
                    ports.Add(int.Parse(port, CultureInfo.InvariantCulture));
                    if (plan.ApartSeconds > 0) children.Add(new Child(null, LoadPlayers.Word, plan.People, ports[^1]));
                }
                if (plan.ApartSeconds == 0) children.Add(new Child(null, LoadPlayers.Word, ports.Prepend(plan.People).ToArray()));
                foreach (var server in servers)
                    if (server.Next(LoadServer.Result) is string line) results.Add(JsonSerializer.Deserialize<LoadResult>(line[LoadServer.Result.Length..])!);
            }
            finally
            {
                foreach (var child in children) child.Dispose();
            }
            foreach (string line in Describe(plan, results)) say(line);
            return results;
        }

        /// <summary>Whether these matches ran as they should.</summary>
        public static bool IsSmooth(IReadOnlyCollection<LoadResult> results) =>
            results.Count > 0 && results.All(r => r.IsOver && r.Missed == 0 && r.GivenUp == 0) && results.Sum(r => r.Late) <= MostLate * results.Sum(r => r.Ticks);

        private static IEnumerable<string> Describe(LoadPlan plan, IReadOnlyList<LoadResult> all)
        {
            string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
            if (all.Count == 0)
            {
                yield return "No match gave a result.";
                yield break;
            }
            double seats = all.Sum(r => r.Players * r.Seconds);
            long Whole(long bytes, long packets) => bytes + packets * (UdpIpBytes + OwnHeaderBytes);
            yield return Text($"{all.Count} of {plan.Matches} matches, {plan.People} people in each, {all.Average(r => r.Seconds):0} s, servers on {(plan.Core is int core ? $"core {core}" : "any core")}: {(IsSmooth(all) ? "SMOOTH" : "NOT SMOOTH")}");
            yield return Text($"  ticks {all.Sum(r => r.Ticks)}, more than {TickClock.LateMs:0} ms late {all.Sum(r => r.Late)} ({100.0 * all.Sum(r => r.Late) / all.Sum(r => r.Ticks):0.000}%), a whole tick late {all.Sum(r => r.Missed)}, worst {all.Max(r => r.WorstLateMs):0.0} ms, given up {all.Sum(r => r.GivenUp)}. A whole tick late after its first minute: {all.Sum(r => r.MissedByMinute.Skip(1).Sum())}");
            yield return Text($"  a tick takes {all.Sum(r => r.WorkMs) / all.Sum(r => r.Ticks):0.00} ms on average and {all.Max(r => r.WorstWorkMs):0.0} at worst. By minute: {string.Join(' ', Enumerable.Range(0, all.Max(r => r.WorkByMinute.Length)).Select(m => all.Where(r => r.WorkByMinute.Length > m).Average(r => r.WorkByMinute[m]).ToString("0.00", CultureInfo.InvariantCulture)))}");
            yield return Text($"  processor: {100 * all.Average(r => r.CpuShare):0.0}% of a core for each match, all together {100 * all.Sum(r => r.CpuShare):0}%. Starting one costs {all.Average(r => r.StartMs) / 1000:0.0} s of a core");
            yield return Text($"  memory: {all.Average(r => r.MemoryBytes) / 1048576.0:0} MB each, most {all.Max(r => r.MemoryBytes) / 1048576.0:0} MB");
            yield return Text($"  each player hears {all.Sum(r => r.SentBytes) / seats / 1000:0.00} KB/s in {all.Sum(r => r.SentPackets) / seats:0.0} packets, on the wire {Whole(all.Sum(r => r.SentBytes), all.Sum(r => r.SentPackets)) / seats / 1000:0.00} KB/s; and sends {all.Sum(r => r.HeardBytes) / seats / 1000:0.00} KB/s in {all.Sum(r => r.HeardPackets) / seats:0.0}, on the wire {Whole(all.Sum(r => r.HeardBytes), all.Sum(r => r.HeardPackets)) / seats / 1000:0.00} KB/s");
            foreach (var r in all.Take(3)) yield return $"  one ended: {r.End}";
        }

        /// <summary>This program again, with another word.</summary>
        private sealed class Child : IDisposable
        {
            private readonly Process _process;

            public Child(int? core, string word, params int[] numbers)
            {
                string dll = typeof(LoadRun).Assembly.Location, self = Environment.ProcessPath ?? "dotnet";
                string dotnet = Path.GetFileNameWithoutExtension(self) == "dotnet" ? self : "dotnet";
                var words = new List<string> { dotnet, "exec", "--runtimeconfig", Path.ChangeExtension(dll, ".runtimeconfig.json"), dll, word };
                words.AddRange(numbers.Select(n => n.ToString(CultureInfo.InvariantCulture)));
                if (core is int number) words.InsertRange(0, new[] { "taskset", "-c", number.ToString(CultureInfo.InvariantCulture) });
                var start = new ProcessStartInfo(words[0]) { RedirectStandardInput = true, RedirectStandardOutput = true, UseShellExecute = false };
                foreach (string w in words.Skip(1)) start.ArgumentList.Add(w);
                // A process that sees one core must not think it is a big machine: this is how a match server is run in the box.
                start.Environment["DOTNET_gcServer"] = "0";
                _process = Process.Start(start) ?? throw new InvalidOperationException("The process did not start.");
            }

            /// <summary>The next line that begins like this, or null when the process has ended.</summary>
            public string? Next(string beginning)
            {
                while (_process.StandardOutput.ReadLine() is string line)
                    if (line.StartsWith(beginning, StringComparison.Ordinal)) return line;
                return null;
            }

            public void Dispose()
            {
                try { if (!_process.WaitForExit(5_000)) _process.Kill(true); }
                catch (InvalidOperationException) { }
                _process.Dispose();
            }
        }
    }
}
#endif
