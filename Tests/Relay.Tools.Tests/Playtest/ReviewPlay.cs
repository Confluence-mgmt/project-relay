using Relay.Content;
using Relay.Sim;
using Relay.Tools.Playtest;
using Xunit.Abstractions;
namespace Relay.Tools.Tests.Playtests
{
    public class ReviewPlay
    {
        private readonly ITestOutputHelper _o; public ReviewPlay(ITestOutputHelper o) => _o = o;
        static WorldState Two(HeroDef a, HeroDef b, int gap)
        {
            var w = new WorldState(1, new[] { a, a, a, b, b, b }) { Tick = 9_000 };
            foreach (var h in w.Heroes) if (h.Seat != 0 && h.Seat != 3) h.Hp = 0;
            w.Heroes[0].Position = default; w.Heroes[3].Position = new Vec2(gap, 0); return w;
        }
        [Fact] public void A_windup()
        {
            var bag = new HeroDef(1_000_000, 5000, 500, JinwooKit.Hero.Basic);
            foreach (var sheet in HeroSheet.All) foreach (var slot in Enum.GetValues<AbilitySlot>())
            {
                if (sheet.Def.Ability(slot) == null) continue;
                var never = new List<int>(); var late = new List<int>(); int period = sheet.Def.Basic.PeriodTicks; string why = "";
                for (int k = 0; k < period; k++)
                {
                    var w = Two(sheet.Def, bag, 1_600); var s = new Simulation(w); int seq = 0;
                    var first = s.Step(new[] { new StampedCommand(w.Tick, new Command(0, ++seq, 0, Verb.AttackTarget, 4, 0, 0)) });
                    int start = first.Events.Where(e => e.Kind == SimEventKind.AttackStarted && e.SourceId == 1).Select(e => e.Tick).First();
                    while (w.Tick < start + period) s.Step(Array.Empty<StampedCommand>());
                    // the second blow starts on this very tick; press k ticks after
                    while (w.Tick < start + period + k) s.Step(Array.Empty<StampedCommand>());
                    int pressed = w.Tick, answered = -1;
                    for (int t = 0; t < 40 && answered < 0; t++)
                    {
                        var d = s.Step(t == 0 ? new[] { new StampedCommand(w.Tick, new Command(0, ++seq, 0, Verb.CastQ + (int)slot, 0, 2000, 0)) } : Array.Empty<StampedCommand>());
                        if (d.CastRefusals.Count > 0) why = d.CastRefusals[0].Reason.ToString();
                        if (d.Events.Any(e => e.Kind == SimEventKind.CastStarted && e.SourceId == 1)) answered = t;
                    }
                    if (answered < 0) never.Add(k); else if (answered > 0) late.Add(k);
                }
                _o.WriteLine($"REVA {sheet.Name}.{slot}: never answered {never.Count}/{period} = {100 * never.Count / period}% (ticks {string.Join(",", never)}) late {late.Count} {why}; windup {sheet.Def.Basic.WindupTicks}");
            }
        }
        [Fact] public void B_idle()
        {
            foreach (var what in new[] { "nothing", "stop", "hold", "killed his target", "walked there" })
            {
                var w = Two(JinwooKit.Hero, JinwooKit.Hero, 1_600); var s = new Simulation(w); int seq = 0; var c = new List<StampedCommand>();
                void Do(int seat, Verb v, int t = 0, int x = 0) => c.Add(new StampedCommand(w.Tick, new Command(seat, ++seq, 0, v, t, x, 0)));
                if (what == "stop") Do(0, Verb.Stop); if (what == "hold") Do(0, Verb.Hold); if (what == "walked there") Do(0, Verb.Move, 0, 200);
                if (what == "killed his target") { w.Heroes[4].Hp = 50; w.Heroes[4].Position = new Vec2(-1_600, 0); Do(0, Verb.AttackTarget, 5); }
                int on = 0, by = 0;
                for (int t = 0; t < 300; t++)
                {
                    if (t == 30) Do(3, Verb.AttackTarget, 1);
                    var d = s.Step(c.ToArray()); c.Clear();
                    on += d.Events.Count(e => e.Kind == SimEventKind.Damage && e.TargetId == 1); by += d.Events.Count(e => e.Kind == SimEventKind.AttackStarted && e.SourceId == 1 && e.TargetId == 4);
                }
                _o.WriteLine($"REVB {what}: hit {on} times in 9 s, hit back {by}");
            }
        }
        [Fact] public void C_nothing()
        {
            var named = MatchMaps.FullCrossroads; var map = named.Map; map.MakeAll();
            var pit = CrossroadsMap.Pit.Center;
            foreach (string who in new[] { "people", "machine", "regular bots", "strong bots" })
            {
                var sum = new long[2, 9]; long[] all = new long[2];
                object gate = new();
                Parallel.For(0, 16, i =>
                {
                    var defs = HeroSheet.All.Take(3).Concat(HeroSheet.All.Take(3)).Select(h => h.Def).ToArray();
                    int seed = 100 + i; var s = new Simulation((ulong)seed, defs, map); var w = s.World; var my = new long[2, 9]; var n = new long[2];
                    bool bots = who.EndsWith("bots");
                    var ps = bots ? Array.Empty<Person>() : Enumerable.Range(0, 6).Select(k => new Person(k, seed, who == "machine" ? PersonProfile.Machine : null)).ToArray();
                    var crew = new MatchBots(map, (bots ? Enumerable.Range(0, 6) : Enumerable.Empty<int>()).Select(k => new BotPlayer(k, MatchBots.RoleOf(k), BotSkill.Find(who.Split(' ')[0]) ?? BotSkill.Regular, (ulong)seed, $"b{k}")).ToArray());
                    while (!w.IsOver)
                    {
                        var o = bots ? crew.Think(w).ToList() : new List<StampedCommand>();
                        foreach (var p in ps) if (p.Play(w, map) is Command c) o.Add(new StampedCommand(w.Tick, c));
                        s.Step(o);
                        if (w.Tick < 600 || w.Tick % 5 != 0) continue;
                        foreach (var h in w.Heroes)
                        {
                            int role = h.Seat % 3 == 1 ? 1 : 0; n[role]++;
                            if (!h.IsAlive) { my[role, 0]++; continue; }
                            bool m12 = false, m12blind = false, screen = false;
                            for (int u = 0; u < w.UnitCount; u++)
                            {
                                var x = w.UnitAt(u); if (!x.IsAlive || !x.IsHostileTo(h.Team)) continue;
                                long d = (x.Place - h.Position).Length; var off = x.Place - h.Position;
                                bool seen = TeamSight.Sees(w, map.Sight, h.Team, x);
                                if (d <= 12_000) { m12blind = true; if (seen) m12 = true; }
                                if (seen && Math.Abs(off.X) <= 17_000 && Math.Abs(off.Y) <= 11_000) screen = true;
                            }
                            bool home = (h.Position - map.Field!.Fountain(h.Team)).Length < 6_000;
                            if (!m12) { my[role, 1]++; if (home) my[role, 2]++; else if (h.RecallStartTick.HasValue) my[role, 3]++; else if (h.Order == OrderKind.None) my[role, 4]++; else my[role, 5]++; }
                            if (!screen) my[role, 6]++; if (!m12blind) my[role, 7]++; if (!m12 && (h.Position - pit).Length < 12_000) my[role, 8]++;
                        }
                    }
                    lock (gate) { for (int r = 0; r < 2; r++) { all[r] += n[r]; for (int k = 0; k < 9; k++) sum[r, k] += my[r, k]; } }
                });
                string[] names = { "dead", "alive&nothing12", "..at the fountain", "..recalling", "..standing without order", "..walking", "alive&nothing on screen", "alive&nothing even unseen 12", "..of them near the pit" };
                string P(int k, params int[] rs) => $"{100.0 * rs.Sum(r => sum[r, k]) / rs.Sum(r => all[r]):0.0}";
                for (int k = 0; k < 9; k++) _o.WriteLine($"REVC {who}: {names[k]}: all {P(k, 0, 1)}% lanes {P(k, 0)}% jungle {P(k, 1)}%");
            }
        }
        [Fact] public void D_presses()
        {
            var rs = Table.All(HeroSheet.All).Where(t => t.Level == "regular" && !t.HasMachineHands).ToArray(); var gate = new object(); long p = 0, d = 0, l = 0;
            Parallel.ForEach(rs.SelectMany(t => Enumerable.Range(500, 6).Select(s => (t, s))), x => { var r = x.t.Play(x.s, new PersonProfile()); lock (gate) foreach (int k in x.t.People) { p += r.Presses[k]; d += r.DeadPresses[k]; l += r.LockedPresses[k]; } });
            _o.WriteLine($"REVD presses {p}, dead in windup {100.0 * d / p:0.0}%, in own cast {100.0 * l / p:0.0}%");
        }

