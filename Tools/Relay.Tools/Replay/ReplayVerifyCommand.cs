using System;
using System.IO;
using System.Linq;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// Exit code 0: the match plays back the same. 1: it does not. 2: other rules or file version, an unknown map, or not readable.
    /// With a second file, 1 also means that the two matches are not the same.
    /// </summary>
    public sealed class ReplayVerifyCommand : ICliCommand
    {
        private const int Same = 0, Different = 1, CannotTell = 2;
        private const int MostFieldsShown = 20;
        private readonly TextWriter _out;

        public ReplayVerifyCommand() : this(Console.Out) { }

        public ReplayVerifyCommand(TextWriter output) => _out = output;

        public string Name => "replay-verify";
        public string Help => "<file> [<other file>]  plays a replay again and checks it. With a second file it finds the first tick and field that differ";

        public int Run(string[] args)
        {
            if (args.Length < 1 || args.Length > 2)
            {
                _out.WriteLine($"usage: relay-tools {Name} {Help}");
                return CannotTell;
            }

            var replays = new MatchReplay[args.Length];
            int worst = Same;
            for (int i = 0; i < args.Length; i++)
            {
                int code = Check(args[i], out var replay);
                worst = Math.Max(worst, code);
                if (replay != null) replays[i] = replay;
            }
            if (worst == CannotTell || args.Length == 1) return worst;

            var difference = ReplayVerifier.FirstDifference(PlayerOf(replays[0]), PlayerOf(replays[1]));
            if (difference == null)
            {
                _out.WriteLine("Played here, both files give the same match.");
                return worst;
            }
            _out.WriteLine(difference.Tick == StateDifference.AtStart
                ? "The two matches start differently:"
                : $"The two matches first differ on tick {difference.Tick}:");
            foreach (var field in difference.Fields.Take(MostFieldsShown)) _out.WriteLine($"  {field}");
            if (difference.Fields.Count > MostFieldsShown) _out.WriteLine($"  and {difference.Fields.Count - MostFieldsShown} more");
            return Different;
        }

        private static ReplayPlayer PlayerOf(MatchReplay replay) => new ReplayPlayer(replay, MatchMaps.Find(replay.MapName));

        private int Check(string path, out MatchReplay? replay)
        {
            var status = ReplayLoader.TryLoad(path, out replay, out var problem);
            if (status != ReplayReadStatus.Ok)
            {
                _out.WriteLine($"{path}: {(status == ReplayReadStatus.UnknownVersion ? "Incompatible" : "Unreadable")}: {problem}");
                return CannotTell;
            }
            var verdict = ReplayVerifier.Verify(replay!, RulesVersion.Current, MatchMaps.Find(replay!.MapName));
            _out.WriteLine($"{path}: {verdict.Message}");
            return verdict.Outcome switch
            {
                ReplayOutcome.Match => Same,
                ReplayOutcome.Different => Different,
                _ => CannotTell,
            };
        }
    }
}
