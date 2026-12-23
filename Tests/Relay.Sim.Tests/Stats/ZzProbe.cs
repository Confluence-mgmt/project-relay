using System.Numerics;
using System.Text;
using Relay.Sim;
using F = Relay.Sim.StatFormulas;
using B = System.Numerics.BigInteger;
namespace Relay.Sim.Tests.Stats
{
    // Written from STATS.md alone: exact fractions, rounded by name.
    public class ZzProbe
    {
        static B Fl(B n, B d) { var q = B.DivRem(n, d, out var r); return r < 0 ? q - 1 : q; }
        static B Up(B n, B d) => -Fl(-n, d);
        static B Near(B n, B d) => Fl(2 * n + d, 2 * d);
        static B Cl(B v, B lo, B hi) => v < lo ? lo : v > hi ? hi : v;
        static readonly B M = 1_000_000, S = 100_000, T = 10_000;
        readonly Random _r = new(4711);
        int N(int kind) => kind switch { 0 => _r.Next(0, 300), 1 => _r.Next(0, 20_000), 2 => _r.Next(0, 2_000_000), 3 => new[] { 0, 1, 99, 100, 101, 9_999, 10_000, 10_001, 99_999, 100_000, 100_001, 999_999, 1_000_000, 1_000_001, int.MaxValue - 1, int.MaxValue }[_r.Next(16)], _ => _r.Next(0, int.MaxValue) };
        int N() => N(_r.Next(5));
        static void Eq(B want, int got, string what) { if (want != got) throw new Exception($"{what}: want {want}, got {got}"); }

        [Fact] public void Formulas()
        {
            for (int i = 0; i < 3_000_000; i++)
            {
                int a = N(), b = N(), c = N(), d = N(); B A = Cl(a, 0, M), C = Cl(c, 0, S), Bb = Cl(b, 0, S);
                Eq(Cl(Near(A * Bb * C * 100, T * T * (100 + Cl(d, 0, M))), 1, M), F.Damage(a, b, c, d), $"damage {a} {b} {c} {d}");
                Eq(Cl(Fl(A * Bb + Cl(c, 0, M) * Cl(d, 0, S), T), 1, M), F.BeforeDefence(a, b, c, d), "before");
                Eq(Cl(Fl(Cl(a, 0, M) * Cl(T - b, 0, T), T) - c, 0, M), F.ResistThatCounts(a, b, c), $"resist {a} {b} {c}");
                Eq(Up((B)a * 100, 100 + Cl(b, 0, M)), F.CooldownTicks(a, b), "cooldown");
                Eq(Fl((B)a * Cl(T - b, 0, T), T), F.HeldTicks(a, b), "held");
                Eq(Cl(Fl(A * Bb, T), 0, M), F.Lifesteal(a, b), "steal");
                Eq(Cl(Fl(A * (T + Bb) * 6000, T * T), 0, M), F.Healing(a, b, true), "cut"); Eq(Cl(Fl(A * (T + Bb), T), 0, M), F.Healing(a, b, false), "heal");
                int sp = _r.Next(2) == 0 ? b : -(b % 12_000); if (a == 0) continue;
                B pace = T + (sp < -9000 ? -9000 : sp);
                Eq(Cl(Fl((B)a * 100 * T, pace), 1200, int.MaxValue), F.BasicHundredths(a, sp), "basic"); Eq(Cl(Fl((B)a * T, pace), 3, int.MaxValue), F.WindupTicks(a, sp), "windup");
                int hp = _r.Next(0, a == int.MaxValue ? a : a + 1); int m2 = Math.Max(1, b);
                Eq(Up((B)hp * m2, a), F.HealthAfterChange(hp, a, m2), "share");
            }
        }

        [Fact] public void Pace_and_meter()
        {
            for (int i = 0; i < 20_000; i++)
            {
                var p = new AttackPace(); B sum = 0; long ticks = 0; var m = new CritMeter(); long filled = 0, crits = 0;
                for (int k = 0; k < 200; k++)
                {
                    if (k > 0 && _r.Next(25) == 0) { sum = 0; ticks = 0; int e0 = _r.Next(1200, 6000); ticks += p.Next(e0, false); sum += e0; }
                    else { int e = _r.Next(1200, 6000); ticks += p.Next(e, k > 0); sum += e; }
                    Eq(Fl(sum, 100), (int)ticks, "pace");
                    int ch = _r.Next(12_000); filled += Math.Min(ch, 10_000); bool n = m.IsNext(ch); bool crit = m.Release(ch); Assert.Equal(n, crit); if (crit) crits++;
                    Assert.Equal(filled / 10_000, crits);
                }
            }
        }

