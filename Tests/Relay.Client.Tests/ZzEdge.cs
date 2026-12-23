using Relay.Content;
using Relay.Sim;
namespace Relay.Client.Tests
{
    public class ZzEdge
    {
        [Fact]
        public void Early()
        {
            foreach (int odd in new[] { 0, 35 }) foreach (int rtt in new[] { 30, 80, 140 })
            {
                int n = 0, bad = 0, most = 0; string first = "";
                for (int off = 0; off < 500; off += 5)
                {
                    var s = new SmallServer(rtt, JinwooKit.Hero, setUp: w => w.Heroes[0].Position = new Vec2(0, 0));
                    s.Run(1_000); for (int k = 0; k < 6; k++) { s.Client.Stop(); s.Run(155); } s.Run(odd);
                    for (int i = 0; i < 10; i++) { s.Client.Stop(); s.Run(150 + 5 * (i * 7 % 13)); }
                    s.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
                    s.Run(700);
                    var a = s.Me.Abilities[2]; int back = a.Charges > 0 ? a.NextCastTick : a.NextChargeTick;
                    Assert.True(s.RunUntil(() => s.World.Tick >= back - 14, 60_000));
                    s.Run(off);
                    int had = s.Corrections.Count, casts = s.Events.Count(e => e.Kind == SimEventKind.CastStarted), at = s.World.Tick;
                    s.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
                    s.Run(1_200);
                    n++;
                    var c = s.Corrections.Skip(had).ToList();
                    if (c.Any(x => x.SizeMm >= 500)) { bad++; most = Math.Max(most, c.Max(x => x.SizeMm)); first += $" [{at - back}: {(s.Events.Count(e => e.Kind == SimEventKind.CastStarted) > casts ? "cast" : "refused")} {c.Max(x => x.SizeMm)}]"; }
                }
                System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("ZZOUT")!, $"edge odd {odd} rtt {rtt}: {bad} of {n} wrong, most {most}{first}\n");
            }
        }
    }
}
