using System.Reflection;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;
namespace Relay.Client.Tests
{
    public class ZzMira
    {
        private static void Say(string s) { lock (typeof(ZzMira)) File.AppendAllText("/tmp/zz.txt", "ZZ " + s + "\n"); }
        private static Vec2 At(int x, int y) => new(x, y);
        private static StampedCommand C(int tick, int seat, Verb v, int x = 0, int y = 0, int target = 0) => new(tick, new Command(seat, tick + 1, 0, v, target, x, y));

        [Fact]
        public void Mend_table()
        {
            void Case(string what, int hp, params PendingHit[] hits)
            {
                var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray()); var h = world.Heroes[0]; h.Hp = hp;
                h.Guard = new GuardWindow(10, Direction.From(At(1, 0)));
                var tick = new TickData(); tick.Hits.AddRange(hits); new CombatStage().ResolveHits(world, tick);
                Say($"MEND {what}: hp {hp} -> {h.Hp}, guard {h.Guard.HasValue}, {string.Join(" ", tick.Events.Select(e => $"{e.Kind}:{e.Amount}"))}");
            }
            PendingHit H(int cast, int src, int dmg, bool block = true, WaveKind wave = WaveKind.None) => new(cast, src, 1, dmg, toSource: At(1, 0), canBeBlocked: block, wave: wave);
            Case("one hero hit", 400, H(1, 4, 100)); Case("two hero hits", 400, H(1, 4, 100), H(2, 5, 100)); Case("minion first then hero", 400, H(1, EntityIds.FirstMinion, 30), H(2, 4, 100));
            Case("pierce (not blockable)", 400, H(1, 4, 100, false)); Case("full health", 900, H(1, 4, 100)); Case("at 860", 860, H(1, 4, 100));
            Case("smith strike", 400, H(1, EntityIds.Smith, 200, true, WaveKind.Strike)); Case("smith return", 400, H(1, 4, 200, true, WaveKind.Return));
            Case("second one kills", 80, H(1, 4, 100), H(2, 5, 100)); Case("blocked at 1 hp", 1, H(1, 4, 5000));
        }

        [Fact]
        public void Second_press()
        {
            for (int second = 1; second <= 14; second++)
            {
                var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray()); world.Heroes[0].Position = default;
                var sim = new Simulation(world); string refused = "";
                for (int t = 0; t < 40; t++) foreach (var r in sim.Step(t == 0 ? new[] { C(t, 0, Verb.CastE, 4_000) } : t == second ? new[] { C(t, 0, Verb.CastE, 4_000) } : Array.Empty<StampedCommand>()).CastRefusals) refused += $"{r.Reason}@{t}";
                Say($"DOUBLE second press on {second,2}: at {world.Heroes[0].Position}, {refused}");
            }
            // Recall, and the end of the time in the middle of another cast; two jumps on one tick to one place; a stunned end.
            var w = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray()); var s2 = new Simulation(w, MatchMaps.Crossroads.Map);
            for (int i = 0; i < 6; i++) w.Heroes[i].Position = At((i < 3 ? -1 : 1) * (4_000 + 1_500 * (i % 3)), 26_000);
            for (int t = 0; t < 60; t++) s2.Step(t == 0 ? new[] { C(t, 0, Verb.CastE, 4_000), C(t, 3, Verb.CastE, -4_000) } : t == 20 ? new[] { C(t, 0, Verb.Recall) } : t == 40 ? new[] { C(t, 0, Verb.CastE), C(t, 3, Verb.CastE) } : Array.Empty<StampedCommand>());
            Say($"BOTH to one place: {w.Heroes[0].Position} {w.Heroes[3].Position}, recalling {w.Heroes[0].RecallStartTick}");
        }

        [Fact]
        public void Jumps_everywhere()
        {
            var map = MatchMaps.Crossroads.Map; var rnd = new Random(4); int bad = 0, jumps = 0, over = 0, refused = 0, offMap = 0, farAside = 0; var gates = new List<string>();
            var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray()); var sim = new Simulation(world, map);
            var home = world.Heroes.Select(h => h.Position).ToArray();
            for (int n = 0; n < 4_000; n++)
            {
                var hero = world.Heroes[0];
                hero.Position = At(rnd.Next(-72_000, 72_001), rnd.Next(-40_000, 40_001)); hero.Hp = hero.MaxHp; hero.MoveGoal = null; hero.Statuses = Array.Empty<Status>();
                hero.Cast = null; hero.Abilities[2] = new AbilityState(1, 0, 0); world.SetBeacons(Array.Empty<Beacon>());
                bool Fits(Vec2 p) { try { var c = world.Clone(); c.Heroes[0].Position = p; _ = new Simulation(c, map); return true; } catch (ArgumentException) { return false; } }
                if (!Fits(hero.Position)) continue;
                Vec2 from = hero.Position, aim = At(rnd.Next(-9_000, 9_001), rnd.Next(-9_000, 9_001));
                sim.Step(new[] { C(world.Tick, 0, Verb.CastE, aim.X, aim.Y) });
                if (world.Beacons.Length == 0) { refused++; continue; }
                Vec2 there = world.Beacons[0].Place;
                for (int i = 0; i < 13; i++) sim.Step(Array.Empty<StampedCommand>());
                if (n % 3 == 0) { world.Heroes[1].Position = there; world.Heroes[1].Hp = world.Heroes[1].MaxHp; if (!Fits(from)) { } }
                sim.Step(new[] { C(world.Tick, 0, Verb.CastE) });
                if (!hero.IsAlive) continue;
                jumps++;
                if (!Crossroads.Contains(hero.Position)) offMap++;
                if (!Fits(hero.Position)) bad++;
                if ((hero.Position - there).Length > 1_010) farAside++;
                if ((there - from).Length > 5_002) over++;
                world.Heroes[1].Position = home[1];
            }
            Say($"JUMPS {jumps}, in a wall {bad}, off the map {offMap}, more than 1 m aside {farAside}, beacon further than 5 m {over}, none set up {refused}");
        }

        // The second press at every moment around the rise and the end of the beacon, on each line.
        [Fact]
        public void Predicted_presses()
        {
            foreach (int rtt in new[] { 30, 80, 140 })
                foreach (var (what, first, last) in new[] { ("rise", 5, 500), ("end", 3_900, 4_350) })
                {
                    int cases = 0, jumped = 0, wrongJump = 0, hops = 0, apart = 0, late = 0; long longest = 0; var list = new List<int>();
                    for (int gap = first; gap <= last; gap += 5)
                    {
                        var server = new SmallServer(rtt, MiraKit.Practice, setUp: w => w.Heroes[0].Position = default);
                        server.Run(1_000); server.Client.Cast(AbilitySlot.E, At(4_000, 0)); server.Run(gap); server.Client.Cast(AbilitySlot.E, At(4_000, 0));
                        long away = 0; bool shown = false;
                        server.Run(1_500, () => { bool t = server.Own.Position.X > 2_000; shown |= t; if (t && server.Me.Position.X < 2_000) away += 5; });
                        bool real = server.Me.Position.X > 2_000; cases++; if (real) jumped++;
                        if (shown && !real) { wrongJump++; list.Add(gap); longest = Math.Max(longest, away); }
                        if (real && !shown) late++;
                        hops += server.Own.Hops; if (server.Own.Position != server.Me.Position) apart++;
                    }
                    Say($"PREDICT {rtt} ms, {what}: {cases} presses, {jumped} jumped, shown but never real {wrongJump} (longest {longest} ms; gaps {string.Join(",", list.Take(12))}), hops {hops}, never shown {late}, apart at the end {apart}");
                }
        }
    }
}
