using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Relay.Service
{
    internal static class Program
    {
        private static Task<int> Main(string[] args) => ServiceProgram.RunAsync(args, "relay-service", "<stand-in>", IdentityChecks.Of, typeof(Program).Assembly,
#if RELAY_DEV
            () => new LocalDoor());
#else
            null);
#endif
    }

    /// <summary>The room service, or with the word "match" one match server for it. Exit code 2: it must not start like this. The one with Steam is the same with other parts.</summary>
    public static class ServiceProgram
    {
        private static readonly string BotLevels = string.Join(", ", new ServiceSettings().Rooms.BotLevels);
        private static readonly string Usage = $"--port <0 to 65535, 0 picks one> --bots <one of {BotLevels}: until the leader of a room chooses>";

        /// <param name="args">What stands after the name of the program.</param>
        /// <param name="name">Of the program, for what it says.</param>
        /// <param name="identities">What can stand after <c>--identity</c>, for the help.</param>
        /// <param name="identityOf">Makes the check for that word. An ArgumentException says why it cannot.</param>
        /// <param name="program">Is started once more for each match.</param>
        /// <param name="door">Opens the way into a match. Null: this build has none.</param>
        public static async Task<int> RunAsync(string[] args, string name, string identities, Func<string?, IIdentityCheck> identityOf, System.Reflection.Assembly program, Func<IMatchDoor>? door)
        {
            if (args.Length == 1 && args[0] == MatchServer.Word)
            {
                if (door == null)
                {
                    Console.Error.WriteLine($"{name}: this release build has no network for matches. The one with Steam has.");
                    return 1;
                }
                // Ctrl+C, and whatever stops a whole group of processes, comes here too. Only the service decides what that means for a match: it closes the pipe or kills.
                static void Ignore(PosixSignalContext context) => context.Cancel = true;
                using var noInterrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Ignore);
                using var noTerminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Ignore);
                return MatchServer.Run(Console.In, Console.Out, door);
            }
            int port = 47700;
            string? identity = null;
            string bots = new ServiceSettings().Bots;
            IIdentityCheck check;
            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string Value() => ++i < args.Length ? args[i] : throw new ArgumentException($"{args[^1]} needs a value.");
                    switch (args[i])
                    {
                        case "--identity": identity = Value(); break;
                        case "--port": port = ushort.Parse(Value()); break;
                        case "--bots": bots = Value(); break;
                        default: throw new ArgumentException($"Unknown option {args[i]}.");
                    }
                }
                if (!new ServiceSettings().Rooms.BotLevels.Contains(bots)) throw new ArgumentException($"Bots are one of {BotLevels}.");
                check = identityOf(identity);
            }
            catch (Exception e) when (e is ArgumentException or FormatException or OverflowException)
            {
                Console.Error.WriteLine($"{name}: {e.Message}\noptions: --identity {identities} {Usage}");
                return 2;
            }

            // The first signal lets the matches come to their end, a second one does not.
            var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var atOnce = new CancellationTokenSource();
            void OnSignal(PosixSignalContext context)
            {
                context.Cancel = true;
                if (!stopped.TrySetResult()) atOnce.Cancel();
            }
            using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnSignal);
            using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSignal);
            try
            {
                await using var host = await ServiceHost.StartAsync(new ServiceSettings { Bots = bots }, check, Console.Out.WriteLine, port, program);
                Console.Out.WriteLine($"listening on {host.Address}, this machine only. Ctrl+C lets the matches end and stops it, twice stops it at once");
                await stopped.Task;
                await host.EndAsync(atOnce.Token);
            }
            catch (System.IO.IOException e)
            {
                Console.Error.WriteLine($"{name}: port {port} on this machine cannot be opened: {e.Message}");
                return 1;
            }
            return 0;
        }
    }
}
