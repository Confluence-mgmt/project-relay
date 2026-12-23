using Relay.Sim; using Relay.Sim.Tests.Movement; using Relay.Sim.Tests.World; using Relay.Sim.Tests.Heroes.Jinwoo; using Xunit.Abstractions;
namespace Relay.Sim.Tests.Combat
{
    public class StepReview
    {
        readonly ITestOutputHelper _o; public StepReview(ITestOutputHelper o) => _o = o;
        static int D(Vec2 a, Vec2 b) => (int)Math.Sqrt((double)(a - b).LengthSquared);
        [Fact] public void Lost_round_a_corner()
        {
            foreach (var hero in new[] { JinwooKit.Practice, BraumKit.Hero })
            {
                int n = 0, lost = 0, gaveUp = 0, reached = 0, behind = 0; string ex = ""; var r = new Random(90); var g = RealMap.Grid;
                for (int i = 0; i < 20_000_000 && n < 60_000; i++)
                {
                    var a = i % 2 == 0 ? new Vec2((r.Next(2) * 2 - 1) * 21_000 + r.Next(-6_500, 6_500), (r.Next(2) * 2 - 1) * 6_000 + r.Next(-4_500, 4_500)) : new Vec2((r.Next(2) * 2 - 1) * 15_000 + r.Next(-6_500, 6_500), (r.Next(2) * 2 - 1) * 19_000 + r.Next(-4_500, 4_500)); if (!g.Fits(a)) continue; double q = r.NextDouble() * 6.283; int d = r.Next(1_000, hero.Basic.RangeMm);
                    var b = new Vec2(a.X + (int)(d * Math.Cos(q)), a.Y + (int)(d * Math.Sin(q))); if (!g.Fits(b)) continue; q = r.NextDouble() * 6.283; var goal = new Vec2(b.X + (int)(5_000 * Math.Cos(q)), b.Y + (int)(5_000 * Math.Sin(q)));
                    if (!g.Fits(goal) || g.FitsAlong(a, goal)) continue; n++;
                    var w = new WorldState(1, new[] { hero, hero, hero, KiteKit.Practice, KiteKit.Practice, KiteKit.Practice }); w.Heroes[0].Position = a; w.Heroes[3].Position = b; var sim = new Simulation(w, RealMap.Map);
                    bool was = false; int blow = -1;
                    for (int t = 0; t < 70; t++)
                    {
                        var c = new List<StampedCommand>(); if (t == 0) { c.Add(new StampedCommand(0, new Command(0, 1, 0, Verb.AttackTarget, 4, 0, 0))); c.Add(new StampedCommand(0, new Command(3, 1, 0, Verb.Move, 0, goal.X, goal.Y))); }
                        bool lostBefore = w.Heroes[0].LostTargetId != 0; Vec2 seen = w.Heroes[0].TargetSeenAt; var td = sim.Step(c); var h = w.Heroes[0];
                        if (h.Windup.HasValue || t < 2) continue; if (blow < 0) blow = t; if (t > blow + 3) break;
                        if (lostBefore && !was) { was = true; lost++; if (!g.FitsAlong(h.Position, h.TargetSeenAt)) behind++; }
                        if (was && lostBefore && h.LostTargetId == 0 && h.Order == OrderKind.None) { if (D(h.Position, seen) > 200) { gaveUp++; if (ex == "") ex = $"{a} on {b} who walks to {goal}: tick {t} stands at {h.Position}, last seen {seen}"; } else reached++; break; }
                    }
                }
                _o.WriteLine($"RES corner windup {hero.Basic.WindupTicks}: {n} scenes, lost after the blow {lost}, of them round a corner {behind}, gave up short {gaveUp}, reached {reached}; {ex}");
            }
        }

