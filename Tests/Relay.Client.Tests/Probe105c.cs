using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Client.Tests
{
    public class Probe105c(ITestOutputHelper o)
    {
        [Fact] public void D_Agree()
        {
            foreach (int ms in new[] { 30, 80, 140 }) foreach (string how in new[] { "walks, W", "walks, W twice", "W, then Q in it", "W, then E in it", "W, then attack in it", "W with a kept shot", "W, hit once", "W, hit twice" })
            {
                var s = new SmallServer(ms, KiteKit.Practice, setUp: w => { w.Heroes[0].Position = default; w.Heroes[3].Position = new Vec2(6_000, 0); w.Heroes[4].Position = new Vec2(-6_000, 500); }); s.Run(1_000); s.Client.Move(new Vec2(0, 25_000)); s.Run(400);
                if (how.Contains("hit")) { s.Order(3, Verb.AttackTarget, 1, default); if (how.Contains("twice")) s.Order(4, Verb.AttackTarget, 1, default); s.Run(33); }
                s.Client.Cast(AbilitySlot.W, new Vec2(-1_000, 0)); s.Run(40); if (how.Contains("twice") && !how.Contains("hit")) { s.Client.Cast(AbilitySlot.W, new Vec2(-1_000, 0)); s.Run(60); s.Client.Cast(AbilitySlot.W, new Vec2(1_000, 0)); }
                bool cast = s.Own.Cast.HasValue; s.Run(100); if (how.Contains("then Q")) s.Client.Cast(AbilitySlot.Q, new Vec2(1_000, 0)); if (how.Contains("then E")) s.Client.Cast(AbilitySlot.E, new Vec2(1_000, 0)); if (how.Contains("attack")) s.Client.Attack(4);
                int shown = 0; bool was = false; for (int t = 0; t < 2_500; t += 5) { s.Run(5); bool now = s.Own.Cast.HasValue; if (now && !was) shown++; was = now; }
                o.WriteLine($"{ms} ms, {how}: at once {cast}; server casts {string.Join(",", s.Events.Where(e => e.Kind == SimEventKind.CastStarted && e.SourceId == 1).Select(e => $"{(AbilitySlot)e.Amount}@{e.Tick}"))}, blocked {s.Events.Count(e => e.Kind == SimEventKind.Blocked && e.TargetId == 1)}, hurt {s.Events.Count(e => e.Kind == SimEventKind.Damage && e.TargetId == 1)}; corrections {s.Corrections.Count}, largest {s.Corrections.Select(c => c.SizeMm).DefaultIfEmpty().Max()} mm, shown {shown}, faults {s.Own.Faults}, apart at the end {(s.Own.Position - s.Me.Position).Length}");
            }
        }
        [Fact] public void E_Random()
        {
            foreach (int ms in new[] { 30, 80, 140 }) { int n = 0, big = 0, most = 0, faults = 0; long blocks = 0; for (int seed = 0; seed < 25; seed++) { var r = new Random(seed); var s = new SmallServer(ms, KiteKit.Practice, setUp: w => { w.Heroes[0].Position = default; w.Heroes[3].Position = new Vec2(4_000, 0); }); s.Run(1_000); for (int k = 0; k < 40; k++) { foreach (var h in s.World.Heroes) h.Hp = h.MaxHp; var to = new Vec2(r.Next(-4_000, 4_000), r.Next(-4_000, 4_000)); switch (r.Next(6)) { case 0: case 1: s.Client.Cast(AbilitySlot.W, to); break; case 2: s.Client.Attack(4); break; case 3: s.Client.Cast((AbilitySlot)r.Next(3), to); break; default: s.Client.Move(to); break; } if (r.Next(2) == 0) s.Order(3, Verb.AttackTarget, 1, default); else s.Order(3, Verb.Move, 0, new Vec2(r.Next(-5_000, 5_000), r.Next(-5_000, 5_000))); s.Run(r.Next(60, 500)); } n += s.Corrections.Count; big += s.Corrections.Count(c => c.SizeMm >= 500); most = Math.Max(most, s.Corrections.Select(c => c.SizeMm).DefaultIfEmpty().Max()); faults += s.Own.Faults; blocks += s.Events.Count(e => e.Kind == SimEventKind.Blocked && e.TargetId == 1); } o.WriteLine($"{ms} ms, 25 random matches of 40 presses: {blocks} blocks, {n} corrections, {big} of 0.5 m or more, largest {most} mm, faults {faults}"); }
        }
    }
}
