using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Relay.Client;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>One bot player in a process of its own. Exit code 0: it saw the match end. 1: it did not. 2: wrong options.</summary>
    public sealed class DuelClientCommand : ICliCommand
    {
        private const int CloseMs = 3_000;
        private readonly TextWriter _out;

        public DuelClientCommand() : this(Console.Out) { }

        public DuelClientCommand(TextWriter output) => _out = output;

        public string Name => "duel-client";
        public string Help => "<port> <match id> <seat>  one bot player for a server on this machine";

        public int Run(string[] args)
        {
            if (args.Contains(ParentWatch.Option))
            {
                ParentWatch.Start();
                args = args.Where(a => a != ParentWatch.Option).ToArray();
            }
            if (args.Length != 3 || !int.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out int port) || port < 1 || port > 65535
                || !ulong.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out ulong match)
                || !int.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out int seat) || seat >= WorldState.SeatCount)
            {
                _out.WriteLine($"usage: relay-tools {Name} {Help}");
                return 2;
            }
            if (!LocalNetwork.IsAvailable)
            {
                _out.WriteLine("This release build has no local network.");
                return 1;
            }

            using var channel = LocalNetwork.Connect(port);
            var client = new MatchClient(channel, match, seat);
            var bot = new DuelBot(client);
            int hits = 0;
            // The channel notices by itself when the server is gone, so this always ends.
            var clock = Stopwatch.StartNew();
            while (client.Status < ClientStatus.Finished)
            {
                client.Update(clock.ElapsedMilliseconds);
                while (client.State.TryTakeEvent(out var happened))
                {
                    if (happened!.Kind == SimEventKind.Damage) hits++;
                }
                bot.Think();
                Thread.Sleep(5);
            }
            var status = client.Status;

            client.Close();
            for (long end = clock.ElapsedMilliseconds + CloseMs; channel.State != ChannelState.Closed && clock.ElapsedMilliseconds < end; Thread.Sleep(5))
                client.Update(clock.ElapsedMilliseconds);

            if (status != ClientStatus.Finished)
            {
                // Without a reason the server closed the door without a word, or the connection was lost.
                _out.WriteLine(client.State.JoinRefusal is JoinRefusal why ? $"no result: {status}, {why}" : $"no result: {status}");
                return 1;
            }
            var last = client.State.Newest!;
            _out.WriteLine($"saw {hits} hits, {client.State.Result!.Outcome}, {client.State.Result.Reason}");
            _out.WriteLine($"final tick {last.Tick} hp {string.Join(',', last.Heroes.Select(h => h.Hp))}");
            return 0;
        }
    }
}
