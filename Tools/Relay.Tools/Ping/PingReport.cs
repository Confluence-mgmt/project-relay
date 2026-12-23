#if DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Relay.Sim;
using Relay.Tools.Matrix;

namespace Relay.Tools
{
    /// <summary>
    /// Who gains from a bad line (docs/design/PING.md, rulings R90 and R95). Heroes are not equally strong against each other, so a
    /// line is judged against the same two heroes on equal lines: what counts is how much better he does with it.
    /// </summary>
    public sealed class PingReport
    {
        /// <summary>The good line.</summary>
        public const int GoodMs = 20;

        /// <summary>The longer ones that play against it.</summary>
        public static readonly IReadOnlyList<int> LongerMs = new[] { 50, 80, 120, 200 };

        /// <summary>Equal lines, for corrections and guards.</summary>
        public static readonly IReadOnlyList<int> BandMs = new[] { 30, 80, 140, 200 };

        private PingReport(IReadOnlyList<PingRow> fair, IReadOnlyList<PingRow> lines, IReadOnlyList<PingRow> switches, IReadOnlyList<BandRow> bands) =>
            (Fair, Lines, Switches, Bands) = (fair, lines, switches, bands);

        /// <summary>Every hero against every hero, both on the good line.</summary>
        public IReadOnlyList<PingRow> Fair { get; }

        /// <summary>The first one has the longer line.</summary>
        public IReadOnlyList<PingRow> Lines { get; }

        /// <summary>The first one has a lag switch.</summary>
        public IReadOnlyList<PingRow> Switches { get; }

        /// <summary>Each hero against himself on equal lines.</summary>
        public IReadOnlyList<BandRow> Bands { get; }

        /// <param name="duels">For each row.</param>
        /// <param name="seed">Of the first duel of each row. The next ones count up.</param>
        /// <param name="longerMs">Only these lines against the good one. Null for <see cref="LongerMs"/>.</param>
        /// <param name="tricks">Only these. Null for <see cref="LagSwitch.All"/>.</param>
        /// <param name="bandMs">Only these equal lines. Null for <see cref="BandMs"/>.</param>
        public static PingReport Play(int duels, ulong seed = 1, IReadOnlyList<int>? longerMs = null, IReadOnlyList<LagSwitch>? tricks = null, IReadOnlyList<int>? bandMs = null)
        {
            (longerMs, tricks, bandMs) = (longerMs ?? LongerMs, tricks ?? LagSwitch.All, bandMs ?? BandMs);
            if (duels < 2) throw new ArgumentOutOfRangeException(nameof(duels));
            var pairs = (from a in Roster.All from b in Roster.All select (A: a, B: b)).ToArray();
            PingSide Good(MatrixHero hero) => new PingSide(hero, GoodMs);

            var scenes = new List<(string Name, PingSide A, PingSide B)>();
            foreach (var (a, b) in pairs) scenes.Add(("equal lines", Good(a), Good(b)));
            foreach (int ms in longerMs) foreach (var (a, b) in pairs) scenes.Add(($"{ms} ms", new PingSide(a, ms), Good(b)));
            foreach (var trick in tricks) foreach (var (a, b) in pairs) scenes.Add((trick.Name, new PingSide(a, GoodMs, trick), Good(b)));
            foreach (int ms in bandMs) foreach (var hero in Roster.All) scenes.Add(($"{ms} ms", new PingSide(hero, ms), new PingSide(hero, ms)));

            _ = Relay.Content.MatchMaps.Crossroads; // before the threads start, or all of them wait for it
            var played = scenes.Select(_ => new PingDuel[duels]).ToArray();
            Parallel.For(0, scenes.Count * duels, i =>
            {
                var scene = scenes[i / duels];
                played[i / duels][i % duels] = PingDuel.Play(scene.A, scene.B, seed + (ulong)(i % duels));
            });

            var fair = pairs.Select((pair, i) => new PingRow(scenes[i].Name, pair.A.Id, pair.B.Id, played[i], null)).ToArray();
            PingRow Row(int i) => new PingRow(scenes[i].Name, scenes[i].A.Hero.Id, scenes[i].B.Hero.Id, played[i], fair[i % pairs.Length]);
            int lines = pairs.Length * longerMs.Count, switches = pairs.Length * tricks.Count, bands = pairs.Length + lines + switches;
            return new PingReport(fair, Enumerable.Range(pairs.Length, lines).Select(Row).ToArray(), Enumerable.Range(pairs.Length + lines, switches).Select(Row).ToArray(),
                Enumerable.Range(bands, scenes.Count - bands).Select(i => new BandRow(scenes[i].A.Hero.Id, scenes[i].A.RoundTripMs, played[i])).ToArray());
        }

        /// <summary>All pairs of heroes with the same line or switch together: they say more than each pair alone.</summary>
        public static IReadOnlyList<PingSum> Together(IEnumerable<PingRow> rows) => rows.GroupBy(r => r.Name).Select(g => new PingSum(g.Key, g.ToArray())).ToArray();
    }

