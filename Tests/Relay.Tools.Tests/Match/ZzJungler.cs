using System.Text;
using Relay.Sim;
namespace Relay.Tools.Tests.Matches
{
    public class ZzJungler
    {
        [Fact]
        public void Look()
        {
            var o = new StringBuilder();
            foreach (ulong seed in new ulong[] { 6605 })
            {
                var last = new Vec2[6]; var walked = new long[6]; var still = new int[6]; var longest = new int[6]; var camps = new int[6]; var died = new int[6]; var hits = new int[6];
                void Watch(Simulation s, TickData t)
                {
                    var w = s.World;
                    foreach (var d in t.Deaths) { if (d.Kind == UnitKind.Camp && EntityIds.IsHero(d.KillerId)) camps[d.KillerId - 1]++; }
                    foreach (var e in t.Events) if (e.Kind == SimEventKind.Damage && EntityIds.IsHero(e.SourceId)) hits[e.SourceId - 1]++;
                    for (int i = 0; i < 6; i++)
                    {
                        int d = (int)(w.Heroes[i].Position - last[i]).Length; if (d < 1000) walked[i] += d;
                        still[i] = d == 0 && w.Heroes[i].IsAlive && !w.Heroes[i].Cast.HasValue ? still[i] + 1 : 0; longest[i] = Math.Max(longest[i], still[i]); last[i] = w.Heroes[i].Position;
                    }
                    if (w.Tick % 900 == 0) { foreach (int i in new[] { 1, 4 }) o.AppendLine($"{w.Tick / 1800.0:0.0} seat {i}: hp {w.Heroes[i].Hp * 100 / w.Heroes[i].MaxHp}% at {w.Heroes[i].Position} order {w.Heroes[i].Order} {w.Heroes[i].OrderTargetId} walked {walked[i] / 1000} m, camps {camps[i]}, hits {hits[i]}, longest still {longest[i]}"); Array.Clear(walked); Array.Clear(hits); Array.Clear(longest); }
                }
                var r = WholeMatch.Play(seed, new BotCrewSheet("b", BotSkill.Regular), new BotCrewSheet("a", BotSkill.Regular), Watch);
                o.AppendLine($"{seed}: ticks {r.Ticks} winner {r.Winner} takedowns {string.Join(",", r.Takedowns)} last hits {string.Join(",", r.LastHits)} camps {string.Join(",", r.Camps)} orders {string.Join(",", r.Orders)}");
                foreach (int i in new[] { 1, 4 }) o.AppendLine($"  modes {i}: {string.Join(", ", r.Modes[i].OrderByDescending(m => m.Value).Select(m => $"{m.Key} {m.Value * 100 / r.Ticks}%"))}");
            }
            foreach (var r in MatchReport.Play(200, 6_600, BotSkill.Regular, BotSkill.Regular))
                o.AppendLine($"ALL {r.Seed} {r.Ticks / 1800} {r.Camps[1]} {r.Camps[4]} | {r.Takedowns.Sum()}");
            File.WriteAllText("/tmp/jungler.txt", o.ToString());
        }
    }
}
