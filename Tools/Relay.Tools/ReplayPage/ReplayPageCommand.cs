using System;
using System.IO;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>Exit code 0: page written. 1: the replay does not play back the same. 2: not usable. No page is written for 1 and 2.</summary>
    public sealed class ReplayPageCommand : ICliCommand
    {
        private readonly TextWriter _errors;

        public ReplayPageCommand() : this(Console.Error) { }

        public ReplayPageCommand(TextWriter errors) => _errors = errors;

        public string Name => "replay-page";
        public string Help => "<replay> <out.html>  Makes one page that plays a recorded match, seen from above.";

        public int Run(string[] args)
        {
            if (args.Length != 2)
            {
                _errors.WriteLine("usage: relay-tools replay-page <replay> <out.html>");
                return 2;
            }
            if (ReplayLoader.TryLoad(args[0], out var replay, out var problem) != ReplayReadStatus.Ok)
            {
                _errors.WriteLine($"{args[0]}: {problem}");
                return 2;
            }
            if (ReplayPage.Problem(replay!) is string impossible)
            {
                _errors.WriteLine($"{args[0]}: {impossible}");
                return 2;
            }
            // A page of a match that never went this way would be worse than no page.
            var verdict = ReplayVerifier.Verify(replay!, RulesVersion.Current, MatchMaps.Find(replay!.MapName));
            if (verdict.Outcome != ReplayOutcome.Match)
            {
                _errors.WriteLine($"{args[0]}: {verdict.Message}");
                return verdict.Outcome == ReplayOutcome.Different ? 1 : 2;
            }

            string page = ReplayPage.Render(replay!);
            if (!OutputFile.TryWrite(args[1], System.Text.Encoding.UTF8.GetBytes(page), _errors)) return 2;
            Console.WriteLine($"Match drawn: {Path.GetFullPath(args[1])} ({page.Length / 1000} kB, {replay!.FinalTick} ticks)");
            return 0;
        }
    }
}
