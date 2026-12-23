using System.Text;
using Relay.Sim;
using Relay.Tools.Matrix;
namespace Relay.Tools.Tests.Matrix
{
    public class ProbeTests
    {
        static readonly StringBuilder Out = new();
        static readonly List<Verdict> Real = Verdict.Read(File.ReadAllLines(Path.Combine(Known.Root(), Known.PagePath)));
        static MatrixHero H(string id) => Roster.All.Single(h => h.Id == id);
        static MatrixHero New(string id, AbilityDef? q = null, AbilityDef? w = null, AbilityDef? e = null, BasicAttackDef? basic = null) => new(id, new HeroDef(2_000, 5_000, 500, basic ?? new BasicAttackDef(100, 2_000, 30, 6, 0), q, w, e, null));
        static AbilityDef Strike(int tick, int damage, int control, HitStatus? s = null, int range = 3_200) => new(200, control, strikes: new StrikeDef(tick, 1, 0, damage, range, 55, s));
        static AbilityDef Charge(int damage, int stun) => new(360, 17, dash: new DashDef(3, 9, 4_000, new DashHitDef(damage, new HitStatus(StatusKind.Stun, 0, stun))));
        static void Say(string what, IEnumerable<PairResult> pairs, Func<StageSet>? stages = null)
        {
            var all = pairs.ToList();
            Parallel.ForEach(all, p => Pairs.Play(p, stages));
            Out.AppendLine($"## {what}");
            foreach (var g in CauseGroup.Of(all))
            {
                var open = g.Open(Real).ToList();
                Out.AppendLine($"  {(open.Count == 0 ? "HIDDEN" : $"OPEN {open.Count}")} {g.Kind} | {g.Cause} | worst {g.Worst} | {g.All.Count} flags in {g.Pairs.Count} pairs: {string.Join(", ", g.Pairs.Select(p => p.Name).Take(4))} | {MatrixPage.Example(g.All.OrderByDescending(a => a.Flag.Amount).Take(1).ToList())}");
            }
        }
        static IEnumerable<PairResult> P(MatrixHero a, MatrixHero b, params string[] names) => Pairs.List(new[] { a, b }).Where(p => names.Contains(p.Name));

        [Fact]
        public void Probe()
        {
            MatrixHero j = H("jinwoo"), b = H("braum"), k = H("kite");

            void Near(string what, IReadOnlyList<PairResult> pairs, Func<StageSet>? stages)
            {
                foreach (var pair in pairs) foreach (var f in pair.Flags.Where(f => f.Kind == FlagKind.OneTickDecides && f.Cause == Causes.Edge))
                {
                    long R(Scene s) => Flags.Result(Exchange.Play(pair.A, pair.PressA, pair.B, pair.PressB, s, f.Offset, stages: stages));
                    long here = R(f.Scene); var flips = new List<string>();
                    foreach (int d in new[] { 5, 20, 50, 100, 200 }) foreach (int g in new[] { -d, d }) if (R(f.Scene with { DistanceMm = f.Scene.DistanceMm + g }) != here) flips.Add($"{g}mm");
                    foreach (int d in new[] { -2, -1, 1, 2 }) { if (f.Scene.AimOff != 0 && R(f.Scene with { AimOff = f.Scene.AimOff + d }) != here) flips.Add($"{d}deg"); if (f.Scene.OtherAimOff != 0 && R(f.Scene with { OtherAimOff = f.Scene.OtherAimOff + d }) != here) flips.Add($"{d}deg'"); }
                    Out.AppendLine($"{what}: {pair.Name} | {f.Scene} | {f.Offset} | {(flips.Count == 0 ? "NEVER FLIPS" : string.Join(" ", flips))}");
                }
            }
            Near("real", Pairs.PlayAll(Roster.All), null);
            foreach (int since in new[] { 1, 3 })
            {
                var st = PlantedStages.Before((w, t) =>
                {
                    HeroState x = w.Heroes[0], y = w.Heroes[3];
                    int off = Math.Abs(x.Position.Y - y.Position.Y), along = Math.Abs(x.Position.X - y.Position.X);
                    if (off == 0 || off * 2 > along) return;
                    t.Hits.RemoveAll(h => h.BaseDamage == 155 && (h.TargetId == x.EntityId ? x : y).Windup is AttackWindup u && w.Tick - u.StartTick == since);
                });
                var ps = P(j, b, "jinwoo basic x braum Q").ToList(); Pairs.Play(ps[0], st); Near("PLANTED", ps, st);
            }
            File.WriteAllText("/tmp/probe-out.txt", Out.ToString());
        }
    }
}
