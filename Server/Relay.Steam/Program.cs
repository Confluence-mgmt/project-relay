using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Relay.Steam.Server
{
    /// <summary>For now only the trial on the PC (docs/design/STEAM.md). Exit code 0: all went well. 1: something did not. 2: it cannot run like this.</summary>
    internal static class Program
    {
        private static async Task<int> Main(string[] args)
        {
#if RELAY_DEV
            using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(6));
            try
            {
                switch (args)
                {
                    case ["try"]: return await TryAsync(stop.Token);
                    case ["host"]:
                        using (var steam = new SteamServerApi("0.0.0.1"))
                            return await Trial.HostAsync(steam, steam, way => Console.WriteLine($"{Ready} {way.Server} {way.Rooms}"), Console.WriteLine, 1800, stop.Token) ? 0 : 1;
                }
            }
            catch (SteamMissingException e)
            {
                Console.Error.WriteLine($"relay-steam: {e.Message}");
                return 2;
            }
            catch (Exception e) when (e is TimeoutException or OperationCanceledException)
            {
                Console.Error.WriteLine($"FAIL {e.Message}");
                return 1;
            }
#else
            await Task.CompletedTask;
#endif
            Console.Error.WriteLine("relay-steam try: signs in with Steam and plays a short match between two processes. In a debug build only. See Server/Relay.Steam/try-on-pc.ps1");
            return 2;
        }

#if RELAY_DEV
        private const string Ready = "ready";

        /// <summary>The server is this program once more, in a process of its own. This one is the player.</summary>
        private static async Task<int> TryAsync(CancellationToken stop)
        {
            using var steam = new SteamUserApi();
            var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, UseShellExecute = false };
            if (System.IO.Path.GetFileNameWithoutExtension(Environment.ProcessPath!).Equals("dotnet", StringComparison.OrdinalIgnoreCase)) start.ArgumentList.Add(typeof(Program).Assembly.Location);
            start.ArgumentList.Add("host");
            using var host = Process.Start(start)!;
            try
            {
                Trial.Way? way = null;
                while (way == null && await host.StandardOutput.ReadLineAsync(stop) is string line)
                    if (line.Split(' ') is [Ready, var server, var rooms]) way = new Trial.Way(new Uri(rooms), ulong.Parse(server));
                    else Console.WriteLine($"  server: {line}");
                if (way == null) return 1; // it has said why
                Console.WriteLine($"the server has the Steam number {way.Server}");
                _ = Task.Run(async () => { while (await host.StandardOutput.ReadLineAsync(stop) is string line) Console.WriteLine($"  server: {line}"); }, stop);
                bool isFine = await Trial.PlayAsync(steam, steam, way, Console.WriteLine, steam.PingMs, stop);
                await host.WaitForExitAsync(stop);
                Console.WriteLine(isFine && host.ExitCode == 0 ? "ALL PASSED" : "NOT ALL PASSED");
                return isFine ? host.ExitCode : 1;
            }
            finally { if (!host.HasExited) host.Kill(); }
        }
#endif
    }
}
