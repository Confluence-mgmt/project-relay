using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Relay.Service;

namespace Relay.Steam.Server
{
    /// <summary>
    /// The room service with Steam (docs/design/STEAM.md): who somebody is by his ticket, and matches over Steam's network. Started like Relay.Service, with the word "serve" in front. With "try" it
    /// plays through one evening on the PC. Exit code 0: all went well. 1: something did not. 2: it cannot run like this.
    /// </summary>
    internal static class Program
    {
        private const string Name = "relay-steam", Version = "0.0.0.1";

        private static async Task<int> Main(string[] args)
        {
            try
            {
                switch (args)
                {
                    case ["match"]: return await RunAsync(args, null);
                    case ["serve", ..]:
                        using (var steam = new SteamServerApi(Version))
                        using (var identity = new SteamIdentity(steam)) return await RunAsync(args.Skip(1).ToArray(), identity);
#if RELAY_DEV
                    case ["try"]:
                        using (var stop = new CancellationTokenSource(TimeSpan.FromMinutes(6))) return await TryAsync(stop.Token);
                    case ["host"]:
                        using (var stop = new CancellationTokenSource(TimeSpan.FromMinutes(6)))
                        using (var steam = new SteamServerApi(Version))
                        {
                            await Trial.HostAsync(steam, (settings, identity) => ServiceHost.StartAsync(settings, identity, Console.WriteLine, 0, typeof(Program).Assembly),
                                rooms => Console.WriteLine($"{Ready} {rooms}"), 1800, () => Console.In.ReadLineAsync(stop.Token).AsTask(), stop.Token);
                            return 0;
                        }
#endif
                }
            }
            catch (SteamMissingException e)
            {
                Console.Error.WriteLine($"{Name}: {e.Message}");
                return 2;
            }
            catch (Exception e) when (e is TimeoutException or OperationCanceledException)
            {
                Console.Error.WriteLine($"FAIL {e.Message}");
                return 1;
            }
            Console.Error.WriteLine($"{Name} serve: the room service with Steam. {Name} try: an evening with Steam on this PC, in a debug build only, see Server/Relay.Steam/try-on-pc.ps1");
            return 2;
        }

        private static Task<int> RunAsync(string[] args, IIdentityCheck? identity) => ServiceProgram.RunAsync(args, Name, "<steam, and nothing else>",
            word => word is null or "steam" ? identity! : throw new ArgumentException("This one asks Steam who somebody is."), typeof(Program).Assembly, () => new SteamDoor(new SteamServerApi(Version)));

#if RELAY_DEV
        private const string Ready = "ready";

        /// <summary>The service is this program once more, and starts it a third time for the match. This one is the player.</summary>
        private static async Task<int> TryAsync(CancellationToken stop)
        {
            using var steam = new SteamUserApi();
            var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardInput = true, UseShellExecute = false };
            if (System.IO.Path.GetFileNameWithoutExtension(Environment.ProcessPath!).Equals("dotnet", StringComparison.OrdinalIgnoreCase)) start.ArgumentList.Add(typeof(Program).Assembly.Location);
            start.ArgumentList.Add("host");
            using var host = Process.Start(start)!;
            try
            {
                Uri? rooms = null;
                while (rooms == null && await host.StandardOutput.ReadLineAsync(stop) is string line)
                    if (line.Split(' ') is [Ready, var address]) rooms = new Uri(address);
                    else Console.WriteLine($"  server: {line}");
                if (rooms == null) return 1; // it has said why
                _ = Task.Run(async () => { while (await host.StandardOutput.ReadLineAsync(stop) is string line) Console.WriteLine($"  server: {line}"); }, stop);
                bool isFine = await Trial.PlayAsync(steam, steam, rooms, Console.WriteLine, steam.PingMs, stop);
                await host.StandardInput.WriteLineAsync("done");
                await host.WaitForExitAsync(stop);
                Console.WriteLine(isFine && host.ExitCode == 0 ? "ALL PASSED" : "NOT ALL PASSED");
                return isFine ? host.ExitCode : 1;
            }
            finally { if (!host.HasExited) host.Kill(entireProcessTree: true); }
        }
#endif
    }
}
