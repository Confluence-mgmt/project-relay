using System.Reflection;
using Relay.Sim;
namespace Relay.Tools.Tests.Matches
{
    public class ZReview
    {
        static readonly int N = int.Parse(Environment.GetEnvironmentVariable("ZN") ?? "100");
        static readonly object L = new();
        static void Out(string s) { lock (L) System.IO.File.AppendAllText("/tmp/zz.txt", s + "\n"); }
        static BotSkill Unchained(BotSkill s)
        {
            var c = (BotSkill)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(s, null)!;
            typeof(BotSkill).GetField("<ChainTicks>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(c, s.RestTicks);
            Assert.Equal((s.RestTicks, s.RestTicks), (c.ChainTicks, c.RestTicks));
            return c;
        }
        static readonly HeroSheet J = HeroSheet.Jinwoo, B = HeroSheet.Braum, K = HeroSheet.Kite, V = HeroSheet.Vex;
        static readonly BotSkill[] Levels = { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong };

        [Fact]
        public void Z1_chain_against_no_chain()
        {
            foreach (var skill in Levels)
            foreach (var (name, crew) in new[] { ("braum jinwoo kite", new[] { B, J, K }), ("three jinwoos", new[] { J, J, J }), ("three vexes", new[] { V, V, V }) })
            {
                int won = 0, draw = 0, kills = 0, deaths = 0; var gaps = new[] { new List<int>(), new List<int>() }; var dashes = new int[2]; var strikes = new int[2]; var casts = new int[2]; var old = Unchained(skill);
                Parallel.For(0, N, i =>
                {
                    bool isBlue = i % 2 == 0; var last = new Dictionary<int, int>(); int k = 0, d = 0; var g = new[] { new List<int>(), new List<int>() }; var da = new int[2]; var st = new int[2]; var ca = new int[2];
                    var a = new BotCrewSheet("x", skill, crew); var b = new BotCrewSheet("y", old, crew);
                    var r = WholeMatch.Play((ulong)(500 + i / 2), isBlue ? a : b, isBlue ? b : a, (_, t) =>
                    {
                        foreach (var e in t.Events)
                        {
                            if (e.Kind != SimEventKind.CastStarted || !EntityIds.IsHero(e.SourceId)) continue;
                            int side = (e.SourceId <= 3) == isBlue ? 0 : 1; ca[side]++;
                            if (crew[(e.SourceId - 1) % 3] != J) continue;
                            if (e.Amount == 2) { da[side]++; last[e.SourceId] = e.Tick; }
                            if (e.Amount == 0) { st[side]++; if (last.Remove(e.SourceId, out int at) && e.Tick - at <= 90) g[side].Add(e.Tick - at); }
                        }
                        foreach (var x in t.Deaths) if (x.Kind == UnitKind.Hero) { if ((x.VictimId <= 3) == isBlue) d++; else k++; }
                    });
                    lock (L) { if (r.Winner == null) draw++; else if (r.Winner == (isBlue ? Team.Blue : Team.Red)) won++; kills += k; deaths += d; for (int s = 0; s < 2; s++) { gaps[s].AddRange(g[s]); dashes[s] += da[s]; strikes[s] += st[s]; casts[s] += ca[s]; } }
                });
                string Gap(int s) { gaps[s].Sort(); return gaps[s].Count == 0 ? "-" : $"{gaps[s].Count} within 3 s, middle {gaps[s][gaps[s].Count / 2]}, first {gaps[s][0]}"; }
                Out($"CHAIN {skill}, {name}: chain wins {won} of {N - draw}, kills {kills} against {deaths}; casts {casts[0]} / {casts[1]}; jinwoo E {dashes[0]} / {dashes[1]}, Q {strikes[0]} / {strikes[1]}, Q after E: {Gap(0)} // without: {Gap(1)}");
            }
        }

        [Fact]
        public void Z2_kite_plays_the_same()
        {
            int same = 0, n = 0;
            foreach (var skill in Levels) Parallel.For(0, 12, i =>
            {
                string One(BotSkill s) { long h = 17; var r = WholeMatch.Play((ulong)(900 + i), new BotCrewSheet("x", s, new[] { K, K, K }), new BotCrewSheet("y", s, new[] { K, K, K }), (w, t) => { foreach (var e in t.Events) h = unchecked(h * 31 + e.Tick * 7 + e.SourceId * 3 + (int)e.Kind + e.Amount); }); return $"{h} {r.Winner}"; }
                var w = skill; string a1 = One(w), a2 = One(w), b1 = One(Unchained(w)), b2 = One(Unchained(w)); lock (L) { n++; if (a1 == b1) same++; if (a1 != b1 || a1 != a2 || b1 != b2) Out($"SEED {900 + i} {w}: rule twice {a1 == a2}, without twice {b1 == b2}, with = without {a1 == b1}"); }
            });
            Out($"KITE alone: {same} of {n} matches the same to the last event with and without the rule");
        }

        [Fact]
        public void Z3_grace()
        {
            int grace = CombatStage.HeroReleaseGraceMm;
            foreach (var skill in new[] { BotSkill.Regular, BotSkill.Strong })
            foreach (var (name, x, y) in new[] { ("mixed", new[] { B, J, K }, new[] { B, J, K }), ("kites against jinwoos", new[] { K, K, K }, new[] { J, J, J }), ("kites against braums", new[] { K, K, K }, new[] { B, B, B }), ("jinwoos against braums", new[] { J, J, J }, new[] { B, B, B }), ("vexes against braums", new[] { V, V, V }, new[] { B, B, B }) })
            {
                int won = 0, draw = 0; long ticks = 0; int[] kill = new int[2], blows = new int[2], miss = new int[2];
                Parallel.For(0, N, i =>
                {
                    bool isBlue = i % 2 == 0; int[] ki = new int[2], bl = new int[2], mi = new int[2]; var att = new HashSet<int>(); int end = 0;
                    var a = new BotCrewSheet("x", skill, x); var b = new BotCrewSheet("y", skill, y);
                    var r = WholeMatch.Play((ulong)(700 + i / 2), isBlue ? a : b, isBlue ? b : a, (w, t) =>
                    {
                        end = w.World.Tick;
                        foreach (var e in t.Events)
                        {
                            if (!EntityIds.IsHero(e.SourceId)) continue; int side = (e.SourceId <= 3) == isBlue ? 0 : 1;
                            if (e.Kind == SimEventKind.AttackStarted && EntityIds.IsHero(e.TargetId)) att.Add(e.CastId);
                            if (!att.Contains(e.CastId)) continue;
                            if (e.Kind == SimEventKind.Damage || e.Kind == SimEventKind.Blocked || e.Kind == SimEventKind.ShieldDamaged) { bl[side]++; att.Remove(e.CastId); }
                            if (e.Kind == SimEventKind.Miss) { mi[side]++; att.Remove(e.CastId); }
                        }
                        foreach (var q in t.Deaths) if (q.Kind == UnitKind.Hero) ki[(q.VictimId <= 3) == isBlue ? 1 : 0]++;
                    });
                    lock (L) { if (r.Winner == null) draw++; else if (r.Winner == (isBlue ? Team.Blue : Team.Red)) won++; ticks += end; for (int s = 0; s < 2; s++) { kill[s] += ki[s]; blows[s] += bl[s]; miss[s] += mi[s]; } }
                });
                Out($"GRACE {grace} {skill} {name}: first wins {won} of {N - draw}, kills {kill[0]} / {kill[1]}, blows on heroes {blows[0]} / {blows[1]}, missed {miss[0]} / {miss[1]}, {ticks / N / 30} s");
            }
        }
    }
}