        [Fact] public void E_who_locks()
        {
            var map = MatchMaps.FullCrossroads.Map; map.MakeAll(); var c = new System.Collections.Concurrent.ConcurrentDictionary<string, int>(); int total = 0;
            Parallel.For(0, 8, i =>
            {
                var sheets = HeroSheet.All.Take(3).Concat(HeroSheet.All.Take(3)).ToArray(); var s = new Simulation((ulong)(300 + i), sheets.Select(h => h.Def).ToArray(), map); var w = s.World;
                var ps = Enumerable.Range(0, 6).Select(k => new Person(k, 300 + i)).ToArray();
                while (!w.IsOver)
                {
                    var o = new List<StampedCommand>(); foreach (var p in ps) if (p.Play(w, map) is Command q) o.Add(new StampedCommand(w.Tick, q));
                    var casts = w.Heroes.Select(h => h.Cast?.Slot).ToArray(); var wind = w.Heroes.Select(h => h.Windup.HasValue).ToArray();
                    Interlocked.Add(ref total, o.Count(x => AbilitySlots.Of(x.Command.Verb).HasValue));
                    var d = s.Step(o);
                    foreach (var r in d.CastRefusals.Where(r => r.Reason == CastRefusalReason.Busy)) { var cmd = o.First(x => x.Command.Seat == r.Seat).Command; c.AddOrUpdate($"{sheets[r.Seat].Name} presses {AbilitySlots.Of(cmd.Verb)} during {(wind[r.Seat] ? "his blow" : casts[r.Seat]?.ToString() ?? "?")}", 1, (_, v) => v + 1); }
                }
            });
            foreach (var x in c.OrderByDescending(x => x.Value).Take(14)) _o.WriteLine($"REVE {x.Key}: {100.0 * x.Value / total:0.0}% of all presses");
        }
    }
}
