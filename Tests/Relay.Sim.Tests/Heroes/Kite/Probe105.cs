using Relay.Sim.Tests.Combat;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Heroes.Kite
{
    public class Probe105(ITestOutputHelper o)
    {
        static Vec2 At(int x, int y) => new(x, y);
        static double Phi(double z) { double s = 0; for (double x = -6; x < z; x += 0.01) s += Math.Exp(-x * x / 2) * 0.01 / Math.Sqrt(2 * Math.PI); return s; }
        [Fact] public void A_People()
        {
            var threats = new (string Name, HeroDef Who, Verb Verb, int Mm)[] { ("Jinwoo fist 1.8 m", JinwooKit.Practice, Verb.AttackTarget, 1_800), ("Jinwoo Q 1.8 m", JinwooKit.Practice, Verb.CastQ, 1_800), ("Jinwoo R 6 m", JinwooKit.Practice, Verb.CastR, 6_000), ("Braum blow 1.8 m", BraumKit.Practice, Verb.AttackTarget, 1_800), ("Braum Q 1.8 m", BraumKit.Practice, Verb.CastQ, 1_800), ("Braum E 4 m", BraumKit.Practice, Verb.CastE, 4_000), ("Kite arrow 6 m", KiteKit.Practice, Verb.AttackTarget, 6_000), ("Kite Q 8 m", KiteKit.Practice, Verb.CastQ, 8_000), ("Kite R 10 m", KiteKit.Practice, Verb.CastR, 10_000) };
            o.WriteLine($"window {KiteKit.Practice.W!.Guard!.Value.WindowTicks}, half angle {KiteKit.Practice.W.Guard.Value.HalfAngleDegrees}");
            foreach (var (name, who, verb, mm) in threats)
            {
                bool Blocks(int press, int aimX) { var m = new PracticeMatch(KiteKit.Practice, who, At(mm, 0)); if (press == 0) m.At(0, Verb.CastW, aimX); m.At(0, verb, -1_000, 0, verb == Verb.AttackTarget ? 1 : 0, 3); if (press > 0) m.At(press, Verb.CastW, aimX); m.Until(75); return m.Events.Any(e => e.Kind == SimEventKind.Blocked && e.TargetId == 1); }
                var none = new PracticeMatch(KiteKit.Practice, who, At(mm, 0)); none.At(0, verb, -1_000, 0, verb == Verb.AttackTarget ? 1 : 0, 3).Until(75); int hit = none.LossesOf(none.Hero).Select(l => l.Tick).DefaultIfEmpty(-1).First();
                var ok = Enumerable.Range(0, 60).Select(p => Blocks(p, 1_000)).ToArray(); var away = Enumerable.Range(0, 60).Select(p => Blocks(p, -1_000)).ToArray();
                double React(int ms, bool[] w) { double s = 0; for (int t = 0; t < 60; t++) if (w[t]) { double from = (t - 1) * 1000 / 30.0 - ms - 66, to = t * 1000 / 30.0 - ms - 66; s += Phi((to - 250) / 50) - Phi((from - 250) / 50); } return 100 * s; }
                double Guess(double sd) { int win = KiteKit.Practice.W!.Guard!.Value.WindowTicks; double c = hit - (win - 1) / 2.0, s = 0; for (int t = 0; t < 60; t++) { bool isIn = t <= hit && t > hit - win; if (isIn) s += Phi((t + 0.5 - c) * 1000 / 30 / sd) - Phi((t - 0.5 - c) * 1000 / 30 / sd); } return 100 * s; }
                o.WriteLine($"{name}: first hit on tick {hit}; seen and pressed at 30/80/140 ms: {React(30, ok):0}/{React(80, ok):0}/{React(140, ok):0}%, cursor away from him {React(30, away):0}/{React(80, away):0}/{React(140, away):0}%; expected blow, error 80 / 120 / 200 ms: {Guess(80):0}/{Guess(120):0}/{Guess(200):0}%");
            }
        }
        [Fact] public void B_Once()
        {
            foreach (var (name, hits) in new (string, (int Tick, int Source, bool Can, Vec2 From)[])[] { ("five heroes and minion on one tick", new[] { (4, 4, true, At(1000, 0)), (4, 5, true, At(-1000, 0)), (4, 6, true, At(0, 1000)) }), ("unblockable and blockable on one tick", new[] { (4, 4, false, At(1000, 0)), (4, 5, true, At(-1000, 0)) }), ("on her own spot", new[] { (4, 4, true, At(0, 0)) }), ("first tick", new[] { (2, 4, true, At(0, -1000)) }), ("last tick 16", new[] { (16, 4, true, At(-1, -1000)) }), ("tick 17", new[] { (17, 4, true, At(-1, -1000)) }) })
            { var b = new UnitBattle(hero: KiteKit.Practice).Place(0, 0, 0); foreach (var g in hits.GroupBy(h => h.Tick)) b.Units.At(g.Key, t => { int n = 0; foreach (var h in g) t.Hits.Add(new PendingHit(90 + n++, h.Source, 1, 20, canBeBlocked: h.Can, toSource: h.From)); }); b.Until(2).Send(0, Verb.CastW, x: 1_000).Until(20); o.WriteLine($"{name}: {string.Join(" ", b.Hits.Select(h => $"{h.Kind}@{h.Tick}"))}"); }
        }
        [Fact] public void C_Presses()
        {
            string Say(PracticeMatch m) => $"casts {string.Join(",", m.Events.Where(e => e.Kind == SimEventKind.CastStarted && e.SourceId == 1).Select(e => e.Tick))} blows {string.Join(",", m.TicksOf(SimEventKind.AttackStarted))} refused {string.Join(",", m.Refusals.Select(r => $"{r.Tick}:{r.Reason}"))} charges {m[AbilitySlot.W].Charges} next {m[AbilitySlot.W].NextChargeTick}";
            PracticeMatch New() => new(KiteKit.Practice, TestWorlds.Fighter(), At(5_000, 0));
            o.WriteLine("W, W 1 tick later: " + Say(New().At(0, Verb.CastW, 1).At(1, Verb.CastW, 1).Until(400))); o.WriteLine("W twice on one tick: " + Say(New().At(0, Verb.CastW, 1).At(0, Verb.CastW, 1).Until(400))); o.WriteLine("W, W 5 ticks before it is ready: " + Say(New().At(0, Verb.CastW, 1).At(325, Verb.CastW, 1).Until(400))); o.WriteLine("W, W 4 before: " + Say(New().At(0, Verb.CastW, 1).At(326, Verb.CastW, 1).Until(400)));
            o.WriteLine("W, then Q on 2, W on 4 (refused must not take Q away): " + Say(New().At(0, Verb.CastW, 1).At(2, Verb.CastQ, 1).At(4, Verb.CastW, 1).Until(60))); o.WriteLine("W, attack on 2: " + Say(New().At(0, Verb.CastW, 1).At(2, Verb.AttackTarget, target: 4).Until(40))); o.WriteLine("Q, then W on 3: " + Say(New().At(0, Verb.CastQ, 1).At(3, Verb.CastW, 1).Until(60))); o.WriteLine("W, recall on 3, recall on 15: " + Say(New().At(0, Verb.CastW, 1).At(3, Verb.Recall).Until(14)));
            // stunned by the second hit: does the spin and the guard end, do kept presses come
            var s = New(); s.At(0, Verb.CastW, 1).At(1, Verb.CastQ, 1).Until(3); s.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 20) }; s.Until(5); o.WriteLine($"stunned in the spin: cast {s.Hero.Cast.HasValue} guard {s.Hero.Guard.HasValue}; {Say(s.Until(60))}");
        }
    }
}
