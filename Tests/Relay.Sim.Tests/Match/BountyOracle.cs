using Relay.Sim;
using Relay.Sim.Tests.World;
using Relay.Sim.Tests.Lanes;
using System.Reflection;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Match
{
    public class BountyOracle
    {
        readonly ITestOutputHelper _o; public BountyOracle(ITestOutputHelper o) => _o = o;
        static (Simulation, StandingUnits) Make(WorldState w)
        { var u = new StandingUnits(); return (new Simulation(w, new StageSet { Lanes = u, Camps = u, Ending = new IdleStages() }, field: TestField.Crossroads), u); }

        [Fact]
        public void Gold_against_my_own_sums()
        {
            var add = typeof(EconomyState).GetMethod("AddGold", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var r = new Random(6767); var n = new SortedDictionary<string, int>(); void C(string s, int a = 1) => n[s] = n.GetValueOrDefault(s) + a;
            var pricesSeen = new HashSet<int>();
            var later = new List<WorldState>();
            foreach (int to in new[] { 0, 5_340, 5_190, 12_000 }) { var w0 = new WorldState(7, Enumerable.Range(0, 6).Select(_ => TestWorlds.JinwooWithAbilities()).ToArray()); var (s0, _) = Make(w0); while (w0.Tick < to) s0.Step(Array.Empty<StampedCommand>()); later.Add(w0); }
            for (int round = 0; round < 900; round++)
            {
                var world = later[round % 4].Clone();
                var (sim, script) = Make(world);
                int start = world.Tick + r.Next(0, 3) * 150;
                while (world.Tick < start) sim.Step(Array.Empty<StampedCommand>());
                
                int scale = new[] { 5, 300, 1500, 6000 }[r.Next(4)]; int floor = r.Next(2) * 2_000; if (r.Next(2) == 0) scale = Math.Min(scale, 300);
                for (int s = 0; s < 6; s++) add.Invoke(world.EconomyMemory, new object[] { s, floor + r.Next(scale) });
                var units = new long[6]; var wait = new long[6]; var fight = new int[6]; var shownNow = new int[6];
                for (int s = 0; s < 6; s++) { units[s] = r.Next(3) == 0 ? 0 : r.Next(-100 * 420, 500 * 420); object hb = new HeroBounty(); typeof(HeroBounty).GetProperty("Units")!.SetValue(hb, (int)units[s]); typeof(EconomyState).GetMethod("SetBounty", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(world.EconomyMemory, new object[] { s, hb }); }
                var last = new List<(int Hero, int Tick)>[6]; for (int s = 0; s < 6; s++) last[s] = new();
                // one twin from a clone taken in the middle
                Simulation? twin = null; StandingUnits? twinUnits = null;
                for (int step = 0; step < 400; step++)
                {
                    int now = world.Tick;
                    if (step == 40) { (twin, twinUnits) = Make(world.Clone()); Assert.Equal(TestWorlds.Checksum(world), TestWorlds.Checksum(twin.World)); }
                    var hits = new List<(int S, int T, int D)>();
                    var worlds = twin == null ? new[] { world } : new[] { world, twin.World };
                    for (int s = 0; s < 6; s++)
                    {
                        if (!world.Heroes[s].IsAlive) continue;
                        Vec2 p = r.Next(3) != 0 ? new Vec2((r.Next(5) == 0 ? -1 : 1) * (s < 3 ? 46_000 : -46_000) + r.Next(-13_000, 13_000), (round % 4 < 2 ? 1 : -1) * 26_000 + r.Next(-9_000, 9_000)) : new Vec2(r.Next(-12_000, 12_000), r.Next(-9_000, 9_000));
                        foreach (var w in worlds) w.Heroes[s].Position = p;
                        if (now >= world.Heroes[s].ImmuneEndTick && r.Next(new[] { 90, 25, 4 }[round / 3 % 3]) == 0)
                            for (int k = r.Next(1, 4); k > 0; k--)
                            {
                                int[] src = { (s < 3 ? 4 : 1) + r.Next(3), (s < 3 ? 4 : 1) + r.Next(3), s < 3 ? 15 : 12, 21, 101 };
                                hits.Add((src[r.Next(5)], s + 1, r.Next(3) == 0 ? 5000 : r.Next(1, 500)));
                            }
                    }
                    for (int k = r.Next(3); k > 0; k--)
                    {
                        var kind = (UnitKind)new[] { (int)UnitKind.MeleeMinion, (int)UnitKind.RangedMinion, (int)UnitKind.SiegeRam }[r.Next(3)]; var team = (Team)r.Next(2);
                        var at = new Vec2(r.Next(-15_000, 15_000), r.Next(-9_000, 9_000)); int id = 0;
                        foreach (var w in worlds) id = w.SpawnMinion(kind, team, SmithLane.Upper, at, Direction.From(new Vec2(1, 0)));
                        for (int q = r.Next(1, 4); q > 0; q--)
                            hits.Add((r.Next(3) == 0 ? (team == Team.Blue ? 4 : 1) + r.Next(3) : new[] { 11, 15, 22, 101, 14 }[r.Next(5)], id, r.Next(2) == 0 ? 5000 : r.Next(100, 900)));
                    }
                    if (r.Next(3) == 0) // gates, with a wave beside so that they can be hurt
                    {
                        int g = new[] { 12, 13, 15, 16 }[r.Next(4)]; bool blue = g < 14;
                        foreach (var w in worlds) w.SpawnMinion(UnitKind.SiegeRam, blue ? Team.Red : Team.Blue, SmithLane.Upper, w.Structures[g - 11].Place + new Vec2(blue ? 3_000 : -3_000, 0), Direction.From(new Vec2(1, 0)));
                        for (int q = r.Next(1, 5); q > 0; q--) hits.Add((r.Next(2) == 0 ? (blue ? 4 : 1) + r.Next(3) : 101, g, r.Next(8) == 0 ? 5000 : r.Next(1, 900)));
                    }
                    if (now > 301 && r.Next(4) == 0) { int c = 21 + r.Next(6); for (int q = r.Next(1, 3); q > 0; q--) hits.Add((1 + r.Next(6), c, 9000)); }
                    hits = hits.OrderBy(_ => r.Next()).ToList();
                    void Land(TickData t, WorldState w) { foreach (var h in hits) t.Hits.Add(new PendingHit(w.TakeCastId(), h.S, h.T, h.D)); }
                    script.At(now, t => Land(t, world)); twinUnits?.At(now, t => Land(t, twin!.World));

                    // before
                    var gold = Enumerable.Range(0, 6).Select(s => (long)world.EconomyMemory.GoldOf(s)).ToArray();
                    var hp = new Dictionary<int, int>(); var kindOf = new Dictionary<int, (UnitKind, Team?, Vec2)>();
                    for (int i = 0; i < world.UnitCount; i++) { var u = world.UnitAt(i); hp[u.Id] = u.IsAlive ? u.Hp : 0; kindOf[u.Id] = (u.Kind, u.Team, u.Place); }
                    var tick = sim.Step(Array.Empty<StampedCommand>());
                    if (twin != null) { twin.Step(Array.Empty<StampedCommand>()); Assert.Equal(TestWorlds.Checksum(world), TestWorlds.Checksum(twin.World)); }

                    var want = (long[])gold.Clone(); var was = (long[])units.Clone();
                    long Cut(int team, long[] g) { long v = g.Skip(team * 3).Take(3).Sum(), k = g.Skip(3 - team * 3).Take(3).Sum(); if (now < 5_400) return 100; if (v <= k) return 0; decimal lead = k == 0 ? 1000m : (v - k) * 100m / k; return lead >= 8 ? 100 : lead >= 6 ? 70 : lead >= 4 ? 40 : lead >= 2 ? 10 : 0; }
                    void Farm(int seat, int g) { wait[seat] += was[seat] < 0 ? g * 60L : g * 21L; } int deaths = 0, marks = 0, halves = 0;
                    var campDone = new HashSet<int>();
                    foreach (var h in hits)
                    {
                        int left = hp.GetValueOrDefault(h.T); if (left <= 0) continue;
                        var (kind, team, place) = kindOf[h.T];
                        if (kind == UnitKind.Gate) continue;
                        if (kind == UnitKind.Camp)
                        {
                            if (world.TryFind(h.T, out var post) && post.IsAlive || !campDone.Add(h.T)) continue;
                            var on = hits.Where(x => x.T == h.T).Select(x => x.S).ToArray(); int b = on.FirstOrDefault(x => x < 4), d = on.FirstOrDefault(x => x > 3);
                            if (b > 0 && d > 0) { want[b - 1] += 40; want[d - 1] += 40; Farm(b - 1, 40); Farm(d - 1, 40); C("shared camp"); } else { want[h.S - 1] += 80; Farm(h.S - 1, 80); C("camp"); }
                            continue;
                        }
                        hp[h.T] = Math.Max(0, left - h.D); bool died = hp[h.T] == 0; bool byHero = h.S <= 6;
                        if (kind == UnitKind.Hero)
                        {
                            int v = h.T - 1;
                            if (byHero) { last[v].RemoveAll(c => c.Hero == h.S); last[v].Add((h.S, now)); fight[v] = fight[h.S - 1] = now + 150; }
                            if (!died) continue;
                            deaths++;
                            var fresh = last[v].Where(c => now - c.Tick < 240).ToList(); int taker = byHero ? h.S : fresh.Count > 0 ? fresh[^1].Hero : 0;
                            if (!byHero) C(taker > 0 ? "hero to a unit, paid" : "hero to a unit, nobody"); else C("hero to a hero");
                            if (taker > 0)
                            {
                                decimal head = was[v] / 420m, over = Math.Min(280m, Math.Max(0m, head - 40m)); long cut = Cut(v / 3, gold);
                                int extra = (int)Math.Floor(over * cut / 100m), p = head < 0 ? Math.Max(20, (int)Math.Floor(120m + head)) : 120 + extra; if (head < 0) extra = 0; pricesSeen.Add(p); if (extra > 0) C("shutdown cut " + cut); if (extra == 280) C("full shutdown");
                                if (head < 0) C("discount");
                                want[taker - 1] += p; wait[taker - 1] += was[taker - 1] < 0 ? p * 84L : (p - extra) * 140L; long given = p;
                                var help = fresh.Select(c => c.Hero).Where(x => x != taker).OrderBy(x => x).ToArray(); int all = Math.Min(60, p / 2);
                                for (int q0 = 0; q0 < help.Length; q0++) { int x = help[q0], g = help.Length == 2 ? (q0 == 0 ? all - all / 2 : all / 2) : all; want[x - 1] += g; given += g; wait[x - 1] += g * (was[x - 1] < 0 ? 84L : 140L); }
                                units[v] = head > 40m ? Math.Max(0, was[v] - 320 * 420) : Math.Max(-42_000, was[v] - given * 120);
                                if (help.Length == 2) C("two helpers"); if (was[v] > 320 * 420) C("carried over");
                            }
                            last[v].Clear();
                            int waited = Math.Min(25, 8 + now / 1350) * 30; Assert.Equal(now + waited, world.EconomyMemory.ReturnTickOf(v));
                        }
                        else if (died)
                        {
                            int full = kind == UnitKind.MeleeMinion ? 16 : kind == UnitKind.RangedMinion ? 20 : 32;
                            if (byHero) { want[h.S - 1] += full; Farm(h.S - 1, full); continue; }
                            double best = 1e18; int who = -1;
                            foreach (var x in world.Heroes) { if (!x.IsAlive || x.Team == team) continue; double d = Math.Pow(x.Position.X - place.X, 2) + Math.Pow(x.Position.Y - place.Y, 2); if (d <= 1e8 && d < best) { best = d; who = x.Seat; } }
                            if (who >= 0) { want[who] += full / 2; Farm(who, full / 2); halves++; C("half"); } else C("half to nobody");
                        }
                    }
                    foreach (int g in new[] { 12, 13, 15, 16 })
                    {
                        int before = kindOf.ContainsKey(g) ? hp[g] : 0, after = world.Structures[g - 11].State.Hp; if (before == after) continue;
                        int first = g < 14 ? 3 : 0; int m = 0; foreach (int mark in new[] { 1800, 1200, 600 }) if (before > mark && after <= mark) m++;
                        var near = world.Heroes.Where(x => x.IsAlive && x.Seat / 3 * 3 == first && Math.Pow(x.Position.X - world.Structures[g - 11].Place.X, 2) + Math.Pow(x.Position.Y - world.Structures[g - 11].Place.Y, 2) <= 144e6).ToArray();
                        foreach (var x in near) want[x.Seat] += m * 60 / near.Length;
                        marks += m; if (m > 1) C("several marks"); if (m > 0) C($"mark with {near.Length} near");
                        if (after == 0) { for (int s = first; s < first + 3; s++) want[s] += 60; C("gate fell"); }
                    }
                    if (now >= 300 && now % 30 == 0) { for (int s = 0; s < 6; s++) want[s]++; if (deaths > 1 && marks > 0 && halves > 0) C("all on one tick"); }
                    if (deaths > 1) C("several deaths"); if (deaths > 1 && marks > 0 && halves > 0) C("deaths, marks and halves");
                    var got = Enumerable.Range(0, 6).Select(s => (long)world.EconomyMemory.GoldOf(s)).ToArray();
                    Assert.True(want.SequenceEqual(got), $"round {round} tick {now}: want {string.Join(",", want)} got {string.Join(",", got)} from {string.Join(",", gold)} hits {string.Join(" ", hits)}");
                    for (int s = 0; s < 6; s++) if (now >= fight[s]) { units[s] += wait[s]; wait[s] = 0; }
                    if (deaths > 0 || now % 900 == 0) for (int s = 0; s < 6; s++) { decimal sh = Math.Min(280m, Math.Max(0m, units[s] / 420m - 40m)) * Cut(s / 3, got) / 100m; shownNow[s] = (int)Math.Floor(sh / 20m + 0.5m) * 20; if (shownNow[s] > 0) C("shown"); }
                    for (int s = 0; s < 6; s++) { var x = world.EconomyMemory.BountyOf(s); Assert.True((units[s], wait[s], shownNow[s]) == ((long)x.Units, (long)x.WaitingUnits, x.ShownGold), $"round {round} tick {now} seat {s}: want {units[s]} {wait[s]} {shownNow[s]} got {x.Units} {x.WaitingUnits} {x.ShownGold}"); }
                    C("ticks");
                }
            }
            _o.WriteLine(string.Join("; ", n.Select(p => p.Key + "=" + p.Value)) + $"; different prices {pricesSeen.Count} from {pricesSeen.Min()} to {pricesSeen.Max()}");
        }
    }
}
