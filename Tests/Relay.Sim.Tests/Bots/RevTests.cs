using System.Diagnostics;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Bots
{
    public class RevTests
    {
        static readonly HeroDef[] Usual = { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero };
        static readonly HeroDef[] Three = { JinwooKit.Hero, JinwooKit.Hero, JinwooKit.Hero };
        readonly ITestOutputHelper _o;
        public RevTests(ITestOutputHelper o) => _o = o;
        sealed class M { public double[] Lh = new double[4]; public int[] SmithT = new int[6]; public int[] Party = new int[4]; public List<int> EnterHp = new(); public int Pit, SmithDeaths, Deaths, CoreIgn, LostCoreIgn, Claims, HangMax; public Team? W; public int T; public string Hang = "", Core = ""; public string Ev = ""; public bool CoreFell; }
        static M Play(ulong seed, HeroDef[] h, BotSkill a, BotSkill b, bool swap = false)
        {
            var world = new WorldState(seed, h.Concat(h).ToArray());
            var sim = new Simulation(world, TestField.Map);
            var bots = new MatchBots(TestField.Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), (s < 3) != swap ? a : b, seed, $"{((s < 3) != swap ? "a" : "b")}{s % 3}")).ToArray());
            var m = new M(); var lh = new int[6]; var mode = new string[6]; var smithAt = new int[6]; var coreHp = new int[2]; var coreAt = new[] { -9999, -9999 }; var hang = new int[6]; var ign = new bool[2];
            var ev = new System.Text.StringBuilder();
            while (!world.IsOver && world.Tick <= MatchClock.DrawTick)
            {
                var orders = bots.Think(world);
                var before = world.Heroes.Select(x => x.Position).ToArray();
                bool here = world.SmithMemory.IsHere;
                for (int t = 0; t < 2; t++) { int c = world.Structures.Where(s => (int)s.Team == t && s.Kind == UnitKind.Core).Sum(s => s.State.Hp); if (c < coreHp[t]) coreAt[t] = world.Tick; coreHp[t] = c; }
                var party = new int[2];
                foreach (var bot in bots.Bots)
                {
                    int s = bot.Seat; var hero = world.Heroes[s]; string now = hero.IsAlive ? bot.Mode?.GetType().Name ?? (bot.Looks(world.Tick) ? "" : mode[s]) : "";
                    if (now == "SmithMode")
                    {
                        m.SmithT[s]++; party[s / 3]++; smithAt[s] = world.Tick;
                        int hp = hero.Hp * 100 / hero.MaxHp;
                        if (mode[s] != "SmithMode") m.EnterHp.Add(hp);
                        if (world.Tick - coreAt[s / 3] < 90) { m.CoreIgn++; ign[s / 3] = true; if (m.Core == "") m.Core = $"seed {seed} tick {world.Tick} seat {s}"; }
                    }
                    mode[s] = now;
                }
                for (int t = 0; t < 2; t++) m.Party[party[t]]++;
                var tick = sim.Step(orders);
                foreach (var d in tick.Deaths)
                {
                    if (LaneNumbers.IsMinion(d.Kind) && EntityIds.IsHero(d.KillerId)) lh[d.KillerId - 1]++;
                    if (d.Kind == UnitKind.Core) { m.CoreFell = true; if (ign[(int)d.Team!.Value]) m.LostCoreIgn++; }
                    if (d.Kind == UnitKind.Hero) { m.Deaths++; if (here && Ranges.InRange(default, d.Place, 9000)) m.Pit++; if (world.Tick - smithAt[d.VictimId - 1] < 60) m.SmithDeaths++; }
                }
                foreach (var e in tick.SmithEvents) { if (e.Kind == SmithEventKind.Claimed) m.Claims++; ev.Append((int)e.Kind).Append('@').Append(world.Tick).Append('t').Append(e.Team == null ? "-" : (e.Team == Team.Blue) != swap ? "a" : "b").Append(' '); }
                for (int s = 0; s < 6; s++)
                {
                    var x = world.Heroes[s];
                    bool idle = x.IsAlive && x.Position == before[s] && !x.Windup.HasValue && !x.Cast.HasValue && !x.RecallStartTick.HasValue && !x.Has(StatusKind.Stun) && Ranges.InRange(default, x.Position, 11500) && !world.SmithMemory.Claims.Any(c => c.HeroId == s + 1);
                    hang[s] = idle ? hang[s] + 1 : 0;
                    if (hang[s] > m.HangMax) { m.HangMax = hang[s]; m.Hang = $"seed {seed} tick {world.Tick} seat {s} {x.Position} here {world.SmithMemory.IsHere} kneel {world.SmithMemory.IsKneeling} {mode[s]}"; }
                }
            }
            m.T = world.Tick; m.W = world.Status == MatchStatus.BlueWins ? Team.Blue : world.Status == MatchStatus.RedWins ? Team.Red : null;
            int i = 0; foreach (int s in new[] { 0, 2, 3, 5 }) m.Lh[i++] = lh[s] / (m.T / 1800.0);
            m.Ev = ev + string.Join(",", world.Heroes.Select((_, s) => { var x = world.Heroes[swap ? (s + 3) % 6 : s]; return $"{(swap ? -x.Position.X : x.Position.X)}/{x.Position.Y}/{x.Hp}"; }));
            return m;
        }
        static int N => int.Parse(Environment.GetEnvironmentVariable("REV_N") ?? "2");
        [Fact] public void Stats()
        {
            foreach (var skill in new[] { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong })
                foreach (var h in new[] { Usual, Three })
                {
                    var all = new M[N];
                    Parallel.For(0, N, i => all[i] = Play((ulong)(551_000 + i), h, skill, skill));
                    var l = all.SelectMany(m => m.Lh).OrderBy(x => x).ToArray(); var hp = all.SelectMany(m => m.EnterHp).OrderBy(x => x).ToArray();
                    double P(double p) => l[(int)(p * (l.Length - 1))];
                    _o.WriteLine($"{skill} {(h == Usual ? "jbk" : "jjj")}: LH/min avg {l.Average():0.00} min {l[0]:0.00} p1 {P(.01):0.00} p5 {P(.05):0.00} p50 {P(.5):0.00} below2 {l.Count(x => x < 2)}/{l.Length} below1 {l.Count(x => x < 1)} | chunks of 8 with >3 below2: {Enumerable.Range(0, N / 8).Count(c => all.Skip(c * 8).Take(8).SelectMany(m => m.Lh).Count(x => x < 2) > 3)} avg<2.5: {Enumerable.Range(0, N / 8).Count(c => all.Skip(c * 8).Take(8).SelectMany(m => m.Lh).Average() < 2.5)} of {N / 8}");
                    _o.WriteLine($"   claims {all.Average(m => m.Claims):0.00} deaths {all.Average(m => m.Deaths):0.0} pit {all.Average(m => m.Pit):0.00} smithmode deaths {all.Average(m => m.SmithDeaths):0.00} | mode ticks per seat {all.Average(m => m.SmithT.Average()):0} party1/2/3 {all.Sum(m => m.Party[1])}/{all.Sum(m => m.Party[2])}/{all.Sum(m => m.Party[3])} enterHp min {(hp.Length > 0 ? hp[0] : -1)} p5 {(hp.Length > 0 ? hp[hp.Length / 20] : -1)} below50 {hp.Count(x => x < 50)}/{hp.Length}");
                    var wh = all.OrderByDescending(m => m.HangMax).First();
                    _o.WriteLine($"   hang max {wh.HangMax} ({wh.Hang}), >150: {all.Count(m => m.HangMax > 150)} | core hit while SmithMode: ticks {all.Sum(m => m.CoreIgn)} matches {all.Count(m => m.CoreIgn > 0)} then lost {all.Sum(m => m.LostCoreIgn)} e.g. {all.FirstOrDefault(m => m.LostCoreIgn > 0)?.Core} | core fell {all.Count(m => m.CoreFell)}");
                }
        }
        [Fact] public void MirrorAndRepeat()
        {
            int bad = 0, rep = 0;
            Parallel.For(0, N / 4, i =>
            {
                var h = i % 2 == 0 ? Usual : Three; var (a, b) = i % 3 == 0 ? (BotSkill.Strong, BotSkill.Regular) : i % 3 == 1 ? (BotSkill.Exact, BotSkill.Strong) : (BotSkill.Beginner, BotSkill.Regular);
                var x = Play((ulong)(661_000 + i), h, a, b); var y = Play((ulong)(661_000 + i), h, a, b); var z = Play((ulong)(661_000 + i), h, a, b, true);
                if (x.Ev != y.Ev || x.T != y.T) Interlocked.Increment(ref rep);
                if (x.Ev != z.Ev || x.T != z.T) Interlocked.Increment(ref bad);
            });
            _o.WriteLine($"of {N / 4}: not repeated {rep}, not mirrored {bad}");
        }
        [Fact] public void Time()
        {
            foreach (var skill in new[] { BotSkill.Strong, BotSkill.Exact })
            {
                var think = new List<double>(); var step = new List<double>();
                for (int i = 0; i < 9; i++)
                {
                    var world = new WorldState((ulong)(771_000 + i), Usual.Concat(Usual).ToArray()); var sim = new Simulation(world, TestField.Map);
                    var bots = new MatchBots(TestField.Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), skill, (ulong)i, $"p{s}")).ToArray());
                    while (!world.IsOver) { long t0 = Stopwatch.GetTimestamp(); var o = bots.Think(world); long t1 = Stopwatch.GetTimestamp(); sim.Step(o); long t2 = Stopwatch.GetTimestamp(); if (i == 0) continue; think.Add((t1 - t0) * 1e6 / Stopwatch.Frequency); step.Add((t2 - t1) * 1e6 / Stopwatch.Frequency); }
                }
                foreach (var (n, l) in new[] { ("think", think), ("step", step) }) { l.Sort(); _o.WriteLine($"{skill} {n} us: mean {l.Average():0.0} p50 {l[l.Count / 2]:0.0} p99 {l[l.Count * 99 / 100]:0.0} p99.9 {l[l.Count * 999 / 1000]:0.0} max {l[^1]:0}"); }
            }
        }
    }
}
