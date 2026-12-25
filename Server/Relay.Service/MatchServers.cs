using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Relay.Service
{
    /// <summary>One match server that runs.</summary>
    internal interface IMatchServer
    {
        /// <summary>Never throws and never waits, also when the other side does not listen. To one that is gone it says nothing.</summary>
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
        private const int MostLines = 256;

        private readonly System.Reflection.Assembly _program;

        /// <param name="program">The one that knows the word "match": this one, or the one with Steam.</param>
        public ProcessServers(System.Reflection.Assembly? program = null) => _program = program ?? typeof(ProcessServers).Assembly;

        public IMatchServer Start(MatchOrder order, Action<MatchLine> said, Action gone)
        {
            // The same program with another word. Under "dotnet x.dll", and in a test, the program is dotnet. Its own program is "Relay.Service" on Linux, where
            // ".Service" is no ending, and "Relay.Service.exe" on Windows.
            string dll = _program.Location, own = _program.GetName().Name!;
            string program = Environment.ProcessPath ?? "dotnet";
            bool isDotnet = Path.GetFileName(program) is var file && !file.Equals(own, StringComparison.OrdinalIgnoreCase) && !file.Equals(own + ".exe", StringComparison.OrdinalIgnoreCase);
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

            // A pipe is full after some thousand letters, and then writing waits until the other side reads. A process that stands still never does.
            private readonly Channel<MatchLine> _lines = Channel.CreateBounded<MatchLine>(new BoundedChannelOptions(MostLines) { SingleReader = true, FullMode = BoundedChannelFullMode.DropWrite });

            public Child(Process process)
            {
                _process = process;
                _ = Task.Factory.StartNew(Write, TaskCreationOptions.LongRunning);
            }

            public void Tell(MatchLine line) => _lines.Writer.TryWrite(line);

            private void Write()
            {
                try
                {
                    while (_lines.Reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
                    {
                        while (_lines.Reader.TryRead(out var line)) _process.StandardInput.WriteLine(line);
                        _process.StandardInput.Flush();
                    }
                }
                catch (Exception e) when (e is IOException or InvalidOperationException or ObjectDisposedException) { }
            }

            public void Kill()
            {
                _lines.Writer.TryComplete();
                try { _process.Kill(entireProcessTree: true); }
                catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
            }
        }
    }
}
