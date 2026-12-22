using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Relay.Client;
using Relay.Server;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// SPEC section 20, "duel": a server and two clients, each a process of its own, on this machine.
    /// Then more duels with three delays, to see how it feels from far away (<see cref="DuelReport"/>).
    /// Exit code 0: both clients ended with exactly the HP, casts, blocks and result that the server says their team may know, and the replay verifies. 1: not so. 2: wrong options.
    /// </summary>
    public sealed class DuelCommand : ICliCommand
    {
        private const ulong MatchId = 1;
        private const int StartMs = 60_000, StopMs = 10_000, MostDuels = 1_000;

        private readonly TextWriter _out;
        private readonly object _gate = new object();

        public DuelCommand() : this(Console.Out) { }

        public DuelCommand(TextWriter output) => _out = output;

        public string Name => "duel";
        public string Help => "[--ticks <limit>] [--seed <number>] [--kit <practice or real>] [--replay <file>] [--duels <for each delay, 0 for none>]  a server and two bot clients play each other on this machine, then what 30, 80 and 140 ms do to a duel";

        public int Run(string[] args)
        {
            int ticks = 120 * Simulation.TicksPerSecond;
            string replay = Path.Combine("artifacts", "duel.replay");
            // Practice, because most duels are over long before the real kit has its last button.
            string kit = "practice";
            ulong seed = 1;
            int duels = 10;
            for (int i = 0; i < args.Length; i += 2)
            {
                string value = i + 1 < args.Length ? args[i + 1] : "";
                bool isGood = value != "" && args[i] switch
                {
                    "--replay" => (replay = value) != "",
                    "--kit" => (kit = value) == "practice" || kit == "real",
                    "--seed" => ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out seed),
                    "--duels" => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out duels) && duels <= MostDuels,
                    "--ticks" => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out ticks) && ticks >= 1 && ticks <= MatchReplay.MaxTicks,
                    _ => false,
                };
                if (isGood) continue;
                Say($"usage: relay-tools {Name} {Help}");
                return 2;
            }
            if (!LocalNetwork.IsAvailable)
            {
                Say("This release build has no local network.");
                return 1;
            }

            replay = Path.GetFullPath(replay);
            var children = new List<Child>();
            try
            {
                // An old file must not pass for the new one.
                if (File.Exists(replay)) File.Delete(replay);
                if (!Play(ticks, seed, kit, replay, children)) return 1;
                if (duels > 0) PrintDelays(duels, seed, kit == "practice");
                return 0;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException || e is System.ComponentModel.Win32Exception)
            {
                Say($"duel: {e.Message}");
                return 1;
            }
            finally
            {
                foreach (var child in children) child.Dispose();
            }
        }

        private bool Play(int ticks, ulong seed, string kit, string replay, List<Child> children)
        {
            Child Start(string name, string program, params string[] arguments)
            {
                var child = new Child(name, Path.Combine(AppContext.BaseDirectory, program), arguments.Append(ParentWatch.Option), Say);
                children.Add(child);
                Say($"started {name}, process {child.Id}");
                return child;
            }

            var server = Start("server", "Relay.Server.dll", "--port", "0", "--players", "2", "--ticks", $"{ticks}", "--match", $"{MatchId}", "--seed", $"{seed}", "--kit", kit, "--replay", replay);
            const string listening = "listening on 127.0.0.1:";
            var line = server.WaitForLine(listening, StartMs);
            if (line == null) return Fail("the server did not start");
            string port = line.Substring(listening.Length).Split(',')[0];

            Start("blue", "Relay.Tools.dll", "duel-client", port, $"{MatchId}", "0", $"{seed}");
            Start("red", "Relay.Tools.dll", "duel-client", port, $"{MatchId}", "3", $"{seed}");

            // Generous: a slow machine may need more time than the match, but not forever.
            var clock = Stopwatch.StartNew();
            long limit = StartMs + 3L * ticks * 1000 / Simulation.TicksPerSecond;
            foreach (var child in children)
            {
                if (!child.WaitForEnd(Math.Max(0, limit - clock.ElapsedMilliseconds))) return Fail($"{child.Name} did not end in time");
            }
            foreach (var child in children)
            {
                if (child.ExitCode != 0) return Fail($"{child.Name} ended with exit code {child.ExitCode}");
            }

            // A player does not know everything, so the server has a line for each team, next to the one with the whole truth.
            foreach (var child in children)
            {
                if (child == server) continue;
                var expected = server.WaitForLine($"{child.Name} knows final ", 0);
                var final = child.WaitForLine("final ", 0);
                if (final == null || expected != $"{child.Name} knows {final}") return Fail($"{child.Name} and the server do not agree on how it ended");
            }
            Say("All three agree.");
            lock (_gate) return new ReplayVerifyCommand(_out).Run(new[] { replay }) == 0;
        }

        private void PrintDelays(int duels, ulong seed, bool isPractice)
        {
#if DEBUG
            Say($"{duels} duels for each delay, there and back, with 2% loss. A correction is how far off a player drew his own hero:");
            lock (_gate) DuelReport.Print(_out, DuelReport.Play(duels, seed, isPractice));
#endif
        }

        private bool Fail(string why)
        {
            Say($"duel: {why}.");
            return false;
        }

        // The children's lines come in on other threads.
        private void Say(string line)
        {
            lock (_gate) _out.WriteLine(line);
        }

        /// <summary>One started process. Disposing it makes sure that it is gone.</summary>
        private sealed class Child : IDisposable
        {
            private readonly Process _process;
            private readonly List<string> _lines = new List<string>();

            public Child(string name, string program, IEnumerable<string> arguments, Action<string> say)
            {
                Name = name;
                var start = new ProcessStartInfo(Dotnet()) { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
                start.ArgumentList.Add(program);
                foreach (var argument in arguments) start.ArgumentList.Add(argument);
                _process = new Process { StartInfo = start };
                void OnLine(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data == null) return;
                    say($"{name}: {e.Data}");
                    lock (_lines)
                    {
                        _lines.Add(e.Data);
                        Monitor.PulseAll(_lines);
                    }
                }
                _process.OutputDataReceived += OnLine;
                _process.ErrorDataReceived += OnLine;
                _process.Start();
                Id = _process.Id;
                _process.BeginOutputReadLine();
                _process.BeginErrorReadLine();
            }

            public string Name { get; }
            public int Id { get; }
            public int ExitCode => _process.ExitCode;

            /// <summary>The first line that starts like this. Null when the process ended or the time was up without one.</summary>
            public string? WaitForLine(string start, int ms)
            {
                var clock = Stopwatch.StartNew();
                while (true)
                {
                    bool isLast = _process.HasExited || clock.ElapsedMilliseconds >= ms;
                    // After the end this waits until every line has come in.
                    if (_process.HasExited) _process.WaitForExit();
                    lock (_lines)
                    {
                        var line = _lines.FirstOrDefault(l => l.StartsWith(start, StringComparison.Ordinal));
                        if (line != null || isLast) return line;
                        Monitor.Wait(_lines, 100);
                    }
                }
            }

            public bool WaitForEnd(long ms)
            {
                if (!_process.WaitForExit((int)Math.Min(ms, int.MaxValue))) return false;
                _process.WaitForExit();
                return true;
            }

            public void Dispose()
            {
                try
                {
                    if (!_process.HasExited) _process.Kill(true);
                    _process.WaitForExit(StopMs);
                }
                catch (InvalidOperationException) { } // Never started, or gone in between.
                _process.Dispose();
            }

            // The program that runs this one, so that the version is the same.
            private static string Dotnet()
            {
                var self = Environment.ProcessPath;
                return self != null && Path.GetFileNameWithoutExtension(self) == "dotnet" ? self : "dotnet";
            }
        }
    }
}
