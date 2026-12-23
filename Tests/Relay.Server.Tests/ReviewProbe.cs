using System.Collections.Concurrent;
using System.Reflection;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Server.Tests
{
    public class ReviewProbe
    {
        private readonly ITestOutputHelper _output;
        private static Vec2 SpawnOf(int seat) => (Vec2)typeof(Crossroads).GetMethod("SpawnOf", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!.Invoke(null, new object[] { seat })!;
        public ReviewProbe(ITestOutputHelper output) => _output = output;
        private static MatchMap Map => MatchMaps.FullCrossroads.Map;

        private sealed class PinnedLanes : ILaneStage
        {
            private readonly ILaneStage _real = new StageSet().Lanes;
            public Dictionary<int, Vec2> Pins { get; } = new();
            public Action<WorldState>? Before { get; set; }
            public void SpawnWaves(WorldState w, TickData t) => _real.SpawnWaves(w, t);
            public void Act(WorldState w, TickData t)
            {
                _real.Act(w, t);
                for (int i = 0; i < w.Minions.Length; i++) if (Pins.TryGetValue(w.Minions[i].Id, out var p)) w.Minions[i].Place = w.Minions[i].StartPlace = p;
            }
            public void AfterHits(WorldState w, TickData t) => _real.AfterHits(w, t);
        }

        private sealed class Match
        {
            public HostRig Rig; public PinnedLanes Lanes = new(); public int[] Seq = new int[6];
            public int[] Read = new int[3];
            public Match(ulong seed)
            {
                var kit = JinwooKit.Practice;
                var defs = Enumerable.Range(0, 6).Select(s => new HeroDef(100_000, kit.SpeedMmPerSec, kit.RadiusMm, s % 3 == 0 ? new BasicAttackDef(76, 7_000, 30, 6, 22_000) : kit.Basic, kit.Q, kit.W, kit.E, kit.R)).ToArray();
                Rig = new HostRig(new MatchSettings { MatchId = 7, StartPlayers = 6, Map = MatchMaps.FullCrossroads }, new Simulation(new WorldState(seed, defs), new StageSet { Lanes = Lanes }, Map));
                for (int s = 0; s < 6; s++)
                {
                    var bad = new LinkConditions(delayMs: 30, jitterMs: 25, lossPerThousand: 200, reorderPerThousand: 100);
                    var c = Rig.Connect(RawClient.JoinFor(s), s == 2 ? bad : null); c.Acknowledges = s != 1;
                }
            }
            public WorldState W => Rig.Host.World;
            public void Give(int seat, (Verb V, int T, Vec2 A) o)
            {
                if (Rig.Clients[seat].Channel.State != ChannelState.Open) return;
                Rig.Clients[seat].Order(++Seq[seat], o.V, o.T, o.A.X, o.A.Y);
            }
        }

        private static Vec2 Spot(RandomStream r, int minX, int maxX)
        {
            while (true)
            {
                var p = new Vec2(minX + r.Next(maxX - minX), r.Next(64_000) - 32_000);
                if (Crossroads.Contains(p) && Map.GridOf(JinwooKit.Hero.RadiusMm, 0).Fits(p)) return p;
            }
        }

        private static (Verb, int, Vec2) Draw(RandomStream r, bool blue, bool jungle)
        {
            int k = r.Next(100);
            if (k < 50)
            {
                int t = r.Next(6) switch { 0 or 1 => (blue ? 4 : 1) + r.Next(3), 2 or 3 => 21 + r.Next(6), 4 => 11 + r.Next(6), _ => 101 + r.Next(60) };
                if (jungle) t = 24 + r.Next(3);
                return (Verb.AttackTarget, t, default);
            }
            if (k < 58) return (Verb.Recall, 0, default);
            if (k < 75) return (Verb.Move, 0, jungle ? Spot(r, 15_000, 60_000) : Spot(r, -40_000, 40_000));
            if (k < 97) return (Verb.CastQ + r.Next(4), 0, new Vec2(r.Next(12_001) - 6_000, r.Next(12_001) - 6_000));
            return (r.Next(2) == 0 ? Verb.Stop : Verb.Hold, 0, default);
        }

        private static List<Viewer> Viewers(WorldState w)
        {
            var v = w.Heroes.Where(h => h.Team == Team.Blue && h.IsAlive).Select(h => new Viewer(h.Position, Vision.HeroRadiusMm)).ToList();
            v.AddRange(w.Structures.Where(s => s.Team == Team.Blue && s.IsAlive).Select(s => new Viewer(s.Place, Vision.StructureRadiusMm)));
            v.AddRange(w.Minions.Where(s => s.Team == Team.Blue && s.IsAlive).Select(s => new Viewer(s.Place, Vision.MinionRadiusMm)));
            return v;
        }
        private static bool Seen(WorldState w, List<Viewer> old, List<Viewer> now, int id)
        {
            if (!w.TryFind(id, out var u)) return false;
            if (u.Kind == UnitKind.Camp && !w.Camps[id - 21].State.IsHere) return false;
            bool rev = Vision.IsRevealed(u.BrushRevealEndTick, w.Tick - 1);
            return old.Concat(now).Any(v => Map.Sight.CanSee(v, u.Place, rev));
        }
        private static string Truth(WorldState w) => string.Join(";", w.Heroes.Take(3).Select(h => $"{h.Position} {h.Hp} {h.Order} {h.MoveGoal} {h.Statuses.Length} {h.Shields.Length}"))
            + "|" + string.Join(";", w.Minions.Where(m => m.Team == Team.Blue).Select(m => $"{m.Place} {m.State.Hp}")) + "|" + string.Join(";", w.Structures.Select(s => s.State.Hp));
        // Red ones in sight, by all that a player could see with his own eyes.
        private static string RedInSight(WorldState w, List<Viewer> old, List<Viewer> now) => string.Join(";", Enumerable.Range(0, w.UnitCount).Select(w.UnitAt).Where(u => u.Team != Team.Blue && !u.IsStructure && Seen(w, old, now, u.Id))
            .Select(u => $"{u.Kind} {u.Place} {u.Hp} {u.MaxHp} " + (u.IsHero ? $"{w.Heroes[u.Id - 1].Facing.X} {w.Heroes[u.Id - 1].Windup.HasValue} {w.Heroes[u.Id - 1].Cast.HasValue} {w.Heroes[u.Id - 1].Statuses.Length} {w.Heroes[u.Id - 1].RecallStartTick}" : u.Kind == UnitKind.Camp ? $"{w.Camps[u.Id - 21].Facing.X} {w.Camps[u.Id - 21].State.Mode}" : $"{w.Minions[w.IndexOfMinion(u.Id)].Facing.X}")).OrderBy(x => x, StringComparer.Ordinal));
        private static string Hps(WorldState w) => string.Join(";", w.Heroes.Take(3).Select(h => $"{h.Hp} {h.Statuses.Length} {h.Shields.Length} {h.Guard.HasValue}")) + string.Join(";", w.Minions.Where(m => m.Team == Team.Blue).Select(m => m.State.Hp)) + string.Join(";", w.Structures.Select(s => s.State.Hp));

        [Fact]
        public void Split()
        {
            int seeds = int.Parse(Environment.GetEnvironmentVariable("SEEDS") ?? "4");
            var ends = new ConcurrentDictionary<string, int>(); var kinds = new ConcurrentDictionary<string, int>(); var leaks = new ConcurrentBag<string>();
            long ticks = 0, bytes = 0, messages = 0, refused = 0, anns = 0; int hunted = 0;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            Parallel.ForEach(Environment.GetEnvironmentVariable("ONLY") is string only ? only.Split(',').Select(int.Parse) : Enumerable.Range(1, seeds), seed =>
            {
                try
                {
                seed += 400_000; Match a = new((ulong)seed), b = new((ulong)seed);
                var both = new[] { a, b };
                bool isLong = seed % 8 == 0;
                var common = new RandomStream((ulong)seed, "common");
                var ra = new RandomStream((ulong)seed, "a"); var rb = new RandomStream((ulong)seed, "b");
                foreach (var m in both) for (int g = 0; g < 9_000 && m.W.Tick < 305; g++) m.Rig.Run(5);
                int stay = seed % 8; // blue near two camps of the east in most pairs, where red works
                Vec2 Near(int c) { Vec2 h = a.W.Camps[c].State.Home; while (true) { var q = h + new Vec2(common.Next(26_000) - 13_000, common.Next(26_000) - 13_000); if (Crossroads.Contains(q) && Map.GridOf(JinwooKit.Hero.RadiusMm, 0).Fits(q)) return q; } }
                for (int s = 0; s < 6; s++) { var p = !isLong && stay < 6 && s < 3 ? Near(3 + common.Next(3)) : isLong ? (s < 3 ? Spot(common, -50_000, -15_000) : Spot(common, 15_000, 55_000)) : s < 3 ? Spot(common, -35_000, 25_000) : Spot(common, -25_000, 45_000); foreach (var m in both) m.W.Heroes[s].Position = p; }
                int split = a.W.Tick + 20 + common.Next(isLong ? 60 : 700), end = split + (isLong ? 4_500 : 900);
                var changed = new HashSet<int>(); bool isSplit = false; int last = a.W.Tick, compared = 0; var log = new List<string>();
                List<Viewer> va = Viewers(a.W), vb = Viewers(b.W);
                string why = "time";
                while (a.W.Tick < end)
                {
                    if (a.Rig.Host.State != HostState.Playing || b.Rig.Host.State != HostState.Playing) { leaks.Add($"seed {seed} HOST STOPPED {a.Rig.Log[^1]} {b.Rig.Log[^1]}"); break; }
                    if (a.W.Tick != last || last == 305)
                    {
                        last = a.W.Tick;
                        for (int s = 0; s < 6; s++)
                        {
                            bool quiet = isLong && s < 3;
                            bool go = common.Next(quiet ? 200 : 15) == 0;
                            var o = Draw(common, s < 3, false);
                            if (quiet && o.Item1 != Verb.AttackTarget) o = (Verb.Hold, 0, default);
                            if (quiet && o.Item2 is < 24) o = (Verb.AttackTarget, 24 + common.Next(3), default);
                            bool own = changed.Contains(s + 1);
                            // Nearly through with it: hidden ones in only one of the two, or not at the same time. Seen ones in both.
                            if (s >= 3 && a.W.Tick > split - 200 && common.Next(own ? 60 : 200) == 0)
                            {
                                int at = a.W.Tick - RecallStage.ChannelTicks + 1 + common.Next(25);
                                if (!own) { foreach (var m in both) Begin(m.W.Heroes[s], at); kinds.AddOrUpdate("recall before", 1, (_, n) => n + 1); }
                                else { int who = common.Next(3); if (who != 0) Begin(b.W.Heroes[s], at); if (who == 0) Begin(a.W.Heroes[s], at); if (who == 2) Begin(a.W.Heroes[s], at + 5); kinds.AddOrUpdate("recall hidden", 1, (_, n) => n + 1); log.Add($"recall {s + 1} {who} at {a.W.Tick}"); }
                                static void Begin(HeroState h, int t) { if (!h.IsAlive || h.Cast.HasValue || h.RecallStartTick.HasValue || t < 0) return; h.Order = OrderKind.None; h.OrderTargetId = h.LostTargetId = 0; h.MoveGoal = null; h.Windup = null; h.BufferedCast = null; h.RecallStartTick = t; }
                            }
                            if (!own) { if (go) { a.Give(s, o); b.Give(s, o); } continue; }
                            if (ra.Next(15) == 0) a.Give(s, Draw(ra, false, ra.Next(4) != 0));
                            if (rb.Next(9) == 0) b.Give(s, Draw(rb, false, rb.Next(4) != 0));
                        }
                        if (a.W.Tick >= split)
                        {
                            // Camps nobody of blue sees, at any time: at home, away from it and fighting, on the way home, or dead, not the same in both.
                            for (int c = 21; c <= 26; c++)
                            {
                                if (changed.Contains(c) || isLong && isSplit || common.Next(isSplit ? 40 : 2) != 0 || Seen(a.W, va, Viewers(a.W), c) || Seen(b.W, vb, Viewers(b.W), c)) continue;
                                if (!a.W.Camps[c - 21].State.CanBeHurt || !b.W.Camps[c - 21].State.CanBeHurt) continue;
                                int x = common.Next(4), y = (x + 1 + common.Next(3)) % 4; bool did = false;
                                foreach (var (w, how) in new[] { (a.W, x), (b.W, y) })
                                {
                                    ref Camp camp = ref w.Camps[c - 21];
                                    if (how == 0) continue; // as it is
                                    Vec2 home = camp.State.Home, to = home; bool ok = false;
                                    for (int i = 0; i < 300 && !ok; i++)
                                    {
                                        int far = how == 2 ? 9_500 : 6_900;
                                        to = home + new Vec2(common.Next(2 * far) - far, common.Next(2 * far) - far); long d = (to - home).LengthSquared;
                                        ok = Crossroads.Contains(to) && Map.GridOf(JinwooKit.Hero.RadiusMm, 0).Fits(to) && (how == 2 ? d > 7_100L * 7_100 : d < 6_900L * 6_900) && !Viewers(w).Any(v => Map.Sight.CanSee(v, to, false));
                                    }
                                    if (!ok) continue;
                                    did = true; camp.Place = camp.StartPlace = to;
                                    camp.State = camp.State.Hit(w.Tick - 1, 5, how == 3 ? 10_000 : 30, false, common.Next(2) == 0).Next;
                                }
                                if (!did) continue;
                                changed.Add(c); log.Add($"camp {c} {x}/{y} at {a.W.Tick}"); kinds.AddOrUpdate($"camp {Math.Min(x, y)}/{Math.Max(x, y)}" + (isSplit ? " later" : ""), 1, (_, n) => n + 1);
                                if (Viewers(a.W).Any(v => Map.Sight.CanSee(v, a.W.Camps[c - 21].State.Home, false))) kinds.AddOrUpdate("camp, home in sight", 1, (_, n) => n + 1);
                            }
                            if (!isSplit)
                            {
                                isSplit = true;
                                var w = b.W;
                                for (int c = 21; c <= 26; c++)
                                {
                                    if (changed.Contains(c) || common.Next(3) == 0 || Seen(a.W, va, Viewers(a.W), c)) continue;
                                    ref Camp camp = ref w.Camps[c - 21];
                                    if (!camp.State.CanBeHurt) continue;
                                    int how = common.Next(3);
                                    camp.State = camp.State.Hit(w.Tick - 1, 5, how == 0 ? 100 : 10_000, false, how == 1).Next;
                                    changed.Add(c); log.Add($"camp {c} {how}"); kinds.AddOrUpdate("camp", 1, (_, n) => n + 1);
                                }
                                for (int n = common.Next(6); n > 0; n--)
                                {
                                    int id = w.SpawnMinion(UnitKind.MeleeMinion + n % 3, Team.Red, SmithLane.Upper, new Vec2(56_000, 5_000 - 700 * n), Direction.From(new Vec2(1, 0)));
                                    b.Lanes.Pins[id] = new Vec2(56_000, 5_000 - 700 * n); log.Add($"extra {id}"); kinds.AddOrUpdate("extra minion", 1, (_, k) => k + 1);
                                }
                                foreach (var m in a.W.Minions.Where(m => m.Team == Team.Red).ToArray())
                                {
                                    if (common.Next(8) != 0 || m.State.Hp < 2 || Seen(a.W, va, Viewers(a.W), m.Id)) continue;
                                    ref Minion hurt = ref w.Minions[w.IndexOfMinion(m.Id)];
                                    hurt.State = hurt.State.Hit(w.Tick - 1, System.Math.Min(20 + common.Next(150), m.State.Hp - 1)).Next; changed.Add(m.Id); kinds.AddOrUpdate("minion", 1, (_, k) => k + 1); log.Add($"minion {m.Id}");
                                }
                            }
                            for (int id = 4; id <= 6; id++)
                            {
                                if (changed.Contains(id) || Seen(a.W, va, Viewers(a.W), id) || Seen(b.W, vb, Viewers(b.W), id)) continue;
                                changed.Add(id); kinds.AddOrUpdate("hero", 1, (_, k) => k + 1); log.Add($"hero {id} at {a.W.Tick}");
                                if (a.W.Heroes.Take(3).Any(h => h.LostTargetId == id)) Interlocked.Increment(ref hunted);
                                var hero = b.W.Heroes[id - 1];
                                if (common.Next(3) != 0) { hero.Position = Spot(common, 30_000, 60_000); hero.MoveGoal = null; hero.Order = OrderKind.None; hero.OrderTargetId = 0; hero.Windup = null; hero.Cast = null; }
                                typeof(EconomyState).GetMethod("AddGold", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(b.W.EconomyMemory, new object[] { id - 1, common.Next(1_500) });
                                if (common.Next(2) == 0) hero.Hp -= 5_000;
                            }
                        }
                    }
                    va = Viewers(a.W); vb = Viewers(b.W);
                    int ta = a.W.Tick;
                    foreach (var m in both) m.Rig.Run(5);
                    if (a.W.Tick != b.W.Tick) { leaks.Add($"seed {seed}: ticks apart {string.Join('/', a.Rig.Log.Concat(b.Rig.Log).TakeLast(6))}"); why = "apart"; break; }
                    if (isSplit && a.W.Tick != ta)
                    {
                        var na = Viewers(a.W); var nb = Viewers(b.W);
                        // They could be hit from out of sight. That is told, and it may be.
                        if (changed.Any(id => Seen(a.W, va, na, id) || Seen(b.W, vb, nb, id))) { why = "seen"; break; }
                        if (Hps(a.W) != Hps(b.W)) { why = "hit"; break; }
                        if (RedInSight(a.W, va, na) != RedInSight(b.W, vb, nb)) { why = "a red one in sight does something else"; break; }
                        for (int c = 21; c <= 26; c++)
                            if (changed.Contains(c) && va.Any(v => Map.Sight.CanSee(v, a.W.Camps[c - 21].State.Home, false)) && (a.W.Camps[c - 21].State.IsHere != b.W.Camps[c - 21].State.IsHere || a.W.Camps[c - 21].State.Mode != b.W.Camps[c - 21].State.Mode)) kinds.AddOrUpdate("ticks at an empty home with another truth", 1, (_, n) => n + 1);
                        for (int c = 21; c <= 26; c++) if (!changed.Contains(c) && a.W.Camps[c - 21].State.IsHere && Seen(a.W, va, na, c) && !na.Any(v => Map.Sight.CanSee(v, a.W.Camps[c - 21].State.Home, false))) kinds.AddOrUpdate("ticks a camp seen without its home", 1, (_, n) => n + 1);
                        if (Truth(a.W) != Truth(b.W)) { why = "blue moves otherwise"; leaks.Add($"seed {seed} tick {a.W.Tick} RULES {string.Join(',', log)}\n{string.Join("\n", Truth(a.W).Split(';', '|').Zip(Truth(b.W).Split(';', '|')).Where(z => z.First != z.Second).Select(z => z.First + "  <>  " + z.Second))}\nreds a {string.Join(" ", a.W.Heroes.Skip(3).Select(h => h.Position))} b {string.Join(" ", b.W.Heroes.Skip(3).Select(h => h.Position))}"); break; }
                        compared++;
                        for (int id = 4; id <= 6; id++) foreach (var m in both) if (changed.Contains(id) && m.W.Heroes[id - 1].Position == SpawnOf(id - 1)) kinds.AddOrUpdate("ticks at home unseen", 1, (_, n) => n + 1);
                    }
                    bool same = true;
                    for (int c = 0; c < 3 && same; c++)
                    {
                        var pa = a.Rig.Clients[c].Packets; var pb = b.Rig.Clients[c].Packets;
                        same = pa.Count == pb.Count;
                        for (int i = a.Read[c]; same && i < pa.Count; i++)
                        {
                            same = pa[i].AsSpan().SequenceEqual(pb[i]);
                            if (isSplit) { Interlocked.Add(ref bytes, pa[i].Length); Interlocked.Increment(ref messages);
                                if (a.Rig.Clients[c].Received[i] is OrderRefusedMessage) Interlocked.Increment(ref refused); if (a.Rig.Clients[c].Received[i] is AnnouncementMessage) Interlocked.Increment(ref anns); }
                            if (!same) leaks.Add($"seed {seed} client {c} tick {a.W.Tick} {string.Join(',', log)}\n{a.Rig.Clients[c].Received[i].Type} {Convert.ToHexString(pa[i])}\n{b.Rig.Clients[c].Received[i].Type} {Convert.ToHexString(pb[i])}");
                        }
                        if (!same && pa.Count != pb.Count) leaks.Add($"seed {seed} client {c} tick {a.W.Tick} counts {pa.Count} {pb.Count} {string.Join(',', log)}");
                        a.Read[c] = pa.Count;
                    }
                    if (!same)
                    {
                        string Camps(WorldState w) => string.Join(" ", w.Camps.Select(c => $"[{c.Id} {c.State.Mode} at {c.Place} home {c.State.Home} homeseen {Viewers(w).Any(v => Map.Sight.CanSee(v, c.State.Home, false))} oldhomeseen {va.Any(v => Map.Sight.CanSee(v, c.State.Home, false))} blue {c.State.TimerFor(Team.Blue).Kind}]"));
                        leaks.Add($"seed {seed} CAMPS\na {Camps(a.W)}\nb {Camps(b.W)}\nred a {string.Join(" ", a.W.Heroes.Select(h => h.Position))}");
                        why = "LEAK"; break;
                    }
                }
                if (a.Rig.Host.State != HostState.Playing || a.Rig.Clients.Concat(b.Rig.Clients).Any(c => c.IsClosed)) why += " and closed: " + string.Join("/", a.Rig.Log.Concat(b.Rig.Log).TakeLast(3));
                ends.AddOrUpdate(why, 1, (_, n) => n + 1); Interlocked.Add(ref ticks, compared);
                if (compared > 0) ends.AddOrUpdate("compared at least a tick", 1, (_, n) => n + 1);
                if (compared > 150) ends.AddOrUpdate("over 150 ticks", 1, (_, n) => n + 1);
                if (compared > 2700) ends.AddOrUpdate("over 2700 ticks", 1, (_, n) => n + 1);
                }
                catch (Exception e) { leaks.Add($"seed {seed} {e}"); }
            });
            var text = $"{seeds} pairs in {clock.Elapsed}, {ticks} ticks, {messages} packets, {bytes} bytes, {refused} refusals, {anns} announcements, hunted {hunted}\nends {string.Join(", ", ends)}\nchanged {string.Join(", ", kinds)}\nLEAKS {leaks.Count}\n{string.Join("\n", leaks.Take(6).Select(l => l.Length > 1800 ? l[..1800] : l))}";
            Directory.CreateDirectory("/tmp/T-080-review"); File.WriteAllText("/tmp/T-080-review/probe.txt", text);
            Assert.True(leaks.IsEmpty, text);
        }

        /// <summary>A camp was killed away from its home, where blue does not see it. Later blue sees the place, not the home.</summary>
        [Fact]
        public void Dead_camp_place()
        {
            var answers = new List<string>(); Match m0 = null!;
            foreach (bool dead in new[] { false, true })
            {
                var m = new Match(1); m0 ??= m;
                for (int g = 0; g < 9_000 && m.W.Tick < 305; g++) m.Rig.Run(5);
                var home = m.W.Camps[3].State.Home; Vec2 place = default, stand = default; bool found = false;
                var r = new RandomStream(3, "x");
                for (int i = 0; i < 200_000 && !found; i++)
                {
                    place = home + new Vec2(r.Next(12_000) - 6_000, r.Next(12_000) - 6_000); stand = Spot(r, 0, 60_000);
                    var v = new Viewer(stand, Vision.HeroRadiusMm);
                    found = Map.Sight.CanSee(v, place, false) && !Map.Sight.CanSee(v, home, false);
                }
                Assert.True(found);
                if (dead) { ref Camp c = ref m.W.Camps[3]; c.Place = c.StartPlace = place; c.State = c.State.Hit(m.W.Tick - 1, 5, 10_000, false, true).Next; }
                m.W.Heroes[0].Position = stand; for (int s = 1; s < 6; s++) m.W.Heroes[s].Position = new Vec2(s < 3 ? -60_000 : 60_000, 2_000 * s);
                m.Rig.Run(100);
                m.Rig.Clients[0].Received.Clear();
                for (int i = 0; i < 5; i++) { m.Give(0, (Verb.AttackTarget, 24, default)); m.Rig.Run(200); }
                answers.Add(string.Join(",", m.Rig.Clients[0].Received.Where(x => x is not SnapshotMessage).Select(x => x is OrderRefusedMessage o ? $"{o.Reason}" : $"{x.Type}")));
            }
            Assert.Equal(answers[0], answers[1]);
            Assert.True(answers[0] != "", $"{m0.W.Tick} {m0.Rig.Host.State} seq {m0.W.Seats[0].LastSequence} {m0.W.Heroes[0].Position} {m0.W.Heroes[0].Order} {m0.W.Heroes[0].OrderTargetId} camp {m0.W.Camps[3].Id} {m0.W.Camps[3].Place} {m0.W.Camps[3].State.Mode} {string.Join("/", m0.Rig.Log)}");
        }
    }
}
