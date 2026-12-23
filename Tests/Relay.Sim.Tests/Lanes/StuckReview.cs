using System.Collections.Concurrent;
using Relay.Sim;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Lanes
{
    public class StuckReview
    {
        readonly ITestOutputHelper _o; public StuckReview(ITestOutputHelper o) => _o = o;
        static readonly Lazy<MatchMap> Open = new(() =>
        {
            var grid = TestField.Map.GridOf(350, 0);
            return new MatchMap(TestField.Map.Sight, 16, radius => TestField.Map.GridOf(radius, 0), fallen => Enumerable.Range(0, grid.CellCount)
                .Select(c => grid.IsGround(c) || (fallen & 1) != 0 && Ranges.InRange(grid.CenterOf(c), new Vec2(-46_000, 26_000), 2_000) || (fallen & 4) != 0 && Ranges.InRange(grid.CenterOf(c), new Vec2(46_000, 26_000), 2_000)).ToArray(), 500, 350);
        });
        static readonly System.Reflection.PropertyInfo Windup = typeof(MinionState).GetProperty("WindupTargetId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        static void Fell(LaneMatch m, Team own)
        {
            m.Step(); int i = own == Team.Blue ? 1 : 4; int t = m.World.Tick - 1;
            for (int k = 0; k < 400 && m.World.Structures[i].IsAlive; k++) m.World.Structures[i].State = m.World.Structures[i].State.Hit(t, 5_000, 10_000).Next;
            Assert.False(m.World.Structures[i].IsAlive); m.World.DropGates(own == Team.Blue ? 1 : 4);
        }
        // where: 0 own gate, 1 middle of the lane, 2 fallen own gate, 3 beside the last bend before the enemy gate
        [Theory] [InlineData(0, 600)] [InlineData(1, 400)] [InlineData(2, 400)] [InlineData(3, 300)]
        public void Sieges(int where, int count)
        {
            var held = new ConcurrentBag<string>(); int minions = 0, slow = 0, flips = 0; var gate = Open.Value;
            Parallel.For(0, count, n =>
            {
                var r = new Random(31_000_000 + where * 100_000 + n / 2); var team = n % 2 == 0 ? Team.Blue : Team.Red; int e = team == Team.Blue ? 1 : -1, enemy = team == Team.Blue ? 3 : 0;
                int mid = where is 0 or 2 ? -46_500 : where == 1 ? -8_000 : 24_000, goal = where is 0 or 2 ? -41_000 : where == 1 ? 0 : 31_000;
                var m = new LaneMatch(onlyWavesOf: team, map: where == 2 ? gate : null); for (int s = 0; s < 6; s++) m.Hero(s, 0, 1_500 * s - 4_000);
                if (where == 2) Fell(m, team);
                Vec2 Near() { Vec2 p; do p = new Vec2((mid + r.Next(-5_500, 5_500)) * e, 26_000 + r.Next(-3_900, 3_900)); while (!TestField.Map.GridOf(500, 0).Fits(p)); return p; }
                int enemies = 0, stop = r.Next(1_500, 4_000), every = r.Next(60, 600);
                while (m.World.Tick < stop)
                {
                    int now = m.World.Tick;
                    if (now % every == 0) { enemies = r.Next(4); int friends = r.Next(4); for (int i = 0; i < 6; i++) { int s = (enemy + i) % 6; Vec2 p = i < 3 ? i < enemies ? Near() : new Vec2(0, 1_500 * s - 4_000) : i - 3 < friends ? Near() : new Vec2(0, 1_500 * s - 4_000); if (r.Next(2) == 0) m.Hero(s, p.X, p.Y); else m.Send(s, Verb.Move, x: p.X, y: p.Y); } }
                    else if (now % 70 == 0 && enemies > 0) { var p = Near(); m.Send(enemy + r.Next(enemies), Verb.Move, x: p.X, y: p.Y); }
                    m.StepOnly();
                }
                for (int s = 0; s < 6; s++) m.Hero(s, 0, 1_500 * s - 4_000).Send(s, Verb.Stop);
                int last = m.World.Minions.Max(a => a.Id); var side = new Dictionary<int, int>(); var f = new Dictionary<int, int>();
                Minion[] Behind() => Array.FindAll(m.World.Minions, a => a.Lane == SmithLane.Upper && a.Id <= last && a.Place.X * e < goal);
                Interlocked.Add(ref minions, m.World.Minions.Length);
                while (m.World.Tick < stop + 2_500 && Behind().Length > 0) { m.StepOnly(); foreach (var a in Behind()) { if (side.TryGetValue(a.Id, out int w) && w != a.Path.Side) f[a.Id] = f.GetValueOrDefault(a.Id) + 1; side[a.Id] = a.Path.Side; if (a.Path.StalledTicks > 0 && (int)Windup.GetValue(a.State)! != 0) held.Add("STALLED IN WINDUP"); } }
                int took = m.World.Tick - stop; lock (held) { slow = Math.Max(slow, took); flips = Math.Max(flips, f.Values.DefaultIfEmpty().Max()); }
                foreach (var a in Behind()) held.Add($"{n}:{a.Id}@{a.Place}s{a.Path.Side}");
            });
            _o.WriteLine($"RES siege where {where}: held {held.Count} in {held.Select(h => h.Split(':')[0]).Distinct().Count()} of {count} matches, minions {minions}, slowest {slow}, most side changes {flips}; {string.Join(" ", held.Take(8))}");
        }

        [Theory] [InlineData(true)] [InlineData(false)]
        public void Both_gaps_plugged(bool friends)
        {
            foreach (var team in new[] { Team.Blue, Team.Red }) foreach (int until in new[] { 1_100, 2_600, 4_000 })
            {
                int e = team == Team.Blue ? 1 : -1, first = (team == Team.Blue) == friends ? 0 : 3; var m = new LaneMatch(onlyWavesOf: team);
                for (int s = 0; s < 6; s++) m.Hero(s, 0, 1_500 * s - 4_000);
                m.Hero(first, -46_000 * e, 28_750).Hero(first + 1, -46_000 * e, 23_250);
                int through = 0; var seen = new HashSet<int>();
                while (m.World.Tick < until) { m.Step(); foreach (var a in m.World.Minions) if (a.Lane == SmithLane.Upper && a.Place.X * e > -44_000 && seen.Add(a.Id)) through++; }
                int waiting = m.World.Minions.Count(a => a.Lane == SmithLane.Upper && !seen.Contains(a.Id)), last = m.World.Minions.Max(a => a.Id);
                for (int s = 0; s < 6; s++) m.Hero(s, 0, 1_500 * s - 4_000).Send(s, Verb.Stop);
                while (m.World.Tick < until + 2_500 && m.World.Minions.Any(a => a.Lane == SmithLane.Upper && a.Id <= last && a.Place.X * e < -41_000)) m.Step();
                _o.WriteLine($"RES plug friends {friends} {team} until {until}: squeezed through {through}, waiting {waiting}, all past after {m.World.Tick - until}, overlap {m.DeepestOverlap}");
            }
        }

        [Fact]
        public void One_sided_fights_swapped()
        {
            int bad = 0; long kills = 0, stalled = 0; var first = "";
            Parallel.For(0, 60, n =>
            {
                var r = new Random(8_800 + n); LaneMatch a = new(), b = new();
                for (int s = 0; s < 6; s++) { a.Hero(s, 0, 1_500 * s - 4_000); b.Hero(s, 0, 1_500 * s - 4_000); }
                for (int s = 0; s < 6; s++) { var p = new Vec2(r.Next(-3_000, 3_000), 22_500 + s * 1_200); a.Hero(s, p.X, p.Y); b.Hero((s + 3) % 6, -p.X, p.Y); }
                while (a.World.Tick < 9_000)
                {
                    if (a.World.Tick % 40 == 0) for (int k = 0; k < 2; k++) { int s = r.Next(4); var p = new Vec2(r.Next(-50_000, 50_000), 26_000 + r.Next(-3_500, 3_500)); a.Send(s, Verb.Move, x: p.X, y: p.Y); b.Send((s + 3) % 6, Verb.Move, x: -p.X, y: p.Y); }
                    a.StepOnly(); b.StepOnly();
                    foreach (var team in new[] { Team.Blue, Team.Red }) foreach (var lane in new[] { SmithLane.Upper, SmithLane.Lower })
                    {
                        var x = a.World.Minions.Where(q => q.Team == team && q.Lane == lane).ToArray(); var y = b.World.Minions.Where(q => q.Team != team && q.Lane == lane).ToArray();
                        bool same = x.Length == y.Length && x.Zip(y).All(p => p.First.Place == new Vec2(-p.Second.Place.X, p.Second.Place.Y) && p.First.State.Hp == p.Second.State.Hp && p.First.Path.StalledTicks == p.Second.Path.StalledTicks && p.First.Path.Side == p.Second.Path.Side && p.First.Path.Anchor == new Vec2(-p.Second.Path.Anchor.X, p.Second.Path.Anchor.Y));
                        Interlocked.Add(ref stalled, x.Count(q => q.Path.StalledTicks >= 15));
                        if (!same) { Interlocked.Increment(ref bad); lock (this) if (first == "") first = $"seed {n} tick {a.World.Tick} {team} {lane}"; return; }
                    }
                }
                Interlocked.Add(ref kills, a.World.TakeCastId());
            });
            _o.WriteLine($"RES swapped: {bad} of 60 differ {first}; attacks {kills}, stalled minion ticks {stalled}");
        }

        [Fact]
        public void Outcomes()
        {
            // one team's waves against the gate and a hero who stands there; and two teams with a hero in the crowd
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                int e = team == Team.Blue ? 1 : -1, g = team == Team.Blue ? 4 : 1; var m = new LaneMatch(onlyWavesOf: team, map: Open.Value); for (int s = 0; s < 6; s++) m.Hero(s, 0, 1_500 * s - 4_000);
                var log = ""; while (m.World.Tick < 9_000) { m.StepOnly(); if (m.World.Tick % 1_500 == 0) log += $" {m.World.Structures[g].State.Hp}/{m.World.Structures[team == Team.Blue ? 3 : 0].State.Hp}"; }
                _o.WriteLine($"RES gate/core HP of the others under waves of {team}:{log}");
            }
            foreach (int crowd in new[] { 6, 12, 24 })
            {
                var m = new LaneMatch(waves: false).Hero(3, 0, 26_000); for (int i = 0; i < crowd; i++) m.Minion(Team.Blue, -3_000 - 900 * (i / 4), 24_600 + 900 * (i % 4)); m.Until(600);
                _o.WriteLine($"RES crowd {crowd}: attacks {m.Events.Count(x => x.Kind == SimEventKind.AttackStarted)}, attackers {m.Events.Where(x => x.Kind == SimEventKind.AttackStarted && x.Tick > 200).Select(x => x.SourceId).Distinct().Count()}, overlap {m.DeepestOverlap}");
            }
        }

        [Fact]
        public void Full_mirrored()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                var r = new Random(99_000 + seed); var m = new LaneMatch();
                while (m.World.Tick < 27_000)
                {
                    int now = m.World.Tick;
                    for (int s = 0; s < 3; s++) { if (r.Next(60) != 0 && now > 0) continue; int x = r.Next(-52_000, 52_000), y = (r.Next(2) * 2 - 1) * r.Next(22_000, 30_000); m.World.Heroes[s].ImmuneEndTick = m.World.Heroes[s + 3].ImmuneEndTick = 1_000_000; m.Send(s, Verb.Move, x: x, y: y).Send(s + 3, Verb.Move, x: -x, y: y); }
                    m.Step();
                    foreach (var lane in new[] { SmithLane.Upper, SmithLane.Lower })
                    {
                        var b = m.World.Minions.Where(q => q.Lane == lane && q.Team == Team.Blue).ToArray(); var d = m.World.Minions.Where(q => q.Lane == lane && q.Team == Team.Red).ToArray();
                        Assert.True(b.Length == d.Length && b.Zip(d).All(p => p.First.Place == new Vec2(-p.Second.Place.X, p.Second.Place.Y) && p.First.State.Hp == p.Second.State.Hp), $"seed {seed} tick {now}");
                    }
                }
            }
            _o.WriteLine("RES mirrored: 8 matches fine");
        }
    }
}
