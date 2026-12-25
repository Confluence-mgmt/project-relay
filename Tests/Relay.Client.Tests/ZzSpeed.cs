#pragma warning disable
using System.Diagnostics;
using Relay.Content;
using Relay.Sim;
namespace Relay.Client.Tests
{
    public class ZzSpeed
    {
        [Fact]
        public void Speed()
        {
            var reused = typeof(Simulation).GetProperty("IsTickReused");
            foreach (bool on in new[] { false, true })
            {
                if (on && reused == null) continue;
                double best = 1e9; long bytes = 0; double sum = 0;
                for (int round = 0; round < 6; round++)
                {
                    var team = new[] { JinwooKit.Practice, BraumKit.Practice, KiteKit.Practice };
                    var sim = new Simulation(new WorldState(3, team.Concat(team).ToArray()), MatchMaps.FullCrossroads.Map);
                    reused?.SetValue(sim, on);
                    var rnd = new Random(4); var seq = new int[6]; var list = new List<StampedCommand>[12_000];
                    for (int t = 0; t < list.Length; t++)
                    {
                        list[t] = new List<StampedCommand>();
                        for (int s = 0; s < 6; s++) if (rnd.Next(12) == 0)
                        {
                            int w = rnd.Next(8); var v = w < 4 ? Verb.Move : (Verb)((int)Verb.CastQ + w - 4);
                            list[t].Add(new StampedCommand(t, new Command(s, ++seq[s], 0, v, 0, rnd.Next(60_000) - 30_000, rnd.Next(30_000) - 15_000)));
                        }
                    }
                    long b0 = GC.GetAllocatedBytesForCurrentThread(); var sw = Stopwatch.StartNew();
                    for (int t = 0; t < list.Length; t++) sim.Step(list[t]);
                    sw.Stop(); double us = sw.Elapsed.TotalMilliseconds * 1000 / list.Length; best = Math.Min(best, us); if (round > 0) sum += us; bytes = (GC.GetAllocatedBytesForCurrentThread() - b0) / list.Length;
                }
                System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("ZZOUT")!, $"step reused={on}: best {best:0.0} us, average {sum / 5:0.0} us, {bytes} bytes a tick\n");
            }
        }
    }
}
