using System;
using System.IO;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>Exit code 0: page written. 1: the replay does not play back the same. 2: not usable. No page is written for 1 and 2.</summary>
    public sealed class ReplayPageCommand : ICliCommand
    {
        public string Name => "replay-page";
        public string Help => "<replay> <out.html>  Makes one page that plays a recorded match, seen from above.";

        public int Run(string[] args)
        {
            if (args.Length != 2)
            {
                Console.Error.WriteLine("usage: relay-tools replay-page <replay> <out.html>");
                return 2;
            }
            if (ReplayLoader.TryLoad(args[0], out var replay, out var problem) != ReplayReadStatus.Ok)
            {
                Console.Error.WriteLine($"{args[0]}: {problem}");
                return 2;
            }
            // A page of a match that never went this way would be worse than no page.
            var verdict = ReplayVerifier.Verify(replay!, RulesVersion.Current);
            if (verdict.Outcome != ReplayOutcome.Match)
            {
                Console.Error.WriteLine($"{args[0]}: {verdict.Message}");
                return verdict.Outcome == ReplayOutcome.Different ? 1 : 2;
            }

            string page = ReplayPage.Render(replay!);
            File.WriteAllText(args[1], page);
            Console.WriteLine($"Match drawn: {Path.GetFullPath(args[1])} ({page.Length / 1000} kB, {replay!.FinalTick} ticks)");
            return 0;
        }
    }
}
