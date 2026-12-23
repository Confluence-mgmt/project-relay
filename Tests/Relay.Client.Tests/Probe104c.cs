using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Client.Tests
{
    public class Probe104c(ITestOutputHelper o)
    {
        [Fact] public void Q1_Prediction()
        {
            foreach (int ms in new[] { 30, 80, 140 }) foreach (string how in new[] { "right click", "attack-move once", "attack-move every 40 ms", "attack-move every 200 ms", "click picks", "idle" }) foreach (string foe in new[] { "stands", "walks away and back" })
            {
                var s = new SmallServer(ms, setUp: w => { w.Heroes[0].Position = new Vec2(0, 0); w.Heroes[3].Position = new Vec2(how == "idle" ? 1_500 : 4_000, 0); }); s.Run(1_000);
                var starts = new HashSet<int>(); int shown = 0, twice = 0; bool was = false; var bases = new Dictionary<int, int>(); int lastStart = -100; var begin = s.World.Tick;
                if (how == "idle") s.Client.HitsBack = true; else if (how == "right click") s.Client.Attack(4); else s.Client.AttackMove(new Vec2(how == "click picks" ? 4_000 : 14_000, 0));
                for (int t = 0; t < 8_000; t += 20)
                {
                    foreach (var h in s.World.Heroes) h.Hp = h.MaxHp;
                    if (foe != "stands") { int k = t / 1_000 % 2; var p = s.World.Heroes[3].Position; s.World.Heroes[3].Position = p + new Vec2(k == 0 ? 60 : -60, 0); }
                    if (how == "attack-move every 40 ms" && t % 40 == 0 || how == "attack-move every 200 ms" && t % 200 == 0) s.Client.AttackMove(new Vec2(14_000, 0));
                    s.Run(20); bool now = s.Own.Windup.HasValue; if (now) { int st = s.Own.Windup!.Value.StartTick; if (!was || Math.Abs(st - lastStart) > 3) { shown++; if (Math.Abs(st - lastStart) < 20 && lastStart > 0) twice++; } lastStart = st; } was = now;
                }
                int real = s.Events.Count(e => e.Kind == SimEventKind.AttackStarted && e.SourceId == 1), cancelled = s.Events.Count(e => e.Kind == SimEventKind.AttackCancelled && e.SourceId == 1);
                o.WriteLine($"{ms} ms, {how}, he {foe}: blows {real} (cancelled {cancelled}), shown {shown}, twice within 20 ticks {twice}; corrections {s.Corrections.Count}, largest {s.Corrections.Select(c => c.SizeMm).DefaultIfEmpty().Max()} mm, faults {s.Own.Faults}");
            }
        }
    }
}
