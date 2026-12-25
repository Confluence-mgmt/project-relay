using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.Movement;
namespace Relay.Sim.Tests.Combat
{
    public class ZReview
    {
        [Fact]
        public void Ways_out()
        {
            var all = new[] { ("jinwoo", JinwooKit.Practice), ("braum", BraumKit.Practice), ("kite", KiteKit.Practice), ("vex", VexKit.Practice) };
            foreach (var (an, a) in all.Where(x => x.Item2.Basic.ProjectileSpeedMmPerSec == 0))
            foreach (var (en, e) in all)
            {
                string line = ""; int wind = a.Basic.WindupTicks;
                foreach (int d in new[] { 1_100, 1_500, a.Basic.RangeMm })
                {
                    line += $" from {d}: walk ";
                    foreach (int extra in new[] { 0, 10, 25 }) // percent faster
                    {
                        var m = new PracticeMatch(a, e, new Vec2(d, 0));
                        if (extra > 0) m.Enemy.SpeedBuff = new SpeedBuff(extra * 100, 99_999);
                        m.At(0, Verb.AttackTarget, target: 4).At(0, Verb.Move, 12_000, seat: 3).Until(wind + 1); line += m.LossesOf(m.Enemy).Length > 0 ? "hit " : "OUT ";
                    }
                    if (en is "vex" or "braum") continue;
                    line += "dash@ ";
                    for (int t = 0; t < wind; t++) { var m = new PracticeMatch(a, e, new Vec2(d, 0)); m.At(0, Verb.AttackTarget, target: 4).At(t, Verb.CastE, 1_000, seat: 3).Until(wind + 1); line += m.LossesOf(m.Enemy).Length > 0 ? "x" : "o"; }
                }
                System.IO.File.AppendAllText("/tmp/zz.txt", $"WAY {CombatStage.HeroReleaseGraceMm} {an} hits {en}:{line}\n");
            }
        }
    }
}