    /// <summary>One line or switch with one pair of heroes. The gain is in points of a hundred, positive when it helps whoever has it.</summary>
    public sealed class PingRow
    {
        public PingRow(string name, string a, string b, IReadOnlyList<PingDuel> duels, PingRow? fair)
        {
            (Name, A, B, Duels) = (name, a, b, duels.Count);
            // A draw counts half for both.
            Wins = duels.Average(d => 50.0 + 50 * d.Winner);
            var hp = duels.Select(d => (d.A.HpLeftBp - d.B.HpLeftBp) / 100.0).ToArray();
            Hp = hp.Average();
            WinsSpread = duels.Sum(d => Math.Pow(50 + 50 * d.Winner - Wins, 2)) / (duels.Count - 1) / duels.Count;
            HpSpread = hp.Sum(h => (h - Hp) * (h - Hp)) / (duels.Count - 1) / duels.Count;
            if (fair == null) return;
            (Gain, HpGain) = (Wins - fair.Wins, Hp - fair.Hp);
            WinsSpread += fair.WinsSpread;
            HpSpread += fair.HpSpread;
        }

        public string Name { get; }
        public string A { get; }
        public string B { get; }
        public int Duels { get; }

        /// <summary>Of 100 duels, how many a wins.</summary>
        public double Wins { get; }

        /// <summary>What a has left at the end minus what b has left, in percent of full HP.</summary>
        public double Hp { get; }

        public double Gain { get; }
        public double HpGain { get; }

        // Squares of the standard errors.
        internal double WinsSpread { get; }
        internal double HpSpread { get; }

        /// <summary>19 times out of 20 the true gain is no further away than this.</summary>
        public double GainError => 1.96 * Math.Sqrt(WinsSpread);

        public double HpGainError => 1.96 * Math.Sqrt(HpSpread);

        public override string ToString() => string.Format(CultureInfo.InvariantCulture,
            "{0,-45} {1,-6} against {2,-6} wins {3,5:0.0}, gain {4,6:+0.0;-0.0;0.0} +-{5:0.0}, HP gain {6,6:+0.0;-0.0;0.0} +-{7:0.0}", Name, A, B, Wins, Gain, GainError, HpGain, HpGainError);
    }

    /// <summary>The average of all pairs.</summary>
    public sealed class PingSum
    {
        public PingSum(string name, IReadOnlyList<PingRow> rows)
        {
            Name = name;
            Gain = rows.Average(r => r.Gain);
            HpGain = rows.Average(r => r.HpGain);
            GainError = 1.96 * Math.Sqrt(rows.Sum(r => r.WinsSpread)) / rows.Count;
            HpGainError = 1.96 * Math.Sqrt(rows.Sum(r => r.HpSpread)) / rows.Count;
        }

        public string Name { get; }
        public double Gain { get; }
        public double GainError { get; }
        public double HpGain { get; }
        public double HpGainError { get; }

        public override string ToString() => string.Format(CultureInfo.InvariantCulture,
            "{0,-45} all pairs: gain {1,6:+0.0;-0.0;0.0} +-{2:0.0}, HP gain {3,6:+0.0;-0.0;0.0} +-{4:0.0}", Name, Gain, GainError, HpGain, HpGainError);
    }

    /// <summary>What one hero sees of his own mistakes in a mirror duel on equal lines, both players together.</summary>
    public sealed class BandRow
    {
        /// <summary>Half a metre. It stays what it is when the client learns to hide larger errors.</summary>
        public const int BigErrorMm = 500;

        internal BandRow(string hero, int roundTripMs, IReadOnlyList<PingDuel> duels)
        {
            (Hero, RoundTripMs) = (hero, roundTripMs);
            var players = duels.SelectMany(d => new[] { d.A, d.B }).ToArray();
            double minutes = 2.0 * duels.Sum(d => d.Ticks) / Simulation.TicksPerSecond / 60;
            var sizes = players.SelectMany(p => p.Corrections).Select(c => c.SizeMm).OrderBy(s => s).ToArray();
            Corrections = sizes.Length / minutes;
            BigErrors = sizes.Count(s => s >= BigErrorMm) / minutes;
            Most = sizes.Length == 0 ? 0 : sizes[Math.Min(sizes.Length - 1, sizes.Length * 95 / 100)];
            int guards = players.Sum(p => p.Guards);
            GuardPercent = guards == 0 ? 0 : 100.0 * players.Sum(p => p.Blocks) / guards;
        }

        public string Hero { get; }
        public int RoundTripMs { get; }

        /// <summary>For each player and minute.</summary>
        public double Corrections { get; }

        /// <summary>Those of <see cref="BigErrorMm"/> and more, for each player and minute, however they are then drawn.</summary>
        public double BigErrors { get; }

        /// <summary>95% of the corrections are no larger than this, in millimetres.</summary>
        public int Most { get; }

        /// <summary>How many of the guards blocked something.</summary>
        public double GuardPercent { get; }

        public override string ToString() => string.Format(CultureInfo.InvariantCulture,
            "{0,3} ms {1,-6} a minute: {2,4:0.0} corrections, 95% up to {3} mm, {4:0.00} of half a metre and more. Guards that block: {5:0}%", RoundTripMs, Hero, Corrections, Most, BigErrors, GuardPercent);
    }
}
#endif
