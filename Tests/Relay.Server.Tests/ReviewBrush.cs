using Relay.Content;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Server.Tests
{
    public class ReviewBrush
    {
        private readonly ITestOutputHelper _o; public ReviewBrush(ITestOutputHelper o) => _o = o;
        static bool In(Vec2 p) => CrossroadsMap.Brush.Any(b => b.Contains(p));
        [Fact] public void R_room()
        {
            foreach (var def in new[] { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero })
            {
                var g = MatchMaps.Crossroads.Map.GridOf(def.RadiusMm, 0);
                foreach (var b in CrossroadsMap.Brush)
                {
                    var row = new List<string>(); int n = 0;
                    for (int y = b.NorthEast.Y; y >= b.SouthWest.Y; y -= 250) { string l = ""; for (int x = b.SouthWest.X; x <= b.NorthEast.X; x += 250) { bool f = g.Fits(new Vec2(x, y)); if (f) n++; l += f ? "o" : "."; } row.Add(l); }
                    _o.WriteLine($"REV room radius {def.RadiusMm} patch {b.SouthWest}: {n} points of 187 = {n / 16.0:0.0} m2" + (b.SouthWest.X < 0 && b.SouthWest.Y > 0 ? "\n" + string.Join("\n", row.Select(r => "REVROW " + r)) : ""));
                }
            }
        }
        // Random mirrored play round the patches with all three kits; an oracle written from the words of the ticket.
        [Fact] public void R_mirror_and_oracle()
        {
            long revealed = 0, inside = 0, leftRevealed = 0, neverAttacked = 0;
            foreach (var (n, def) in new[] { ("J", JinwooKit.Practice), ("B", BraumKit.Hero), ("K", KiteKit.Practice) })
            for (int seed = 0; seed < 6; seed++)
            {
                var r = new Random(seed * 7 + n[0]);
                var tough = new HeroDef(1_000_000, def.SpeedMmPerSec, def.RadiusMm, def.Basic, def.Q, def.W, def.E, def.R);
                var w = new WorldState(3, Enumerable.Repeat(tough, 6).ToArray());
                Vec2[] c = { new(-20_000, 13_250), new(-20_000, -13_250), new(-20_000, 13_250) };
                for (int i = 0; i < 3; i++) { { Vec2 q = c[i] + new Vec2(-1_500 * (i / 2), 0); var g = MatchMaps.Crossroads.Map.GridOf(def.RadiusMm, 0); while (!g.Fits(q)) q += new Vec2(0, c[i].Y > 0 ? 250 : -250); w.Heroes[i].Position = q; } w.Heroes[i + 3].Position = new Vec2(-w.Heroes[i].Position.X, w.Heroes[i].Position.Y); }
                var sim = new Simulation(w, MatchMaps.Crossroads.Map);
                int[] last = Enumerable.Repeat(-1, 6).ToArray(); int[] seq = new int[6]; bool[] attacked = new bool[6];
                for (int t = 0; t < 3000; t++)
                {
                    var cmds = new List<StampedCommand>();
                    for (int s = 0; s < 3; s++)
                    {
                        if (r.Next(10) != 0) continue;
                        int k = r.Next(10); Verb v = k < 6 ? Verb.Move : k < 9 ? Verb.CastQ + r.Next(4) : Verb.AttackTarget;
                        int target = v == Verb.AttackTarget ? (s == 0 ? 3 : 1) : 0; // a friend is refused, below it is mirrored too
                        Vec2 a = v == Verb.Move ? new Vec2(c[s].X + r.Next(-5000, 5000), c[s].Y + r.Next(-4000, 4000)) : new Vec2(r.Next(-5000, 5001), r.Next(-5000, 5001));
                        if (v == Verb.AttackTarget) continue;
                        cmds.Add(new StampedCommand(w.Tick, new Command(s, ++seq[s], 0, v, 0, a.X, a.Y)));
                        cmds.Add(new StampedCommand(w.Tick, new Command(s + 3, ++seq[s + 3], 0, v, 0, -a.X, a.Y)));
                    }
                    var from = w.Heroes.Select(h => h.Position).ToArray();
                    int now = w.Tick; var d = sim.Step(cmds);
                    for (int s = 0; s < 6; s++)
                    {
                        var h = w.Heroes[s];
                        bool startIn = d.Events.Any(e => e.SourceId == s + 1 && (e.Kind == SimEventKind.CastStarted || e.Kind == SimEventKind.AttackStarted)) && In(from[s]);
                        bool relIn = d.Events.Any(e => e.SourceId == s + 1 && e.Kind == SimEventKind.CastReleased) && In(h.Position);
                        bool was = last[s] >= 0 && now - last[s] < 45;
                        if (startIn || relIn) { last[s] = now; attacked[s] = true; }
                        if ((was || startIn) && In(h.Position)) last[s] = now;
                        bool want = last[s] >= 0 && now + 1 - last[s] < 45, got = Vision.IsRevealed(h.BrushRevealEndTick, now + 1);
                        Assert.True(want == got, $"{n} seed {seed} t {now} seat {s}: want {want} got {got}");
                        if (got) revealed++; if (In(h.Position)) inside++; if (got && !In(h.Position)) leftRevealed++;
                        if (!attacked[s] && In(h.Position)) { neverAttacked++; Assert.False(got); }
                    }
                    for (int s = 0; s < 3; s++)
                        Assert.True(w.Heroes[s].BrushRevealEndTick == w.Heroes[s + 3].BrushRevealEndTick && w.Heroes[s].Position == new Vec2(-w.Heroes[s + 3].Position.X, w.Heroes[s + 3].Position.Y), $"mirror {n} {seed} {now} {s}");
                }
            }
            _o.WriteLine($"REV revealed {revealed} inside {inside} outside yet shown {leftRevealed} inside and never attacked {neverAttacked}");
        }
        // Kite beside the patch: shoots from just outside, hides inside in between.
        [Fact] public void R_edge_dance()
        {
            foreach (bool dance in new[] { true, false })
            {
                var w = new WorldState(3, new[] { KiteKit.Hero, KiteKit.Hero, KiteKit.Hero }.Concat(Enumerable.Repeat(new HeroDef(1_000_000, 5000, 500, KiteKit.Hero.Basic), 3)).ToArray());
                w.Heroes[1].Position = new Vec2(-60_000, 3000); w.Heroes[2].Position = new Vec2(-60_000, -3000);
                w.Heroes[4].Position = new Vec2(60_000, 3000); w.Heroes[5].Position = new Vec2(60_000, -3000);
                Vec2 foe = new(-26_000, 13_250); Vec2 inP = new(-21_900, 13_250), outP = new(-22_100, 13_250);
                w.Heroes[0].Position = dance ? outP : inP; w.Heroes[3].Position = foe;
                var sim = new Simulation(w, MatchMaps.Crossroads.Map); int seq = 0, seen = 0, shots = 0;
                for (int t = 0; t < 900; t++)
                {
                    var cmds = new List<StampedCommand>(); var h = w.Heroes[0];
                    void Do(Verb v, int id, Vec2 a) => cmds.Add(new StampedCommand(w.Tick, new Command(0, ++seq, 0, v, id, a.X, a.Y)));
                    if (!h.Windup.HasValue)
                    {
                        if (h.AttackReadyTick <= w.Tick + 2 && dance && In(h.Position)) Do(Verb.Move, 0, outP);
                        else if (h.AttackReadyTick <= w.Tick) Do(Verb.AttackTarget, 4, default);
                        else if (dance && !In(h.Position) && h.AttackReadyTick > w.Tick + 2) Do(Verb.Move, 0, inP);
                    }
                    var d = sim.Step(cmds); shots += d.Events.Count(e => e.SourceId == 1 && e.Kind == SimEventKind.AttackStarted);
                    if (TeamSight.Sees(w, d.Sight, Team.Red, w.UnitAt(0))) seen++;
                }
                _o.WriteLine($"REV dance {dance}: {shots} shots in 30 s, seen {seen * 100 / 900}% by a foe 4 m away");
            }
        }
    }
}
