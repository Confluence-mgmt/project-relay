using Relay.Content;
using Relay.Sim;
using Relay.Tools;
using Xunit.Abstractions;
namespace Relay.Tools.Tests
{
    public class ReviewSmith
    {
        private readonly ITestOutputHelper _o; public ReviewSmith(ITestOutputHelper o) => _o = o;
        sealed class Door : ICommandIntake
        {
            readonly CommandIntake _r = new(); public List<SmithOrder> O = new();
            public void Accept(WorldState w, IReadOnlyList<StampedCommand> a, TickData t) { t.SmithOrders.AddRange(O); O.Clear(); _r.Accept(w, a, t); }
        }
        static ulong Sum(WorldState w) { var h = new StateHasher(); w.WriteTo(h); return h.Checksum; }
        static HeroDef Tough(HeroDef d, int hp) => new(hp, d.SpeedMmPerSec, d.RadiusMm, d.Basic, d.Q, d.W, d.E, d.R);

        // Everything at once in the pit on the real map, with copies that must go on the same.
        [Fact] public void R_fuzz()
        {
            var map = MatchMaps.FullCrossroads.Map; int claimed = 0, two = 0, broken = 0, seals = 0, returns = 0, deaths = 0, copies = 0; var why = new Dictionary<ClaimBreak, int>();
            var kits = new[] { JinwooKit.Practice, BraumKit.Hero, KiteKit.Practice };
            for (int seed = 1; seed <= 24; seed++)
            {
                var r = new Random(seed); var defs = Enumerable.Range(0, 6).Select(i => Tough(kits[(i + seed) % 3], 2_000)).ToArray();
                var w = new WorldState((ulong)seed, defs); var door = new Door(); var sim = new Simulation(w, new StageSet { Intake = door }, map);
                WorldState? c = null; Simulation? sc = null; Door? dc = null; int seq = 0;
                int go = 4_400 + 5_400 * (seed % 2); while (w.Tick < go) sim.Step(Array.Empty<StampedCommand>());
                int end = w.Tick + 1_600;
                while (w.Tick < end && !w.IsOver)
                {
                    if (w.Tick % 97 == 0) { c = w.Clone(); dc = new Door(); sc = new Simulation(c, new StageSet { Intake = dc }, map); copies++; }
                    var cmds = new List<StampedCommand>(); var so = new List<SmithOrder>();
                    if (w.SmithMemory.WaveIsOpen && r.Next(6) == 0) { int who = 1 + r.Next(6); w.SmithMemory = w.SmithMemory.Block(w.Tick, who, w.Heroes[who - 1].Position, Direction.From(new Vec2(r.Next(-9, 10), 1))).Next; if (c != null) c.SmithMemory = w.SmithMemory; }
                    var s = w.SmithMemory;
                    foreach (var h in w.Heroes) if (s.IsKneeling && h.IsAlive && h.Position.LengthSquared > 16_000_000 && r.Next(20) == 0) { h.Position = new Vec2(r.Next(-2000, 2001), r.Next(-2000, 2001)); if (c != null) c.Heroes[h.Seat].Position = h.Position; }
                    for (int k = 0; k < 6; k++)
                    {
                        var h = w.Heroes[k];
                        if (h.IsAlive && h.Position.LengthSquared > 90_000_000) { var p = new Vec2(r.Next(-5000, 5001), r.Next(-5000, 5001)); h.Position = p; if (c != null) c.Heroes[k].Position = p; }
                        if (s.Aim.HasValue && r.Next(8) == 0) cmds.Add(new StampedCommand(w.Tick, new Command(k, ++seq, 0, Verb.CastW, 0, r.Next(-99, 100), 1)));
                        else if (r.Next(s.IsKneeling ? 90 : 25) == 0) { int v = r.Next(9); Verb verb = v < 3 ? Verb.Move : v < 5 ? Verb.AttackTarget : v == 5 ? Verb.CastQ : v == 6 ? Verb.CastE : v == 7 ? Verb.Recall : Verb.CastR; int lim = s.IsKneeling ? 2500 : 6000; cmds.Add(new StampedCommand(w.Tick, new Command(k, ++seq, 0, verb, verb == Verb.AttackTarget ? (k < 3 ? 4 : 1) + r.Next(3) : 0, r.Next(-lim, lim), r.Next(-lim, lim)))); }
                        if (s.IsKneeling && r.Next(15) == 0) so.Add(new SmithOrder(k, ++seq, (SmithOrderKind)(r.Next(8) switch { < 5 => 1, 5 => 2, 6 => 3, _ => 4 })));
                    }
                    door.O.AddRange(so); var t = sim.Step(cmds);
                    if (sc != null) { dc!.O.AddRange(so); sc.Step(cmds); Assert.Equal(Sum(w), Sum(c!)); }
                    int cl = 0;
                    foreach (var e in t.SmithEvents) { if (e.Kind == SmithEventKind.Claimed) { claimed++; cl++; } if (e.Kind == SmithEventKind.ClaimBroken) { broken++; why[e.ClaimBreak] = why.GetValueOrDefault(e.ClaimBreak) + 1; } if (e.Kind == SmithEventKind.SealBroken) seals++; if (e.Kind == SmithEventKind.ReturnLeft) returns++; }
                    if (cl == 2) two++; deaths += t.Deaths.Count(d => d.KillerId == EntityIds.Smith);
                    // rules in words
                    foreach (var q in w.SmithMemory.Claims) { var h = w.Heroes[q.HeroId - 1]; Assert.True(h.IsAlive && h.Position.LengthSquared <= 9_000_000L + 0 && !h.RecallStartTick.HasValue && h.Cast == null && h.MoveGoal == null && !h.Has(StatusKind.Stun), $"seed {seed} tick {w.Tick} hero {q.HeroId} cast {h.Cast.HasValue} goal {h.MoveGoal} stun {h.Has(StatusKind.Stun)} recall {h.RecallStartTick} far {h.Position.Length}"); }
                }
            }
            _o.WriteLine($"REVF claims {claimed}, both {two}, broken {broken} ({string.Join(", ", why.Select(x => x.Key + " " + x.Value))}), seals {seals}, returns {returns}, killed by him {deaths}, copies {copies}");
        }
        [Fact] public void R_mirrored_tie()
        {
            foreach (var (x, y) in new[] { (800, 3000), (1000, 6000), (1400, 1000), (600, 0) })
            {
                var w = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray()); var sim = new Simulation(w, MatchMaps.FullCrossroads.Map); while (w.Tick < 4_499) sim.Step(Array.Empty<StampedCommand>());
                w.Heroes[0].Position = new Vec2(-x, y); w.Heroes[3].Position = new Vec2(x, y); int[] hits = new int[6];
                while (w.Tick < 5_800) { foreach (int k in new[] { 0, 3 }) { w.Heroes[k].Hp = 1200; w.Heroes[k].Position = new Vec2(k == 0 ? -x : x, y); } foreach (var e in sim.Step(Array.Empty<StampedCommand>()).Events) if (e.Kind == SimEventKind.Damage && e.SourceId == EntityIds.Smith) hits[e.TargetId - 1]++; }
                _o.WriteLine($"REVT both {y} north, {x} to each side: blue hit {hits[0]}, red hit {hits[3]}");
            }
        }
        [Fact] public void R_bots_and_cost()
        {
            var map = MatchMaps.FullCrossroads.Map; map.MakeAll(); int west = 0, east = 0; int[] hit = new int[2], killed = new int[2]; object g = new(); long ticks = 0;
            Parallel.For(0, 60, i =>
            {
                var sim = new Simulation((ulong)(900 + i), Enumerable.Repeat(HeroSheet.All[i % 3].Def, 6).ToArray(), map); var w = sim.World; int[] h = new int[2], k = new int[2];
                var crew = new MatchBots(map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), BotSkill.Regular, (ulong)(900 + i), $"b{s}")).ToArray());
                while (!w.IsOver) { var t = sim.Step(crew.Think(w)); foreach (var e in t.Events) if (e.SourceId == EntityIds.Smith && e.Kind == SimEventKind.Damage) h[e.TargetId > 3 ? 1 : 0]++; foreach (var d in t.Deaths) if (d.KillerId == EntityIds.Smith) k[d.VictimId > 3 ? 1 : 0]++; }
                lock (g) { if (w.Status == MatchStatus.BlueWins) west++; else east++; ticks += w.Tick; for (int s = 0; s < 2; s++) { hit[s] += h[s]; killed[s] += k[s]; } }
            });
            _o.WriteLine($"REVB 60 bot matches: west {west} east {east}, his hits on west {hit[0]} east {hit[1]}, kills {killed[0]} {killed[1]}");
            var idle = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray()); var stage = new SmithStage(); var hs = idle.Heroes; for (int k = 0; k < 6; k++) hs[k].Position = new Vec2(1000 * k - 2500, 2000);
            foreach (int at in new[] { 1_000, 4_500 })
            {
                var warm = new Simulation(idle.Clone(), new StageSet(), map); var w = warm.World; for (int q = 0; q < at + 130; q++) warm.Step(Array.Empty<StampedCommand>());
                var td = new TickData(); var sw = System.Diagnostics.Stopwatch.StartNew(); long mem = GC.GetAllocatedBytesForCurrentThread(); const int n = 200_000;
                for (int q = 0; q < n; q++) { stage.Halt(w, td); stage.Strike(w, td); stage.Claim(w, td); td.SmithEvents.Clear(); }
                _o.WriteLine($"REVC tick {w.Tick} here {w.SmithMemory.IsHere}: {sw.Elapsed.TotalMilliseconds * 1000 / n:0.000} us, {(GC.GetAllocatedBytesForCurrentThread() - mem) / n} bytes a tick");
            }
        }
    }
}
