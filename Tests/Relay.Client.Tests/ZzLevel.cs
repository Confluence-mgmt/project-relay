using Relay.Content;
using Relay.Sim;
namespace Relay.Client.Tests
{
    public class ZzLevel
    {
        [Fact]
        public void Levels()
        {
            foreach (var (name, hero) in new[] { ("Jinwoo", JinwooKit.Hero), ("Braum", BraumKit.Hero), ("Kite", KiteKit.Hero) })
            foreach (int rtt in new[] { 30, 80, 140 })
            foreach (bool rises in new[] { false })
            {
                int corr = 0, snaps = 0, faults = 0, casts = 0, r = 0, wrongLevel = 0, most = 0;
                for (int seed = 0; seed < 12; seed++)
                {
                    var rnd = new Random(seed);
                    var s = new SmallServer(rtt, hero, setUp: w => { w.Heroes[0].Position = new Vec2(0, 0); w.Heroes[3].Position = new Vec2(1_800, 0); });
                    s.Run(1_000 + seed * 5);
                    for (int i = 0; i < 80; i++)
                    {
                        
                        s.World.Heroes[3].Hp = s.World.Heroes[3].Def.MaxHp;
                        switch (rnd.Next(7))
                        {
                            case 0: case 1: s.Client.Move(new Vec2(rnd.Next(8_000) - 4_000, rnd.Next(8_000) - 4_000)); break;
                            case 2: s.Client.Attack(4); break;
                            default: s.Client.Cast((AbilitySlot)rnd.Next(4), new Vec2(rnd.Next(2_000) - 1_000, rnd.Next(2_000) - 999)); break;
                        }
                        int had = s.Corrections.Count; var cast = s.Me.Cast?.Slot; s.Run(155 + 5 * rnd.Next(80)); foreach (var c in s.Corrections.Skip(had)) if (c.SizeMm >= 500) System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("ZZOUT")!, $"   {name} rtt {rtt} seed {seed} i {i}: {c.SizeMm} mm at {c.Tick}, his cast at the press {cast}, now {s.Me.Cast?.Slot}, events {string.Join(",", s.Events.Where(e => e.Tick > c.Tick - 20).Select(e => e.Kind + "/" + e.SourceId + "/" + e.Amount + "@" + e.Tick))}\n");
                    }
                    s.Run(400);
                    corr += s.Corrections.Count; snaps += s.Own.Snaps; faults += s.Own.Faults;
                    if (s.Corrections.Count > 0) most = Math.Max(most, s.Corrections.Max(c => c.SizeMm));
                    casts += s.Events.Count(e => e.Kind == SimEventKind.CastStarted && e.SourceId == 1); r += s.Events.Count(e => e.Kind == SimEventKind.CastStarted && e.SourceId == 1 && e.Amount == 3);
                    
                }
                System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("ZZOUT")!, $"{name} rtt {rtt} rises {rises}: corrections {corr} most {most} mm, of 0.5 m {snaps}, faults {faults}, casts {casts}, R {r}, wrong level at the end {wrongLevel}\n");
            }
        }
    }
}
