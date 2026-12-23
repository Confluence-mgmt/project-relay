using System.Text;
using Relay.Sim;
using Relay.Tools.Matrix;
namespace Relay.Tools.Tests.Matrix
{
    public class ProbeTests
    {
        static readonly StringBuilder Out = new();
        static readonly List<Verdict> Real = Verdict.Read(File.ReadAllLines(Path.Combine(Known.Root(), Known.PagePath)));
        static MatrixHero New(string id, AbilityDef? q = null, AbilityDef? e = null) => new(id, new HeroDef(2_000, 5_000, 500, new BasicAttackDef(100, 2_000, 30, 6, 0), q, null, e, null));
        static AbilityDef Charge(int damage, int stun) => new(360, 17, dash: new DashDef(3, 9, 4_000, new DashHitDef(damage, new HitStatus(StatusKind.Stun, 0, stun))));
        static void Say(string what, IEnumerable<PairResult> pairs, Func<StageSet>? stages = null)
        {
            foreach (var p in pairs)
            {
                Pairs.Play(p, stages);
                foreach (var f in p.Flags.Where(f => f.Kind == FlagKind.OneTickDecides))
                {
                    Exchange Pl(Scene s, int o) => Exchange.Play(p.A, p.PressA, p.B, p.PressB, s, o, stages: stages);
                    long before = Flags.Result(Pl(f.Scene, f.Offset - 1)), after = Flags.Result(Pl(f.Scene, f.Offset + 1));
                    var n = new List<Scene>();
                    foreach (int w in new[] { -1, 1 }) { n.Add(f.Scene with { DistanceMm = f.Scene.DistanceMm + 50 * w }); if (f.Scene.AimOff != 0) n.Add(f.Scene with { AimOff = f.Scene.AimOff + 2 * w }); if (f.Scene.OtherAimOff != 0) n.Add(f.Scene with { OtherAimOff = f.Scene.OtherAimOff + 2 * w }); }
                    bool strict = n.Any(s => { long r = Flags.Result(Pl(s, f.Offset)); return r == before || r == after; });
                    bool hid = Real.Any(v => v.Covers(f));
                    if (f.Cause == Causes.Edge || f.Cause == Causes.Together || hid) Out.AppendLine($"{(hid ? "HIDDEN" : "OPEN")} {what}: {p.Name} | {f.Cause} {f.Amount} | {f.Scene} | {f.Offset} | nudge gives a neighbour's result: {strict}");
                }
                Out.AppendLine($"  {what}: {p.Name}: {string.Join(", ", p.Flags.Where(f => f.Kind == FlagKind.OneTickDecides).GroupBy(f => f.Cause).Select(g => $"{g.Key} x{g.Count()}"))}");
            }
        }
        [Fact]
        public void Probe()
        {
            MatrixHero j = Roster.All[0], b = Roster.All[1], k = Roster.All[2];
            Say("real", Pairs.List(Roster.All));
            foreach (var (d, s) in new[] { (100, 15), (100, 90), (700, 90) })
                Say($"charge {d}/{s}", Pairs.List(new[] { b, New("bull", e: Charge(d, s)) }).Where(p => p.Name == "braum E x bull E"));
            for (int since = 0; since <= 8; since++)
            {
                int n = since;
                Say($"swallow at {n}", Pairs.List(Roster.All).Where(p => p.Name is "jinwoo basic x braum Q" or "braum basic x braum Q" or "braum Q x kite basic"), PlantedStages.Before((w, t) =>
                {
                    HeroState x = w.Heroes[0], y = w.Heroes[3];
                    int off = Math.Abs(x.Position.Y - y.Position.Y), along = Math.Abs(x.Position.X - y.Position.X);
                    if (off == 0 || off * 2 > along) return;
                    t.Hits.RemoveAll(h => h.BaseDamage == 155 && (h.TargetId == x.EntityId ? x : y).Windup is AttackWindup u && w.Tick - u.StartTick == n);
                }));
            }
            void Trace(string name, Scene s, int from, int to)
            {
                var p = Pairs.List(Roster.All).Single(p => p.Name == name);
                for (int o = from; o <= to; o++)
                {
                    var e = Exchange.Play(p.A, p.PressA, p.B, p.PressB, s, o);
                    Out.AppendLine($"trace {name} {s} {o}: press {e.PressTicks[0]}/{e.PressTicks[1]} " + string.Join("; ", e.Moments.Select(m => $"{m.Tick} {m.By} {m.Kind} {m.Amount}")) + " | apart " + string.Join(" ", e.Frames[0].Zip(e.Frames[1]).Take(50).Select(f => (int)(f.First.Place - f.Second.Place).Length)));
                }
            }
            Trace("jinwoo basic x braum E away", new Scene(2_000, Walk: Walk.Away, OtherWalk: Walk.Closer), -3, 1);
            Trace("kite Q x kite E away", new Scene(5_000, Walk: Walk.Closer, OtherWalk: Walk.Away), 11, 15);
            File.WriteAllText("/tmp/probe-out.txt", Out.ToString());
        }
    }
}
