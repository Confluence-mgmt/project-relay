using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools.Playtest
{
    /// <summary>Who plays against whom. The name is how a match is found again: name and seed are all it takes.</summary>
    public sealed record Table(string Name, string Level, IReadOnlyList<int> People, IReadOnlyList<HeroSheet> Heroes, bool HasMachineHands = false)
    {
        private static readonly string[] Levels = { "beginner", "regular", "strong" };

        /// <summary>
        /// "alone": one average player in the upper lane, two bots on his side, three against him, all bots of one level. "team": three people against three bots.
        /// "machine": the same three with the hands of a machine, to know what is the fault of the hands. "people": six people, so that no bot has a say.
        /// </summary>
        public static IReadOnlyList<Table> All(IReadOnlyList<HeroSheet> roster)
        {
            var tables = new List<Table>();
            HeroSheet At(int i) => roster[i % roster.Count];
            var usual = new[] { At(0), At(1), At(2) };
            foreach (string level in Levels)
            {
                foreach (var hero in roster) tables.Add(new Table($"alone-{level}-{hero.Name}", level, new[] { 0 }, new[] { hero, At(1), At(2) }.Concat(usual).ToArray()));
                tables.Add(new Table($"team-{level}", level, new[] { 0, 1, 2 }, usual.Concat(usual).ToArray()));
                tables.Add(new Table($"machine-{level}", level, new[] { 0, 1, 2 }, usual.Concat(usual).ToArray(), HasMachineHands: true));
            }
            tables.Add(new Table("people", "regular", new[] { 0, 1, 2, 3, 4, 5 }, usual.Concat(usual).ToArray()));
            return tables;
        }

        public FeelRecord Play(int seed, PersonProfile person, Action<ReplayRecorder>? save = null) =>
            FeelMatch.Play(seed, Heroes, BotSkill.Find(Level) ?? throw new InvalidOperationException($"There is no bot level \"{Level}\"."), People, HasMachineHands ? PersonProfile.Machine : person, save);
    }

    /// <summary>Plays the matches and turns them into numbers.</summary>
    public static class MatchBench
    {
        /// <summary>Someone reacts, and then his hand needs as long again. Who is dead by then had no chance to answer.</summary>
        public const int AnswerTicks = 18;

        /// <summary>Walking through a patch of 6 m takes 1.1 s. Who is in it for 3 s stands there.</summary>
        private const int StayTicks = 90;

        private const double Minute = 1_800, Second = 30;

        public static void Measure(Sheet to, IReadOnlyList<HeroSheet> roster, PersonProfile person, int count, int seed)
        {
            MatchMaps.FullCrossroads.Map.MakeAll();
            var tables = Table.All(roster);
            var jobs = tables.SelectMany(t => Enumerable.Range(seed, count).Select(s => (Table: t, Seed: s))).ToArray();
            var records = new FeelRecord[jobs.Length];
            Parallel.For(0, jobs.Length, i => records[i] = jobs[i].Table.Play(jobs[i].Seed, person));
            to.Set("matches", jobs.Length, $"{count} of each kind, seeds {seed} to {seed + count - 1}");
            Write(to, roster, jobs.Zip(records, (j, r) => (j.Table, Record: r)).ToArray());
        }

        /// <summary>What these matches say. The people always sit on the blue side.</summary>
        public static void Write(Sheet to, IReadOnlyList<HeroSheet> roster, (Table Table, FeelRecord Record)[] played)
        {
            var tables = played.Select(p => p.Table).Distinct().ToArray();

            foreach (string level in tables.Where(t => t.People.Count < 6).Select(t => t.Level).Distinct())
            {
                var alone = played.Where(p => p.Table.Level == level && p.Table.People.Count == 1).ToArray();
                Against(to, $"alone.{level}", alone);
                foreach (var hero in roster) Against(to, $"alone.{level}.{hero.Name}", alone.Where(p => p.Table.Heroes[0] == hero).ToArray());
                Against(to, $"team.{level}", played.Where(p => p.Table.Level == level && p.Table.People.Count == 3 && !p.Table.HasMachineHands).ToArray());
                Against(to, $"machine.{level}", played.Where(p => p.Table.Level == level && p.Table.HasMachineHands).ToArray());
            }

            var machines = played.Where(p => p.Table.HasMachineHands).ToArray();
            played = played.Except(machines).ToArray();
            var all = played.SelectMany(p => p.Table.People.Select(seat => (p.Table, p.Record, Seat: seat))).ToArray();
            Lives(to, "player", all.Where(p => p.Table.Level == "regular").ToArray());
            Lives(to, "people", all.Where(p => p.Table.People.Count == 6).ToArray());
            var bots = played.Where(p => p.Table.People.Count < 6 && p.Table.Level == "regular")
                .SelectMany(p => Enumerable.Range(0, 6).Where(s => !p.Table.People.Contains(s)).Select(seat => (p.Table, p.Record, Seat: seat))).ToArray();
            Brush(to, "bots", bots);
            var regular = played.Where(p => p.Table.Level == "regular").ToArray();
            to.Set("match.damage_from_brush_percent", 100.0 * regular.Sum(p => p.Record.FromBrush) / Math.Max(1, regular.Sum(p => p.Record.Damage)));
            Gaps(to, played.Where(p => p.Table.People.Count == 6).Select(p => p.Record).ToArray());
        }

        private static string At(Table table, int seed, int tick) => string.Create(CultureInfo.InvariantCulture, $"{table.Name}, seed {seed}, tick {tick}");

        private static void Against(Sheet to, string name, (Table Table, FeelRecord Record)[] played)
        {
            if (played.Length == 0) return;
            to.Set($"{name}.win_percent", 100.0 * played.Count(p => p.Record.Winner == Team.Blue) / played.Length, $"{played.Length} matches");
            double kills = 0, deaths = 0;
            foreach (var (table, record) in played)
                foreach (int seat in table.People) (kills, deaths) = (kills + record.Kills[seat], deaths + record.DeathsOf(seat));
            int people = played.Sum(p => p.Table.People.Count);
            to.Set($"{name}.kills", kills / people);
            to.Set($"{name}.kills_per_death", kills / Math.Max(1, deaths));
            var worst = played.OrderByDescending(p => p.Table.People.Sum(p.Record.DeathsOf) - p.Table.People.Sum(s => p.Record.Kills[s])).First();
            var first = worst.Record.Deaths.FirstOrDefault(d => worst.Table.People.Contains(d.Seat));
            to.Set($"{name}.deaths", deaths / people, first == null ? "" : At(worst.Table, worst.Record.Seed, first.Tick));
            to.Set($"{name}.no_kill_percent", 100.0 * played.Count(p => p.Table.People.Sum(s => p.Record.Kills[s]) == 0) / played.Length);
        }

        /// <summary>What it is like to be in these seats.</summary>
        private static void Lives(Sheet to, string name, (Table Table, FeelRecord Record, int Seat)[] seats)
        {
            if (seats.Length == 0) return;
            double minutes = seats.Sum(s => s.Record.Ticks) / Minute;
            to.Set($"{name}.deaths_per_minute", seats.Sum(s => s.Record.DeathsOf(s.Seat)) / minutes);
            to.Set($"{name}.dead_percent", Share(seats, r => r.Dead));
            to.Set($"{name}.nothing_to_do_percent", Share(seats, r => r.Idle));
            to.Set($"{name}.alive_with_nothing_percent", Share(seats, r => r.Idle) - Share(seats, r => r.Dead));
            to.Set($"{name}.walk_back_percent", Share(seats, r => r.OnTheWay));
            to.Set($"{name}.waiting_percent", Share(seats, r => r.Idle) - Share(seats, r => r.OnTheWay) - Share(seats, r => r.Dead));
            var bored = seats.OrderByDescending(s => s.Record.LongestIdle[s.Seat]).First();
            to.Set($"{name}.longest_nothing_s", seats.Average(s => s.Record.LongestIdle[s.Seat]) / Second, At(bored.Table, bored.Record.Seed, bored.Record.LongestIdleTick[bored.Seat]));
            to.Set($"{name}.weak_percent", Share(seats, r => r.Weak));
            to.Set($"{name}.first_step_min", seats.Average(s => s.Record.FirstLevel[s.Seat] == 0 ? s.Record.Ticks : s.Record.FirstLevel[s.Seat]) / Minute);
            to.Set($"{name}.last_hits_per_minute", seats.Sum(s => s.Record.LastHits[s.Seat]) / minutes);
            to.Set($"{name}.clicks_per_minute", seats.Sum(s => s.Record.Clicks[s.Seat]) / minutes);
            to.Set($"{name}.misclick_percent", 100.0 * seats.Sum(s => s.Record.Misclicks[s.Seat]) / Math.Max(1, seats.Sum(s => s.Record.Clicks[s.Seat])));

            var pressed = seats.Where(s => s.Record.DeadPresses[s.Seat] > 0).Select(s => At(s.Table, s.Record.Seed, s.Record.FirstDeadPress[s.Seat])).FirstOrDefault() ?? "";
            to.Set($"{name}.dead_press_percent", 100.0 * seats.Sum(s => s.Record.DeadPresses[s.Seat]) / Math.Max(1, seats.Sum(s => s.Record.Presses[s.Seat])), pressed);

            to.Set($"{name}.locked_press_percent", 100.0 * seats.Sum(s => s.Record.LockedPresses[s.Seat]) / Math.Max(1, seats.Sum(s => s.Record.Presses[s.Seat])));
            var deaths = seats.SelectMany(s => s.Record.Deaths.Where(d => d.Seat == s.Seat).Select(d => (s.Table, s.Record, Death: d))).ToArray();
            var helpless = deaths.Where(d => d.Death.OpenTicks < AnswerTicks && d.Death.Started >= 40).ToArray();
            to.Set($"{name}.helpless_death_percent", 100.0 * helpless.Length / Math.Max(1, deaths.Length),
                helpless.Length == 0 ? "" : At(helpless[0].Table, helpless[0].Record.Seed, helpless[0].Death.Tick));
            var healthy = deaths.Where(d => d.Death.Started >= 70).Select(d => d.Death.OpenTicks / Second).OrderBy(t => t).ToArray();
            to.Set($"{name}.time_to_die_s", healthy.Length == 0 ? 0 : healthy[healthy.Length / 2], $"from 70% HP or more, half of {healthy.Length} deaths");
            var unseen = deaths.Where(d => d.Death.IsUnseen).ToArray();
            to.Set($"{name}.unseen_death_percent", 100.0 * unseen.Length / Math.Max(1, deaths.Length), unseen.Length == 0 ? "" : At(unseen[0].Table, unseen[0].Record.Seed, unseen[0].Death.Tick));
            Brush(to, name, seats);
            var ambushed = seats.OrderByDescending(s => s.Record.HiddenFoe[s.Seat]).First();
            to.Set($"{name}.hidden_foe_s_per_match", seats.Average(s => s.Record.HiddenFoe[s.Seat]) / Second,
                At(ambushed.Table, ambushed.Record.Seed, ambushed.Record.HiddenFoeTick[ambushed.Seat]));
        }

        private static void Brush(Sheet to, string name, (Table Table, FeelRecord Record, int Seat)[] seats)
        {
            if (seats.Length == 0) return;
            var hidden = seats.OrderByDescending(s => s.Record.LongestBrush[s.Seat]).First();
            to.Set($"{name}.brush_s_per_match", seats.Average(s => s.Record.InBrush[s.Seat]) / Second);
            var matches = seats.GroupBy(s => s.Record).ToArray();
            to.Set($"{name}.stays_in_brush_percent", 100.0 * matches.Count(m => m.Any(s => s.Record.LongestBrush[s.Seat] > StayTicks)) / matches.Length,
                string.Create(CultureInfo.InvariantCulture, $"{hidden.Record.LongestBrush[hidden.Seat] / Second:0.0} s in {At(hidden.Table, hidden.Record.Seed, hidden.Record.LongestBrushTick[hidden.Seat])}"));
            to.Set($"{name}.longest_brush_s", hidden.Record.LongestBrush[hidden.Seat] / Second, At(hidden.Table, hidden.Record.Seed, hidden.Record.LongestBrushTick[hidden.Seat]));
        }

        private static double Share((Table Table, FeelRecord Record, int Seat)[] seats, Func<FeelRecord, int[]> what) =>
            100.0 * seats.Sum(s => (long)what(s.Record)[s.Seat]) / seats.Sum(s => (long)s.Record.Ticks);

        /// <summary>Two teams of the same people: whatever gap opens between them, luck and the rules made it.</summary>
        private static void Gaps(Sheet to, FeelRecord[] records)
        {
            if (records.Length == 0) return;
            var lengths = records.Select(r => r.Ticks).OrderBy(t => t).ToArray();
            to.Set("match.half_over_min", lengths[lengths.Length / 2] / Minute);
            foreach (int minute in new[] { 3, 5, 8, 11 })
            {
                var going = records.Where(r => r.Gold.Count > minute).ToArray();
                if (going.Length == 0) continue;
                static double Lead(int[] bySeat) => bySeat[0] + bySeat[1] + bySeat[2] - bySeat[3] - bySeat[4] - bySeat[5];
                to.Set($"match.gold_gap_percent.{minute:00}", going.Average(r => 100 * Math.Abs(Lead(r.Gold[minute])) / Math.Max(1, r.Gold[minute].Sum() / 2.0)));
                to.Set($"match.lane_level_gap.{minute:00}", going.Average(r => (Math.Abs(r.Levels[minute][0] - r.Levels[minute][3]) + Math.Abs(r.Levels[minute][2] - r.Levels[minute][5])) / 2.0));
                var ahead = going.Where(r => r.Winner != null && Lead(r.Gold[minute]) != 0).ToArray();
                if (ahead.Length > 0) to.Set($"match.leader_wins_percent.{minute:00}", 100.0 * ahead.Count(r => Lead(r.Gold[minute]) > 0 == (r.Winner == Team.Blue)) / ahead.Length);
            }
        }
    }
}
