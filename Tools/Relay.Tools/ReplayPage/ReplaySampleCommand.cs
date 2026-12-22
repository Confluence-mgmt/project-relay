using System;
using System.IO;

namespace Relay.Tools
{
    public sealed class ReplaySampleCommand : ICliCommand
    {
        private readonly TextWriter _errors;

        public ReplaySampleCommand() : this(Console.Error) { }

        public ReplaySampleCommand(TextWriter errors) => _errors = errors;

        public string Name => "replay-sample";
        public string Help => "<out.replay>  Plays a short match between simple computer players and saves it.";

        public int Run(string[] args)
        {
            if (args.Length != 1)
            {
                _errors.WriteLine("usage: relay-tools replay-sample <out.replay>");
                return 2;
            }
            var replay = SampleMatch.Play(1);
            if (!OutputFile.TryWrite(args[0], replay.ToBytes(), _errors)) return 2;
            Console.WriteLine($"Sample match saved: {Path.GetFullPath(args[0])} ({replay.FinalTick} ticks)");
            return 0;
        }
    }
}