        [Fact] public void Sheets()
        {
            for (int i = 0; i < 300_000; i++)
            {
                var hero = StatTable.Heroes[_r.Next(6)]; int level = 1 + _r.Next(10), size = new[] { 60, 4_000, 900_000, int.MaxValue }[_r.Next(4)];
                var src = Enumerable.Range(0, _r.Next(8)).Select(_ => new StatStack(new StatSource(_r.Next(2) == 0, Enumerable.Range(0, 1 + _r.Next(4)).Select(_ => new StatBonus((StatKind)_r.Next(15), _r.Next(3) == 0 ? -_r.Next(size) : _r.Next(size), (StatBonusKind)_r.Next(4))).ToArray()), _r.Next(20))).ToArray();
                var sheet = new StatSheet(hero, level, src);
                foreach (var stat in Enum.GetValues<StatKind>())
                {
                    B Sum(StatBonusKind k, bool? item = null) { B s = 0; foreach (var x in src) foreach (var y in x.Source.Bonuses) if (y.Stat == stat && y.Kind == k && (item == null || item == x.Source.IsItem)) s += (B)y.Amount * x.Count; return s; }
                    B lv = hero.Of(stat).FirstHundredths + (level - 1) * (B)hero.Of(stat).PerLevelHundredths;
                    B it = Cl(Sum(StatBonusKind.Flat, true), -M, M), ot = Cl(Sum(StatBonusKind.Flat, false), -M, M);
                    B Sh(StatBonusKind k) => Cl(T + Sum(k), 0, S + 0);
                    B Sh2(StatBonusKind k) => Cl(T + Cl(Sum(k), -S * S, S), 0, S);
                    B tot = Fl((lv * Sh2(StatBonusKind.OfLevel) + 100 * it * Sh2(StatBonusKind.OfItems) + 100 * ot * T) * Sh2(StatBonusKind.OfAll), 100 * T * T);
                    B lo = stat == StatKind.Health ? 1 : stat == StatKind.AttackSpeed ? -9000 : 0, hi = stat is StatKind.CritChance or StatKind.ArmorPenetration or StatKind.MagicPenetration or StatKind.Tenacity ? T : M;
                    Eq(Cl(tot, lo, hi), sheet[stat], $"{hero.Name} {level} {stat}");
                    Eq(Cl(Cl(tot, lo, hi) - Cl(lv / 100, lo, hi), 0, M), sheet.Bonus(stat), $"bonus {stat}");
                    Eq(Cl(Fl(it * Sh2(StatBonusKind.OfItems), T), 0, M), sheet.FromItems(stat), $"items {stat}");
                }
            }
        }

        class Holder { public HeroLevel Level { get; set; } public CritMeter Meter { get; set; } }

        [Fact] public void Look()
        {
            var o = new StringBuilder();
            var h = new Holder(); int up = h.Level.Add(100_000); h.Meter.Release(5_000);
            o.AppendLine($"property trap: Add said {up} levels up, the hero is level {h.Level.Level}; meter {h.Meter.FilledBp}");
            foreach (var order in new[] { new[] { 1, 1, -1 }, new[] { 1, -1, 1 }, new[] { 1, 1, 1 } })
                try { var s = new StatSheet(StatTable.Kite, 1, order.Select(sg => new StatStack(new StatSource(true, new StatBonus(StatKind.AbilityPower, sg * int.MaxValue)), int.MaxValue)).Append(new StatStack(new StatSource(true, new StatBonus(StatKind.AbilityPower, order[0] * int.MaxValue)), int.MaxValue)).ToArray()); o.AppendLine($"order {string.Join(',', order)},1: {s[StatKind.AbilityPower]}"); } catch (Exception e) { o.AppendLine($"order {string.Join(',', order)},1: {e.GetType().Name}"); }
            // Swapping an item to and fro.
            int hp = 100; for (int i = 0; i < 200; i++) hp = F.HealthAfterChange(F.HealthAfterChange(hp, 980, 1_060), 1_060, 980); o.AppendLine($"100 health after 200 swaps of an 80 health item: {hp}");
            hp = 100; for (int i = 0; i < 200; i++) hp = F.HealthAfterChange(F.HealthAfterChange(hp, 980, 921), 921, 980); o.AppendLine($"100 health after 200 swaps of a -6% spec: {hp}");
            // Experience: total for a team
            ExperienceTaker H(int id, int lv, bool part = false) => new(id, Team.Blue, default, true, lv, part);
            for (int dead = 1; dead <= 10; dead += 3) o.AppendLine($"dead {dead}: " + string.Join(" | ", new[] { 1, 4, 7, 10 }.Select(lv => $"to {lv}: alone {ExperienceRules.ForHero(dead, Team.Red, default, new[] { H(1, lv) })[0].Hundredths / 100.0}, with a level 10 beside {ExperienceRules.ForHero(dead, Team.Red, default, new[] { H(1, lv), H(2, 10) })[0].Hundredths / 100.0}")));
            o.AppendLine("same hero twice: " + string.Join(" ", ExperienceRules.ForMinion(UnitKind.MeleeMinion, Team.Red, default, new[] { H(1, 1), H(1, 1) }).Select(s => $"{s.HeroId}:{s.Hundredths}")));
            foreach (var hero in StatTable.Heroes) o.AppendLine($"{hero.Name}: windup by level " + string.Join(" ", Enumerable.Range(1, 10).Select(l => F.WindupTicks(hero.WindupTicks, new StatSheet(hero, l, Array.Empty<StatStack>())[StatKind.AttackSpeed]))) + ", basic " + string.Join(" ", Enumerable.Range(1, 10).Select(l => F.BasicHundredths(hero.BasicTicks, new StatSheet(hero, l, Array.Empty<StatStack>())[StatKind.AttackSpeed]))));
            foreach (int far in new[] { int.MaxValue, int.MinValue }) o.AppendLine($"far away {far}: " + ExperienceRules.ForMinion(UnitKind.MeleeMinion, Team.Red, new Vec2(far, far), new[] { H(1, 1) }).Length);
            File.WriteAllText("/tmp/look.txt", o.ToString());
        }
    }
}