        static readonly Vec2[] Spots = { new(0, 0), new(-15_000, 19_000), new(-21_000, 6_000), new(-13_000, 0), new(-46_000, 17_500), new(-46_000, 35_000), new(-27_000, 13_000), new(21_000, -6_000), new(46_000, 16_800), new(15_000, 19_000) };
        static WorldState World(int seed, bool swap) { var kits = new[] { JinwooKit.Practice, BraumKit.Hero, KiteKit.Practice }; var r = new Random(seed); var defs = Enumerable.Range(0, 6).Select(_ => kits[r.Next(3)]).ToArray(); return new WorldState(7, swap ? defs.Skip(3).Concat(defs.Take(3)).ToArray() : defs); }
        static Simulation Sim(WorldState w) { var idle = new StandingUnits(); return new Simulation(w, new StageSet { Lanes = idle, Camps = idle, Economy = new IdleStages(), Ending = new IdleStages() }, TestField.Map, TestField.Crossroads); }
        static Vec2 M(Vec2 v) => new(-v.X, v.Y);

        [Theory] [InlineData(false)] [InlineData(true)]
        public void Fuzz(bool casts)
        {
            int differ = 0, clone = 0; long steps = 0, blows = 0, misses = 0; var bad = new SortedDictionary<string, (int N, string Ex)>(); string first = ""; object l = new();
            Parallel.For(0, 1_500, n =>
            {
                var r = new Random(n * 31 + 5); WorldState a = World(n, false), b = World(n, true); Simulation sa = Sim(a), sb = Sim(b), sc = null!; Vec2 spot = Spots[n % Spots.Length];
                for (int s = 0; s < 6; s++) { Vec2 p; int tries = 0; do p = new Vec2(spot.X + r.Next(-3_500, 3_500), spot.Y + r.Next(-3_500, 3_500)); while (tries++ < 500 && !RealMap.Grid.Fits(p)); if (tries > 500) return; a.Heroes[s].Position = p; b.Heroes[(s + 3) % 6].Position = M(p); }
                int seq = 0; bool same = true;
                for (int t = 0; t < 500; t++)
                {
                    var ca = new List<StampedCommand>(); var cb = new List<StampedCommand>();
                    for (int s = 0; s < 6; s++)
                    {
                        if (a.Heroes[s].Hp < 400) { a.Heroes[s].Hp = b.Heroes[(s + 3) % 6].Hp = 1_000; if (t > 200) sc!.World.Heroes[s].Hp = 1_000; }
                        if (r.Next(14) != 0) continue; seq++; int k = r.Next(20); int foe = (s < 3 ? 3 : 0) + r.Next(3); Vec2 to = new(spot.X + r.Next(-4_000, 4_000), spot.Y + r.Next(-4_000, 4_000));
                        var v = k < 11 ? Verb.AttackTarget : k < 16 ? Verb.Move : k == 16 ? Verb.Stop : k == 17 ? Verb.Hold : !casts ? Verb.Move : (Verb)((int)Verb.CastQ + r.Next(4)); bool at = v == Verb.AttackTarget;
                        ca.Add(new StampedCommand(t, new Command(s, seq, 0, v, at ? foe + 1 : 0, at ? 0 : to.X, at ? 0 : to.Y))); cb.Add(new StampedCommand(t, new Command((s + 3) % 6, seq, 0, v, at ? (foe + 3) % 6 + 1 : 0, at ? 0 : -to.X, at ? 0 : to.Y)));
                    }
                    var was = a.Heroes.Select(h => (h.Position, h.Windup, h.CastWalkingBp, Held: h.Has(StatusKind.Stun) || h.Has(StatusKind.Root), h.TargetSeenAt)).ToArray();
                    if (t == 200) { sc = Sim(a.Clone()); }
                    var td = sa.Step(ca); if (t >= 200) { sc!.Step(ca); if (TestWorlds.Checksum(a) != TestWorlds.Checksum(sc!.World)) { Interlocked.Increment(ref clone); return; } }
                    lock (l) { blows += td.Events.Count(e => e.Kind == SimEventKind.AttackStarted); misses += td.Events.Count(e => e.Kind == SimEventKind.Miss); }
                    for (int s = 0; s < 6; s++)
                    {
                        var h = a.Heroes[s]; var (p, wu, _, held, _) = was[s]; if (!(wu is AttackWindup x) || p == h.Position || h.Cast.HasValue || !h.IsAlive) continue;
                        bool ordered = td.Commands.Any(c => c.Command.Seat == s), touched = a.Heroes.Any(o => o != h && o.IsAlive && D(o.Position, h.Position) <= 1_030) || a.Heroes.Any(o => o.Cast.HasValue);
                        if (touched) continue; Interlocked.Increment(ref steps); int id = x.TargetId; string why = "";
                        if (h.Def.Basic.ProjectileSpeedMmPerSec > 0 && !ordered) why = "archer steps"; else if (held) why = "steps while held"; else if (ordered && td.Commands.Last(c => c.Command.Seat == s).Command.Verb is Verb.Stop or Verb.Hold) why = "steps after stop"; else if (D(p, h.Position) > 185) why = "too far";
                        else if (!ordered && was[id - 1].Position is Vec2 q && TeamSight.Sees(a, TestField.Map.Sight, h.Team, a.Heroes[id - 1].Position) && D(h.Position, q) > D(p, q) + 1) why = "away from him";
                        else if (!ordered) foreach (var st in a.Structures) if (st.Team != h.Team && !Ranges.InRange(p, st.Place, 9_000) && Ranges.InRange(h.Position, st.Place, 9_000)) why = "into the gate ring";
                        if (why != "") lock (l) { var o = bad.GetValueOrDefault(why); bad[why] = (o.N + 1, o.Ex ?? $"n{n} t{t} seat{s} {p}->{h.Position}"); }
                    }
                    if (!same) continue; sb.Step(cb);
                    for (int s = 0; s < 6; s++) if (a.Heroes[s].Position != M(b.Heroes[(s + 3) % 6].Position) || a.Heroes[s].Hp != b.Heroes[(s + 3) % 6].Hp) { same = false; lock (l) { differ++; if (first == "") first = $"n{n} t{t} seat {s} {a.Heroes[s].Position} {b.Heroes[(s + 3) % 6].Position}"; } break; }
                }
            });
            _o.WriteLine($"RES fuzz casts {casts}: blows {blows}, misses {misses}, clean steps in a windup {steps}, mirror differs in {differ} of 1500 ({first}), clone differs {clone}; " + string.Join("; ", bad.Select(x => $"{x.Key} {x.Value.N} {x.Value.Ex}")));
        }
        [Fact] public void Recall_and_two_at_once()
        {
            var w = new WorldState(1, Enumerable.Repeat(BraumKit.Hero, 6).ToArray()); var sim = Sim(w); for (int s = 0; s < 6; s++) w.Heroes[s].Position = new Vec2(-30_000 + 3_000 * s, -26_000); w.Heroes[0].Position = new(0, 0); w.Heroes[3].Position = new(2_100, 0);
            sim.Step(new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.AttackTarget, 4, 0, 0)), new StampedCommand(0, new Command(3, 1, 0, Verb.Move, 0, 9_000, 0)) }); for (int i = 0; i < 3; i++) sim.Step(Array.Empty<StampedCommand>()); var p = w.Heroes[0].Position;
            sim.Step(new[] { new StampedCommand(4, new Command(0, 2, 0, Verb.Recall, 0, 0, 0)) }); for (int i = 0; i < 9; i++) sim.Step(Array.Empty<StampedCommand>()); _o.WriteLine($"RES recall: from {p} to {w.Heroes[0].Position}, windup {w.Heroes[0].Windup.HasValue}, recalls {w.Heroes[0].RecallStartTick}, foe hp {w.Heroes[3].Hp}/{w.Heroes[3].MaxHp}");
            foreach (int gap in new[] { 1_200, 2_400, 2_700, 3_500 }) foreach (var (x, y) in new[] { (BraumKit.Hero, BraumKit.Hero), (JinwooKit.Practice, BraumKit.Hero) })
            {
                var m = new PracticeMatch(x, y, new Vec2(1_500, 0)).At(0, Verb.AttackTarget, target: 4).At(0, Verb.AttackTarget, target: 1, seat: 3).Until(2); m.Enemy.Position = new Vec2(gap, 0); m.Until(12);
                _o.WriteLine($"RES both step, {gap} apart: {m.Hero.Position} {m.Enemy.Position} hp {m.Hero.Hp} {m.Enemy.Hp} " + string.Join(" ", m.Events.Select(e => (e.Tick, e.SourceId, e.Kind).ToString())));
            }
        }
    }
}
