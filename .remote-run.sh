export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > Tests/Relay.Sim.Tests/Match/ReviewOracle2.cs <<'CSEND'
using Relay.Sim;
using Relay.Sim.Tests.World;
using Relay.Sim.Tests.Lanes;
using System.Reflection;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Match
{
    public class ReviewOracle
    {
        readonly ITestOutputHelper _o; public ReviewOracle(ITestOutputHelper o) => _o = o;
        static int Price(long own, long[] victims, long[] killers)
        {
            long k = 0, v = 0; foreach (var x in killers) k += x; foreach (var x in victims) v += x;
            long avg = (k - k % 3) / 3, d = own - avg, t = v - k, p;
            if (d > 0) { long m = d < t ? d : t; if (m < 0) m = 0; p = 120 + (m - m % 4) / 4; }
            else { long g = -d; p = 120 - (g - g % 4) / 4; }
            return (int)(p < 60 ? 60 : p > 300 ? 300 : p);
        }
        static (Simulation, StandingUnits) Make(WorldState w)
        { var u = new StandingUnits(); return (new Simulation(w, new StageSet { Lanes = u, Camps = u, Ending = new IdleStages() }, field: TestField.Crossroads), u); }

        [Fact]
        public void Gold_against_my_own_sums()
        {
            var add = typeof(EconomyState).GetMethod("AddGold", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var r = new Random(6767); var n = new SortedDictionary<string, int>(); void C(string s, int a = 1) => n[s] = n.GetValueOrDefault(s) + a;
            var pricesSeen = new HashSet<int>();
            for (int round = 0; round < 2000; round++)
            {
                var world = new WorldState(7, Enumerable.Range(0, 6).Select(_ => TestWorlds.JinwooWithAbilities()).ToArray());
                if (r.Next(2) == 0) world.Tick = 0;
                var (sim, units) = Make(world);
                int start = r.Next(0, 3) * 150;
                while (world.Tick < start) sim.Step(Array.Empty<StampedCommand>());
                int scale = new[] { 5, 300, 1500, 6000 }[r.Next(4)];
                for (int s = 0; s < 6; s++) add.Invoke(world.EconomyMemory, new object[] { s, r.Next(scale) });
                var last = new List<(int Hero, int Tick)>[6]; for (int s = 0; s < 6; s++) last[s] = new();
                // one twin from a clone taken in the middle
                Simulation? twin = null; StandingUnits? twinUnits = null;
                for (int step = 0; step < 90; step++)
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
                        if (now >= world.Heroes[s].ImmuneEndTick && r.Next(round % 2 == 0 ? 25 : 4) == 0)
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
                    units.At(now, t => Land(t, world)); twinUnits?.At(now, t => Land(t, twin!.World));

                    // before
                    var gold = Enumerable.Range(0, 6).Select(s => (long)world.EconomyMemory.GoldOf(s)).ToArray();
                    var hp = new Dictionary<int, int>(); var kindOf = new Dictionary<int, (UnitKind, Team?, Vec2)>();
                    for (int i = 0; i < world.UnitCount; i++) { var u = world.UnitAt(i); hp[u.Id] = u.IsAlive ? u.Hp : 0; kindOf[u.Id] = (u.Kind, u.Team, u.Place); }
                    var tick = sim.Step(Array.Empty<StampedCommand>());
                    if (twin != null) { twin.Step(Array.Empty<StampedCommand>()); Assert.Equal(TestWorlds.Checksum(world), TestWorlds.Checksum(twin.World)); }

                    var want = (long[])gold.Clone(); int deaths = 0, marks = 0, halves = 0;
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
                            if (b > 0 && d > 0) { want[b - 1] += 40; want[d - 1] += 40; C("shared camp"); } else { want[h.S - 1] += 80; C("camp"); }
                            continue;
                        }
                        hp[h.T] = Math.Max(0, left - h.D); bool died = hp[h.T] == 0; bool byHero = h.S <= 6;
                        if (kind == UnitKind.Hero)
                        {
                            int v = h.T - 1;
                            if (byHero) { last[v].RemoveAll(c => c.Hero == h.S); last[v].Add((h.S, now)); }
                            if (!died) continue;
                            deaths++;
                            var fresh = last[v].Where(c => now - c.Tick < 240).ToList(); int taker = byHero ? h.S : fresh.Count > 0 ? fresh[^1].Hero : 0;
                            if (!byHero) C(taker > 0 ? "hero to a unit, paid" : "hero to a unit, nobody"); else C("hero to a hero");
                            if (taker > 0)
                            {
                                int p = Price(gold[v], gold.Skip(v / 3 * 3).Take(3).ToArray(), gold.Skip(3 - v / 3 * 3).Take(3).ToArray()); pricesSeen.Add(p);
                                want[taker - 1] += p;
                                var help = fresh.Select(c => c.Hero).Where(x => x != taker).OrderBy(x => x).ToArray();
                                foreach (int x in help) want[x - 1] += 40 / help.Length;
                            }
                            last[v].Clear();
                            int waited = Math.Min(25, 8 + now / 1350) * 30; Assert.Equal(now + waited, world.EconomyMemory.ReturnTickOf(v));
                        }
                        else if (died)
                        {
                            int full = kind == UnitKind.MeleeMinion ? 16 : kind == UnitKind.RangedMinion ? 20 : 32;
                            if (byHero) { want[h.S - 1] += full; continue; }
                            double best = 1e18; int who = -1;
                            foreach (var x in world.Heroes) { if (!x.IsAlive || x.Team == team) continue; double d = Math.Pow(x.Position.X - place.X, 2) + Math.Pow(x.Position.Y - place.Y, 2); if (d <= 1e8 && d < best) { best = d; who = x.Seat; } }
                            if (who >= 0) { want[who] += full / 2; halves++; C("half"); } else C("half to nobody");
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
                    C("ticks");
                }
            }
            _o.WriteLine(string.Join("; ", n.Select(p => p.Key + "=" + p.Value)) + $"; different prices {pricesSeen.Count} from {pricesSeen.Min()} to {pricesSeen.Max()}");
            // pure formula, millions
            for (int i = 0; i < 2_000_000; i++)
            {
                int sc = new[] { 10, 400, 2000, 20000 }[r.Next(4)]; var a = Enumerable.Range(0, 3).Select(_ => (long)r.Next(sc)).ToArray(); var b = Enumerable.Range(0, 3).Select(_ => (long)r.Next(sc)).ToArray();
                Assert.Equal(Price(a[0], a, b), GoldRules.PriceOf((int)a[0], (int)a.Sum(), (int)b.Sum()));
            }
        }

        static void Mirrored(WorldState w, bool gold)
        {
            foreach (var lane in new[] { SmithLane.Upper, SmithLane.Lower })
            {
                var b = w.Minions.Where(m => m.Lane == lane && m.Team == Team.Blue).ToArray(); var r = w.Minions.Where(m => m.Lane == lane && m.Team == Team.Red).ToArray();
                if (b.Length != r.Length) Assert.Fail($"{w.Tick}: {b.Length} and {r.Length}");
                for (int i = 0; i < b.Length; i++) if (b[i].Place != new Vec2(-r[i].Place.X, r[i].Place.Y) || b[i].State.Hp != r[i].State.Hp || b[i].Path.Side != r[i].Path.Side) Assert.Fail($"{w.Tick}: {b[i].Place} {r[i].Place} {b[i].State.Hp} {r[i].State.Hp} {b[i].Path.Side} {r[i].Path.Side}");
            }
            for (int s = 0; s < 3; s++) if (w.Heroes[s].Position != new Vec2(-w.Heroes[s + 3].Position.X, w.Heroes[s + 3].Position.Y)) Assert.Fail($"{w.Tick}: heroes {s} {w.Heroes[s].Position} {w.Heroes[s + 3].Position}");
        }

        [Fact]
        public void Mirrored_matches()
        {
            for (int seed = 900; seed < 908; seed++)
            {
                var r = new Random(seed); var match = new LaneMatch(); var lastSeen = new Dictionary<int, (int Born, int Pass, int Flips, int Side, int Late)>();
                while (match.World.Tick < 27_000)
                {
                    int now = match.World.Tick;
                    for (int s = 0; s < 3; s++)
                    {
                        match.World.Heroes[s].ImmuneEndTick = match.World.Heroes[s + 3].ImmuneEndTick = 1_000_000;
                        if (seed == 0 || r.Next(60) != 0) continue;
                        int x = r.Next(2) == 0 ? r.Next(-52_000, -40_000) : r.Next(-60_000, 10_000), y = (r.Next(2) * 2 - 1) * r.Next(22_000, 30_000); if (r.Next(2) == 0) x = -x;
                        match.Send(s, Verb.Move, x: x, y: y).Send(s + 3, Verb.Move, x: -x, y: y);
                    }
                    match.Step(); Mirrored(match.World, false);
                    foreach (var m in match.World.Minions)
                    {
                        if (!lastSeen.TryGetValue(m.Id, out var l)) l = (now, 0, 0, m.Path.Side, 0);
                        if (l.Side != m.Path.Side) { l.Flips++; l.Side = m.Path.Side; }
                        if (l.Pass == 0 && m.Place.X * (m.Team == Team.Blue ? 1 : -1) > -42_000) l.Pass = now - l.Born;
                        l.Late = now - l.Born; lastSeen[m.Id] = l;
                    }
                }
                _o.WriteLine($"mirror seed {seed}: minions {lastSeen.Count}, never passed {lastSeen.Values.Count(l => l.Pass == 0)} of them oldest {lastSeen.Values.Where(l => l.Pass == 0).Select(l => l.Late).DefaultIfEmpty().Max()}, slowest pass {lastSeen.Values.Max(l => l.Pass)}, most flips {lastSeen.Values.Max(l => l.Flips)}, flips in all {lastSeen.Values.Sum(l => l.Flips)}, overlap {match.DeepestOverlap}");
            }
        }

        [Theory] [InlineData(0)] [InlineData(1)] [InlineData(3)]
        public void Wedges(int mode)
        {
            int bad = 0, stuck = 0, flipsMost = 0, slowest = 0; var which = new List<string>();
            for (int seed = 5000; seed < 5120; seed++)
                foreach (var team in new[] { Team.Blue, Team.Red })
                {
                    var r = new Random(seed * 7919 + mode); int e = team == Team.Blue ? 1 : -1, seat = (team == Team.Blue) == (mode != 1) ? 3 : 0;
                    var match = new LaneMatch(onlyWavesOf: team);
                    for (int o = 0; o < 6; o++) match.Hero(o, 0, 1_500 * o - 4_000);
                    int px = -r.Next(43_000, 51_000), py = 26_000 + r.Next(-3_200, 3_200);
                    while (!TestField.Map.GridOf(500, 0).Fits(new Vec2(px * e, py))) { px = -r.Next(43_000, 51_000); py = 26_000 + r.Next(-3_200, 3_200); }
                    match.Hero(seat, px * e, py);
                    var born = new HashSet<int>(); var passed = new HashSet<int>(); var side = new Dictionary<int, int>(); var flips = new Dictionary<int, int>();
                    int doneAt = 0;
                    while (match.World.Tick < 4_200)
                    {
                        int now = match.World.Tick;
                        if (now < 2_500 && now % (mode == 3 ? 240 : 90) == 0 && mode != 2) match.Send(seat, Verb.Move, x: (px + r.Next(-2_500, 2_500)) * e, y: Math.Clamp(py + r.Next(-2_000, 2_000), 22_500, 29_500));
                        if (now == 2_500 && mode != 2) match.Send(seat, Verb.Move);
                        match.Step();
                        foreach (var m in match.World.Minions.Where(m => m.Lane == SmithLane.Upper))
                        {
                            if (now < 2_500) born.Add(m.Id);
                            if (side.TryGetValue(m.Id, out int was) && was != m.Path.Side && now > 2_600) flips[m.Id] = flips.GetValueOrDefault(m.Id) + 1;
                            side[m.Id] = m.Path.Side;
                            if (m.Place.X * e > -41_000 && passed.Add(m.Id) && born.Contains(m.Id)) doneAt = now;
                        }
                    }
                    int here = born.Except(passed).Count(id => match.World.TryFind(id, out _)); if (here > 0) { bad++; stuck += here; which.Add($"\n{seed}{team}:{here} hero {match.World.Heroes[seat].Position} order {match.World.Heroes[seat].Order} " + string.Join(" ", match.World.Minions.Where(m => born.Contains(m.Id) && !passed.Contains(m.Id)).Take(9).Select(m => $"{m.Id}@{m.Place.X},{m.Place.Y},s{m.Path.Side}"))); }
                    flipsMost = Math.Max(flipsMost, flips.Values.DefaultIfEmpty().Max()); slowest = Math.Max(slowest, doneAt);
                }
            _o.WriteLine($"wedge mode {mode}: matches with stuck {bad} of 240, stuck {stuck}, most flips after 2600 {flipsMost}, last pass {slowest}; {string.Join(" ", which)}");
        }

        [Fact]
        public void Alone_at_the_gate()
        {
            foreach (var (x, y) in new[] { (-47_086, 23_900), (-47_838, 24_409) })
            foreach (int side in new[] { 1, -1 })
            {
                var m = new LaneMatch(waves: false); for (int o = 0; o < 6; o++) m.Hero(o, 0, 1_500 * o - 4_000);
                m.Minion(Team.Blue, x, y); m.World.Minions[0].Path = new MinionPath { Side = side };
                int flips = 0, was = side; var log = "";
                for (int i = 0; i < 9_000 && m.World.Minions.Length > 0 && m.World.Minions[0].Place.X < -41_000; i++) { m.Step(); if (m.World.Minions.Length == 0) break; var a = m.World.Minions[0]; if (a.Path.Side != was) flips++; was = a.Path.Side; if (i < 130 && i % 5 == 0) log += $" {i}:{a.Place.X},{a.Place.Y},s{a.Path.Side},w{a.Path.WaitEndTick},d{a.Path.Detour}"; }
                _o.WriteLine($"alone {x},{y} side {side}: ends tick {m.World.Tick} at {(m.World.Minions.Length > 0 ? m.World.Minions[0].Place.ToString() : "gone")}, flips {flips};{log}");
            }
            // a grid of starting places around the gate, one minion alone
            foreach (int side in new[] { 1, -1 })
            {
                int tried = 0, stuck = 0; var where = "";
                for (int x = -50_000; x <= -43_000; x += 100) for (int y = 22_400; y <= 29_600; y += 100)
                {
                    if (!TestField.Map.GridOf(350, 0).Fits(new Vec2(x, y))) continue;
                    var m = new LaneMatch(waves: false); for (int o = 0; o < 6; o++) m.Hero(o, 0, 1_500 * o - 4_000);
                    m.Minion(Team.Blue, x, y); m.World.Minions[0].Path = new MinionPath { Side = side }; tried++;
                    while (m.World.Tick < 600 && m.World.Minions[0].Place.X < -41_000) m.StepOnly();
                    if (m.World.Minions[0].Place.X < -41_000) { stuck++; if (stuck < 9) where += $" ({x},{y})"; }
                }
                _o.WriteLine($"alone grid side {side}: {stuck} of {tried} never pass{where}");
            }
            // and one of the wedges over a whole match
            foreach (int seed in new[] { 11, 54 })
            {
                var r = new Random(seed * 31); var m = new LaneMatch(onlyWavesOf: Team.Blue); for (int o = 0; o < 6; o++) m.Hero(o, 0, 1_500 * o - 4_000);
                int px = -r.Next(43_000, 51_000), py = 26_000 + r.Next(-3_200, 3_200);
                while (!TestField.Map.GridOf(500, 0).Fits(new Vec2(px, py))) { px = -r.Next(43_000, 51_000); py = 26_000 + r.Next(-3_200, 3_200); }
                m.Hero(3, px, py); var born = new Dictionary<int, int>(); var worst = "";
                while (m.World.Tick < 26_990)
                {
                    int now = m.World.Tick;
                    if (now < 2_500 && now % 90 == 0) m.Send(3, Verb.Move, x: px + r.Next(-2_500, 2_500), y: Math.Clamp(py + r.Next(-2_000, 2_000), 22_500, 29_500));
                    if (now == 2_500) m.Send(3, Verb.Move);
                    m.Step(); foreach (var a in m.World.Minions) born.TryAdd(a.Id, now);
                    if (now % 5000 == 4999) worst += $" {now}: " + string.Join(" ", m.World.Minions.Where(a => a.Lane == SmithLane.Upper && now - born[a.Id] > 1200 && a.Place.X < -41_000).Select(a => $"{a.Id}@{a.Place} age {now - born[a.Id]}"));
                }
                _o.WriteLine($"alone long seed {seed}:{worst}");
            }
        }

        [Fact]
        public void Phase()
        {
            foreach (int side in new[] { 1, -1 }) foreach (int detour in new[] { 1, -1 })
            {
                var m = new LaneMatch(waves: false); for (int o = 0; o < 6; o++) m.Hero(o, 0, 1_500 * o - 4_000);
                m.Minion(Team.Blue, -47_086, 23_900); m.World.Minions[0].Path = new MinionPath { Side = side, Detour = detour, DetourEndTick = 30 };
                string log = "";
                while (m.World.Tick < 3_000 && m.World.Minions[0].Place.X < -41_000) { int t = m.World.Tick; m.Step(); var p = m.World.Minions[0].Path; if (t < 90 && t % 10 == 0) log += $" {t}:{m.World.Minions[0].Place},s{p.Side},d{p.Detour},w{p.WaitEndTick}"; }
                _o.WriteLine($"phase side {side} detour {detour}: tick {m.World.Tick} at {m.World.Minions[0].Place}{log}");
            }
        }

        [Theory] [InlineData(false)] [InlineData(true)]
        public void Siege(bool friends)
        {
            int bad = 0, held = 0, slow = 0, most = 0, longFlips = 0, all = 0; var which = "";
            for (int seed = 0; seed < 300; seed++)
                foreach (var team in new[] { Team.Blue, Team.Red })
                {
                    var r = new Random(777_000 + seed * 13); int e = team == Team.Blue ? 1 : -1, enemy = team == Team.Blue ? 3 : 0, friend = 3 - enemy;
                    var m = new LaneMatch(onlyWavesOf: team); for (int o = 0; o < 6; o++) m.Hero(o, 0, 1_500 * o - 4_000);
                    var born = new Dictionary<int, int>(); var pass = new Dictionary<int, int>(); var side = new Dictionary<int, int>(); var flips = new Dictionary<int, int>();
                    int n = 0, f = 0;
                    while (m.World.Tick < 6_500)
                    {
                        int now = m.World.Tick;
                        if (now < 4_000 && now % 250 == 0)
                        {
                            n = r.Next(4); f = friends ? r.Next(3) : 0;
                            for (int k = 0; k < 6; k++)
                            {
                                int seat = k < 3 ? enemy + k : friend + k - 3; bool here = k < 3 ? k < n : k - 3 < f; Vec2 p;
                                do p = new Vec2(-r.Next(41_000, 52_000), 26_000 + r.Next(-3_400, 3_400)); while (!TestField.Map.GridOf(500, 0).Fits(new Vec2(p.X * e, p.Y)));
                                if (r.Next(2) == 0) m.Hero(seat, here ? p.X * e : 0, here ? p.Y : 1_500 * seat - 4_000); // dropped in or gone at once
                                else m.Send(seat, Verb.Move, x: here ? p.X * e : 0, y: here ? p.Y : 1_500 * seat - 4_000);
                            }
                        }
                        else if (now < 4_000 && now % 70 == 0 && n > 0) m.Send(enemy + r.Next(n), Verb.Move, x: -r.Next(41_000, 52_000) * e, y: 26_000 + r.Next(-3_400, 3_400));
                        if (now == 4_000) for (int o = 0; o < 6; o++) m.Hero(o, 0, 1_500 * o - 4_000).Send(o, Verb.Stop);
                        m.Step();
                        foreach (var a in m.World.Minions.Where(a => a.Lane == SmithLane.Upper))
                        {
                            born.TryAdd(a.Id, now); if (a.Place.X * e > -41_000) pass.TryAdd(a.Id, now);
                            if (!pass.ContainsKey(a.Id) && now > 4_300 && side.TryGetValue(a.Id, out int was) && was != a.Path.Side) flips[a.Id] = flips.GetValueOrDefault(a.Id) + 1;
                            side[a.Id] = a.Path.Side;
                        }
                    }
                    all += born.Count(b => b.Value < 5_900);
                    var stay = born.Where(b => b.Value < 5_900 && !pass.ContainsKey(b.Key) && m.World.TryFind(b.Key, out _)).ToArray();
                    if (stay.Length > 0) { bad++; held += stay.Length; if (which.Length < 1200) which += $" {seed}{team}:" + string.Join(",", stay.Take(4).Select(b => m.PlaceOf(b.Key).ToString() + "s" + side[b.Key])); }
                    slow = Math.Max(slow, pass.Where(p => born[p.Key] < 4_000).Select(p => p.Value - Math.Max(4_000, born[p.Key])).DefaultIfEmpty().Max());
                    most = Math.Max(most, flips.Values.DefaultIfEmpty().Max()); longFlips += flips.Values.Count(v => v > 6);
                }
            _o.WriteLine($"siege friends {friends}: held in {bad} of 300 matches, {held} of {all} minions; last pass {slow} ticks after they left; most flips at the gate after that {most}, minions with over 6: {longFlips};{which}");
        }
    }
}

CSEND
run() { echo "==== $1"; dotnet test Tests/Relay.Sim.Tests $3 --logger "console;verbosity=detailed" --filter "$2" 2>&1 | grep -E "siege|wedge|mirror|alone|phase|error|Failed|Passed Rel|Total|tick takes|Assert|still|match [0-9]|Most at|gate has" | cut -c1-600; }
run "debug lanes" "FullyQualifiedName~.Lanes."
run "oracle" "FullyQualifiedName~Oracle2.Siege|FullyQualifiedName~Oracle2.Mirrored|FullyQualifiedName~Oracle2.Wedges|FullyQualifiedName~Oracle2.Alone|FullyQualifiedName~Oracle2.Phase" "-c Release"
sed -i 's/StallTicks = 15/StallTicks = 1000000/' Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Lanes/LaneMarch.cs
run "without the rule" "FullyQualifiedName~LaneRulesTests" "-c Release"
