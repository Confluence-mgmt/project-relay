using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Relay.Service
{
    /// <summary>One match server that runs.</summary>
    internal interface IMatchServer
    {
        /// <summary>Never throws. To one that is gone it says nothing.</summary>
        void Tell(MatchLine line);

        void Kill();
    }

    internal interface IMatchServers
    {
        /// <summary>May take a while and may throw.</summary>
        /// <param name="said">Called for each line, from any thread.</param>
        /// <param name="gone">Called once when it has ended, after its last line.</param>
        IMatchServer Start(MatchOrder order, Action<MatchLine> said, Action gone);
    }

    /// <summary>
    /// Each match in a process of its own (SPEC section 22), so that a crash takes nobody else along. They talk over the pipes that the system gives a child. Nobody
    /// else can reach those, so they need no password, and nothing secret is in the command line, where every user of the machine could read it.
    /// </summary>
    internal sealed class ProcessServers : IMatchServers
    {
        private const string DllEnding = ".dll";

        public IMatchServer Start(MatchOrder order, Action<MatchLine> said, Action gone)
        {
            // The same program with another word. Under "dotnet x.dll", and in a test, the program is dotnet.
            string dll = typeof(ProcessServers).Assembly.Location;
            string program = Environment.ProcessPath ?? "dotnet";
            bool isDotnet = !Path.GetFileNameWithoutExtension(program).Equals(Path.GetFileNameWithoutExtension(dll), StringComparison.OrdinalIgnoreCase);
            var start = new ProcessStartInfo(isDotnet ? "dotnet" : program) { RedirectStandardInput = true, RedirectStandardOutput = true, UseShellExecute = false };
            if (isDotnet && Path.GetFileNameWithoutExtension(program) == "dotnet") start.FileName = program;
            if (isDotnet) foreach (string word in new[] { "exec", "--runtimeconfig", dll[..^DllEnding.Length] + ".runtimeconfig.json", dll }) start.ArgumentList.Add(word);
            start.ArgumentList.Add(MatchServer.Word);

            var process = Process.Start(start) ?? throw new InvalidOperationException("The match server did not start.");
            var server = new Child(process);
            _ = Task.Run(async () =>
            {
                try
                {
                    while (await process.StandardOutput.ReadLineAsync() is string text) said(MatchLine.Read(text) ?? new MatchLine(MatchWord.Note, Text: "said something that is no line"));
                    await process.WaitForExitAsync();
                }
                catch (Exception e) when (e is IOException or InvalidOperationException) { }
                finally
                {
                    server.Kill();
                    gone();
                }
            });
            server.Tell(new MatchLine(MatchWord.Play, order));
            return server;
        }

        private sealed class Child : IMatchServer
        {
            private readonly Process _process;
            private readonly object _lock = new();

            public Child(Process process) => _process = process;

            public void Tell(MatchLine line)
            {
                lock (_lock)
                {
                    try
                    {
                        _process.StandardInput.WriteLine(line);
                        _process.StandardInput.Flush();
                    }
                    catch (Exception e) when (e is IOException or InvalidOperationException or ObjectDisposedException) { }
                }
            }

            public void Kill()
            {
                try { _process.Kill(entireProcessTree: true); }
                catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
            }
        }
    }
}
