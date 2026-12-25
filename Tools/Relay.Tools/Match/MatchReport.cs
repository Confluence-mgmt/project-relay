using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// Many matches of bots, and what they say about the pace. Read it as a comparison of two sets of rules, or as a search for what is
    /// broken. How a match feels, and what people would do, it cannot say.
    /// </summary>
    public static class MatchReport
    {
        private static readonly string[] Roles = { "solo", "jungle", "carry" };

        /// <summary>Two crews of the same strength, who change sides after every match. Every match has a seed of its own: the same one with
        /// the sides swapped would be the same match again and tell nothing new. The same call always gives the same list.</summary>
        public static IReadOnlyList<MatchRecord> Play(int count, ulong seed, BotSkill skill, BotSkill other,
            IReadOnlyList<HeroSheet>? heroes = null, IReadOnlyList<HeroSheet>? otherHeroes = null)
        {
            MatchMaps.FullCrossroads.Map.MakeAll();
            var records = new MatchRecord[count];
            Parallel.For(0, count, i =>
            {
                var a = new BotCrewSheet("a", skill, heroes);
                var b = new BotCrewSheet("b", other, otherHeroes ?? heroes);
                records[i] = i % 2 == 0 ? WholeMatch.Play(seed + (ulong)i, a, b) : WholeMatch.Play(seed + (ulong)i, b, a);
            });
            return records;
        }

        public static void Print(TextWriter to, IReadOnlyList<MatchRecord> records)
        {
            void Line(FormattableString text) => to.WriteLine(text.ToString(CultureInfo.InvariantCulture));
            int count = records.Count;
            var lengths = records.Select(r => r.Ticks).OrderBy(t => t).ToArray();
            Line($"{count} matches");
            Line($"length      shortest {Clock(lengths[0])}, a quarter by {Clock(At(lengths, 25))}, half by {Clock(At(lengths, 50))}, three quarters by {Clock(At(lengths, 75))}, longest {Clock(lengths[^1])}");
            Line($"ended by    core {Share(r => r.CoreFell)}, structures at 15:00 {Share(r => !r.CoreFell && !r.HadOvertime)}, ring {Share(r => r.HadOvertime && r.Winner != null)}, draw {Share(r => r.Winner == null)}");
            Line($"sides       blue {Share(r => r.Winner == Team.Blue)}, red {Share(r => r.Winner == Team.Red)}");
            foreach (var crew in records.SelectMany(r => r.Crews).GroupBy(c => (c.Name, c.Skill, Heroes: string.Join(", ", c.Heroes.Select(h => h.Name)))).Select(g => g.Key).OrderBy(c => c.Name, StringComparer.Ordinal))
                Line($"crew {crew.Name}      {crew.Skill} ({crew.Heroes}), won {Share(r => r.Winner is Team w && r.Crews[(int)w].Name == crew.Name)}");

            var firstGates = records.Where(r => r.Gates.Count > 0).Select(r => r.Gates[0].Tick).OrderBy(t => t).ToArray();
            Line($"first gate  in {Percent(firstGates.Length, count)}{(firstGates.Length == 0 ? "" : $", a quarter by {Clock(At(firstGates, 25))}, half by {Clock(At(firstGates, 50))}, three quarters by {Clock(At(firstGates, 75))}")}");
            var withGate = records.Where(r => r.Gates.Count > 0 && r.Winner != null).ToArray();
            Line($"            who took it won {Percent(withGate.Count(r => r.Gates[0].Owner != r.Winner), withGate.Length)}, gates per match {Mean(r => r.Gates.Count):0.0}");
            var firstKills = records.Where(r => r.TakedownTicks.Count > 0).Select(r => r.TakedownTicks[0]).OrderBy(t => t).ToArray();
            Line($"takedowns   {Mean(r => r.Takedowns.Sum()):0.0} per match, first one half by {(firstKills.Length == 0 ? "never" : Clock(At(firstKills, 50)))}, deaths that paid nobody {Mean(r => r.UnpaidDeaths):0.0}");
            var behind = records.Where(r => r.Winner != null).ToArray();
            // A full item costs about 3,000 (R124), so: a third of one, a whole one, two.
            Line($"comebacks   the winner was once behind by {string.Join(", ", new[] { 1_000, 3_000, 6_000 }.Select((gold, i) => $"{gold.ToString("N0", CultureInfo.InvariantCulture)}{(i == 0 ? " gold" : "")} {Percent(behind.Count(r => r.CameBackFrom >= gold), behind.Length)}"))}");
            var claims = records.SelectMany(r => r.SmithClaims.Select(c => (Match: r, c.Tick, c.Team))).ToArray();
            Line($"smith       claimed {Mean(r => r.SmithClaims.Count):0.00} times per match (1st visit {claims.Count(c => c.Tick < 5 * WholeMatch.Minute)}, 2nd {claims.Count(c => c.Tick / WholeMatch.Minute is >= 5 and < 8)}, 3rd {claims.Count(c => c.Tick / WholeMatch.Minute is >= 8 and < 11)}, 4th {claims.Count(c => c.Tick >= 11 * WholeMatch.Minute)}), no claim in {Share(r => r.SmithClaims.Count == 0)}, who claimed first won {Percent(records.Count(r => r.SmithClaims.Count > 0 && r.SmithClaims[0].Team == r.Winner), records.Count(r => r.SmithClaims.Count > 0 && r.Winner != null))}");
            Line($"            deaths in the pit {Mean(r => r.PitDeaths):0.00} per match, {string.Join(", ", Enum.GetValues<SmithEventKind>().Select(k => $"{k} {Mean(r => r.Smith.GetValueOrDefault(k)).ToString("0.0", CultureInfo.InvariantCulture)}"))}");
            foreach (int minute in new[] { 3, 5, 8, 10 })
            {
                var decided = behind.Where(r => r.Gold.Count > minute + 1 && r.Lead(minute) != 0).ToArray();
                Line($"            who has more gold at {minute}:00 wins {Percent(decided.Count(r => r.Lead(minute) > 0 == (r.Winner == Team.Blue)), decided.Length)} of {decided.Length}");
            }

            Line($"");
            Line($"for docs/design/PACE.md");
            Line($"            half of the matches are over at {Clock(At(lengths, 50))}, {Share(r => r.Ticks >= MatchClock.OvertimeTick)} reach 15:00, half of the first gates fall by {(firstGates.Length == 0 ? "never" : Clock(At(firstGates, 50)))}");
            foreach (int levels in new[] { 1, 2 })
            {
                var ahead = behind.Where(r => r.Levels.Count > 9 && Math.Abs(r.LevelLead(8)) >= 3 * levels).ToArray();
                Line($"            the team ahead by {levels} level{(levels == 1 ? "" : "s")} a hero or more at 8:00 wins {Percent(ahead.Count(r => r.LevelLead(8) > 0 == (r.Winner == Team.Blue)), ahead.Length)} of {ahead.Length} such matches");
            }
            var some = behind.Where(r => r.Levels.Count > 9 && r.LevelLead(8) != 0).ToArray();
            Line($"            the team with more levels at 8:00, one in all is enough, wins {Percent(some.Count(r => r.LevelLead(8) > 0 == (r.Winner == Team.Blue)), some.Length)} of {some.Length}");

            Line($"");
            Line($"by minute, per hero. Only matches that are still going on");
            Line($"minute  matches  gold solo  jungle  carry | level solo  jungle  carry | gap of the teams | takedowns in it");
            for (int minute = 0; minute <= 15; minute++)
            {
                var alive = records.Where(r => r.Gold.Count > minute + 1).ToArray();
                if (alive.Length == 0) break;
                double Of(Func<MatchRecord, IReadOnlyList<int[]>> curve, int role) => alive.Average(r => (curve(r)[minute][role] + curve(r)[minute][role + 3]) / 2.0);
                Line($"{minute,6}  {alive.Length,7}  {Of(r => r.Gold, 0),9:0}  {Of(r => r.Gold, 1),6:0}  {Of(r => r.Gold, 2),5:0} | {Of(r => r.Levels, 0),9:0.0}  {Of(r => r.Levels, 1),6:0.0}  {Of(r => r.Levels, 2),5:0.0} | {alive.Average(r => Math.Abs(r.Lead(minute))),16:0} | {alive.Average(r => r.TakedownTicks.Count(t => t / WholeMatch.Minute == minute)),15:0.0}");
            }

            Line($"");
            Line($"full items, boots not counted");
            foreach (int role in new[] { 0, 1, 2 })
                Line($"{Roles[role],-6}  at 6:00 {ItemsAt(6, role)}, 10:00 {ItemsAt(10, role)}, 14:00 {ItemsAt(14, role)}, {records.Average(r => (r.Unspent[role] + r.Unspent[role + 3]) / 2.0):0} gold left at the end");
            for (int number = 1; number <= 4; number++)
            {
                var ticks = records.SelectMany(r => r.ItemTicks).Where(t => t.Count >= number).Select(t => t[number - 1]).OrderBy(t => t).ToArray();
                Line($"number {number}  {Percent(ticks.Length, count * WorldState.SeatCount)} get it, half of them by {(ticks.Length == 0 ? "never" : Clock(At(ticks, 50)))}");
            }

            string ItemsAt(int minute, int role)
            {
                var alive = records.Where(r => r.Items.Count > minute + 1).ToArray();
                return alive.Length == 0 ? "-" : alive.Average(r => (r.Items[minute][role] + r.Items[minute][role + 3]) / 2.0).ToString("0.0", CultureInfo.InvariantCulture);
            }

            Line($"");
            Line($"by hero and role, per match");
            Line($"hero    role    won    gold   gold a minute  last hits  camps  takedowns  deaths  orders a second  refused");
            foreach (var group in records.SelectMany(r => Enumerable.Range(0, 6).Select(seat => (Match: r, Seat: seat, Hero: r.Crews[seat / 3].Heroes[seat % 3].Name)))
                .GroupBy(s => (s.Hero, Role: s.Seat % 3)).OrderBy(g => g.Key.Hero, StringComparer.Ordinal).ThenBy(g => g.Key.Role))
            {
                double Avg(Func<MatchRecord, IReadOnlyList<int>> what) => group.Average(s => what(s.Match)[s.Seat]);
                double gold = group.Average(s => s.Match.Gold[^1][s.Seat]), minutes = group.Average(s => s.Match.Ticks) / WholeMatch.Minute;
                Line($"{group.Key.Hero,-7} {Roles[group.Key.Role],-6}  {Percent(group.Count(s => s.Match.Winner is Team w && (int)w == s.Seat / 3), group.Count()),4}  {gold,5:0}  {gold / minutes,14:0}  {Avg(r => r.LastHits),9:0.0}  {Avg(r => r.Camps),5:0.0}  {Avg(r => r.Takedowns),9:0.0}  {Avg(r => r.Deaths),6:0.0}  {Avg(r => r.Orders) / minutes / 60,15:0.00}  {Avg(r => r.Refused),7:0.0}");
            }

            Line($"");
            Line($"by spec and upgrade");
            // Only against the same hero with the other spec, in the same role: then nothing else is different between the two sides.
            var met = records.Where(r => r.Winner != null).SelectMany(r => Enumerable.Range(0, 6).Where(seat => r.Specs[(seat + 3) % 6].Spec is var other
                    && r.Specs[seat].Spec != SpecId.None && other != SpecId.None && other != r.Specs[seat].Spec && SpecTable.Of(other).Hero == SpecTable.Of(r.Specs[seat].Spec).Hero)
                .Select(seat => (Spec: r.Specs[seat], Has: (int)r.Winner!.Value == seat / 3, Hits: r.LastHits[seat]))).ToArray();
            foreach (var spec in met.GroupBy(s => s.Spec.Spec).OrderBy(g => g.Key))
                Line($"{spec.Key,-12} won {Percent(spec.Count(s => s.Has), spec.Count()),4} of {spec.Count(),5} against the other one, {spec.Average(s => s.Hits):0} last hits: {string.Join(", ", spec.GroupBy(s => s.Spec.Upgrade).OrderBy(g => g.Key).Select(u => $"{(u.Key == UpgradeId.None ? "over before 6:15" : u.Key.ToString())} {Percent(u.Count(s => s.Has), u.Count())} of {u.Count()}"))}");

            Line($"");
            Line($"what they did, share of the time");
            foreach (int role in new[] { 0, 1, 2 })
            {
                var spent = records.SelectMany(r => new[] { r.Modes[role], r.Modes[role + 3] }).SelectMany(m => m).GroupBy(m => m.Key).Select(g => (Name: g.Key, Ticks: g.Sum(m => (long)m.Value))).OrderByDescending(m => m.Ticks).ThenBy(m => m.Name, StringComparer.Ordinal).ToArray();
                long all = spent.Sum(m => m.Ticks);
                Line($"{Roles[role],-6}  {string.Join(", ", spent.Select(m => $"{m.Name.Replace("Mode", "").ToLowerInvariant()} {m.Ticks * 100 / all}%"))}");
            }

            string Share(Func<MatchRecord, bool> fits) => Percent(records.Count(fits), count);
            double Mean(Func<MatchRecord, int> of) => records.Average(of);
        }

        private static int At(IReadOnlyList<int> sorted, int percent) => sorted[Math.Min(sorted.Count - 1, sorted.Count * percent / 100)];

        private static string Percent(int part, int all) => all == 0 ? "-" : $"{(100.0 * part / all).ToString("0", CultureInfo.InvariantCulture)}%";

        private static string Clock(int tick) => $"{tick / WholeMatch.Minute}:{tick / Simulation.TicksPerSecond % 60:00}";
    }
}
