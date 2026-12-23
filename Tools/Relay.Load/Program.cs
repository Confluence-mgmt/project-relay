using System;
using System.Globalization;
using System.Linq;

namespace Relay.Load
{
    /// <summary>
    /// How many matches fit on a machine (docs/design/HOSTING.md). "run" starts match servers and players as processes of their own and prints what it cost.
    /// "friends" plays one match through a room service.
    /// Exit code 0: every match was played to its end. 1: one was not. 2: wrong options.
    /// </summary>
    internal static class Program
    {
        private const string Usage = "run [--matches 1] [--seconds <0 for a whole match>] [--people <1 to 6, bots take the rest>] [--core <server matches share this one>] [--apart <seconds between two starts, 0 begins all at once>]\n       friends <address of a room service on this machine> <1 to 6 people> [<what they are called>]";

        private static int Main(string[] args)
        {
#if RELAY_DEV
            string word = args.Length == 0 ? "" : args[0];
            if (word == LoadServer.Word) return LoadServer.Run(args.Skip(1).ToArray());
            if (word == LoadPlayers.Word) return LoadPlayers.Run(args.Skip(1).ToArray());
            if (word == RoomPlayers.Word && args.Length is 3 or 4) return RoomPlayers.RunAsync(args.Skip(1).ToArray()).GetAwaiter().GetResult();
            if (word != "run" || LoadPlan.Read(args.Skip(1).ToArray()) is not LoadPlan plan)
            {
                Console.Error.WriteLine($"relay-load: {Usage}");
                return 2;
            }
            var results = LoadRun.Play(plan, Console.Out.WriteLine);
            return results.Count == plan.Matches && results.All(r => r.IsOver) ? 0 : 1;
#else
            Console.Error.WriteLine($"relay-load: this release build has no local network. {Usage}");
            return 1;
#endif
        }
    }

    /// <summary>What to measure.</summary>
    /// <param name="Seconds">0 for whole matches.</param>
    /// <param name="Core">All servers share this core, by its number in Linux. Null leaves it to the system.</param>
    /// <param name="ApartSeconds">Between the starts of two matches, so that one starts while others are played. 0: all servers are ready before the first match begins,
    /// and then all begin at once.</param>
    /// <param name="WasteMs">For the test: so much longer every tick takes. It waits and does not work, or it would hold up the other tests on the machine.</param>
    public sealed record LoadPlan(int Matches = 1, int Seconds = 0, int People = 6, int? Core = null, double ApartSeconds = 0, int WasteMs = 0)
    {
        public static LoadPlan? Read(string[] args)
        {
            var plan = new LoadPlan();
            for (int i = 0; i < args.Length; i += 2)
            {
                if (i + 1 == args.Length || !int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int number)) return null;
                switch (args[i])
                {
                    case "--matches" when number is >= 1 and <= 200: plan = plan with { Matches = number }; break;
                    case "--seconds": plan = plan with { Seconds = number }; break;
                    case "--people" when number is >= 1 and <= 6: plan = plan with { People = number }; break;
                    case "--core": plan = plan with { Core = number }; break;
                    case "--apart": plan = plan with { ApartSeconds = number }; break;
                    default: return null;
                }
            }
            return plan;
        }
    }
}
