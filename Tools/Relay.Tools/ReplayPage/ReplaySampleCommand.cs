using System;
using System.IO;

namespace Relay.Tools
{
    public sealed class ReplaySampleCommand : ICliCommand
    {
        public string Name => "replay-sample";
        public string Help => "<out.replay>  Plays a short match between simple computer players and saves it.";

        public int Run(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("usage: relay-tools replay-sample <out.replay>");
                return 2;
            }
            var replay = SampleMatch.Play(1);
            File.WriteAllBytes(args[0], replay.ToBytes());
            Console.WriteLine($"Sample match saved: {Path.GetFullPath(args[0])} ({replay.FinalTick} ticks)");
            return 0;
        }
    }
}
