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
            // 1. a rule bug only while someone walks sideways: Sweep is swallowed when the punch began exactly N ticks before.
            foreach (int since in new[] { 1, 3 })
            foreach (bool walking in new[] { true, false })
                Say($"Sweep swallowed on one tick, {(walking ? "only while walking around" : "always")}, windup {since} old", P(j, b, "jinwoo basic x braum Q"), PlantedStages.Before((w, t) =>
                {
                    HeroState x = w.Heroes[0], y = w.Heroes[3];
                    int off = Math.Abs(x.Position.Y - y.Position.Y), along = Math.Abs(x.Position.X - y.Position.X);
                    if (walking && (off == 0 || off * 2 > along)) return;
                    t.Hits.RemoveAll(h => h.BaseDamage == 155 && (h.TargetId == x.EntityId ? x : y).Windup is AttackWindup u && w.Tick - u.StartTick == since);
                }));
            // 2. charges that meet: one side takes far more.
            foreach (var (d, s) in new[] { (100, 15), (100, 90), (400, 90), (700, 90) })
                Say($"charge {d} damage, stun {s}, against Shoulder", P(b, New("bull", e: Charge(d, s)), "braum E x bull E"));
            // 3. an edge with a long stun on it.
            foreach (int s in new[] { 15, 90 })
                Say($"charge 100 damage stun {s}, everyone", Pairs.List(new[] { j, b, k, New("ram", e: Charge(100, s)) }).Where(p => p.B.Id == "ram" && p.PressB.Name == "E" && p.A.Id != "ram"));
            // 4. a guard of one tick, a strike of 300 / 430.
            foreach (int d in new[] { 300, 430 })
                Say($"needle guard against {d}", P(New("heavy", q: Strike(12, d, 18)), New("needle", w: new AbilityDef(200, 0, guard: new GuardDef(1, 60))), "heavy Q x needle W"));
            // 5. dragon's victimhood: long stun and slow from a new hero.
            Say("new long stun and slow on the dragon", Pairs.List(new[] { j, New("mage", q: Strike(8, 60, 14, new HitStatus(StatusKind.Stun, 0, 17)), w: Strike(8, 60, 14, new HitStatus(StatusKind.Slow, 6_000, 36)), e: Strike(8, 60, 14, new HitStatus(StatusKind.Stun, 0, 5))) }).Where(p => p.PressA.Name == "R" && p.B.Id == "mage"));
            // 6. blocks: same taken, far less blocked.
            var wall = New("statue", w: new AbilityDef(200, 40, guard: new GuardDef(6, 60)));
            foreach (int bas in new[] { 140, 10 })
                Say($"blocked {bas}, then 150", P(New("foe", q: Strike(6, 150, 12), basic: new BasicAttackDef(bas, 2_000, 10, 3, 0)), wall, "foe basic x statue W"));
            // 7. walked out of, against never came to a blow.
            var v = new Verdict(FlagKind.WalksOutOfIt, "a basic", 100, "accepted");
            Out.AppendLine($"walks out: verdict up to 100 covers 'never came to a blow' (amount 0): {v.Covers(new Flag(FlagKind.WalksOutOfIt, 0, new Scene(1_000), 0, 0, 0, "a basic"))}");
            // 8. both sides of each real limit, on the real table.
            var real = Pairs.PlayAll(Roster.All);
            foreach (var r in Real)
                foreach (int by in new[] { -1, 1 })
                    Out.AppendLine($"limit {r.Flag} | {r.Cause} {r.UpTo}{by:+0;-0}: " + string.Join(" // ", Known.Unjudged(Real.Select(x => x == r ? r with { UpTo = r.UpTo + by } : x).ToList(), real).Select(l => l[..Math.Min(150, l.Length)]).Take(2)));
            foreach (var g in CauseGroup.Of(real).Where(g => g.Kind == FlagKind.OneTickDecides))
                foreach (var (p, f) in g.All) Out.AppendLine($"real {g.Cause} {p.Name} {f.Amount} | {f.Scene} | {f.Offset}");
            File.WriteAllText("/tmp/probe-out.txt", Out.ToString());
        }
    }
}
