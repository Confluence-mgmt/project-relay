using Relay.Content;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Client.Tests
{
    public class ReviewClientBrush
    {
        private readonly ITestOutputHelper _o; public ReviewClientBrush(ITestOutputHelper o) => _o = o;
        [Fact] public void R_shoot_at_a_revealed_one()
        {
            foreach (var (n, def) in new[] { ("Kite", KiteKit.Practice), ("Jinwoo", JinwooKit.Practice) })
            foreach (int rtt in new[] { 30, 80 }) foreach (bool brush in new[] { true, false })
            {
                Vec2 foe = brush ? new(-21_000, 13_750) : new(-23_500, 13_750); int gap = n == "Kite" ? 5_500 : 2_500;
                var s = new SmallServer(rtt, new HeroDef(1_000_000, def.SpeedMmPerSec, def.RadiusMm, def.Basic, def.Q, def.W, def.E, def.R), MatchMaps.Crossroads.Map, w =>
                { w.Heroes[0].Position = foe - new Vec2(gap, 0); w.Heroes[3].Position = foe; });
                s.Run(1500);
                Assert.True(s.Client.Own!.IsKnown);
                s.Order(3, Verb.CastW, 0, new Vec2(-1, 0)); // shows himself, and stays
                s.Run(300);
                Assert.True(s.Client.Attack(4));
                int c0 = s.Corrections.Count, frames = 0, shotFrames = 0, serverFrames = 0; long off = 0;
                s.Run(4000, () => { frames++; if (s.Own.Windup.HasValue) shotFrames++; if (s.Me.Windup.HasValue) serverFrames++; long d = (s.Own.Position - s.Me.Position).Length; if (d > off) off = d; });
                _o.WriteLine($"REVC {n} rtt {rtt} brush {brush}: shown {Vision.IsRevealed(s.World.Heroes[3].BrushRevealEndTick, s.World.Tick)}, corrections {s.Corrections.Count - c0}, biggest {(s.Corrections.Count > c0 ? s.Corrections.Skip(c0).Max(c => c.SizeMm) : 0)} mm, farthest {off} mm, windup drawn {shotFrames * 100 / frames}% of frames, server {serverFrames * 100 / frames}%, snaps {s.Own.Snaps}");
            }
        }
    }
}
