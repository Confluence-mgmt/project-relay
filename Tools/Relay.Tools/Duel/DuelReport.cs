#if DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Relay.Client;
using Relay.DevNet;
using Relay.Server;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// How it feels to play from far away (SPEC sections 21 and 27): the same bot duels with three delays, in this process and
    /// with a pretend clock, so the numbers are the same every time.
    /// </summary>
    public static class DuelReport
    {
        /// <summary>There and back, in milliseconds.</summary>
        public static readonly IReadOnlyList<int> RoundTrips = new[] { 30, 80, 140 };

        private const int LossPerThousand = 20, JitterMs = 5;
        private const int FrameMs = 5;
        private const int MostTicks = 120 * Simulation.TicksPerSecond;
        private const ulong MatchId = 1;

        /// <param name="duels">For each delay. With more of them the numbers say more.</param>
        /// <param name="seed">Of the first duel. The next ones count up.</param>
        /// <param name="isPractice">With Dragon Kick from the start.</param>
        public static IReadOnlyList<DelayResult> Play(int duels, ulong seed, bool isPractice) =>
            RoundTrips.Select(delay => Play(delay, duels, seed, isPractice)).ToArray();

        public static void Print(TextWriter output, IReadOnlyList<DelayResult> results)
        {
            foreach (var result in results) output.WriteLine(result);
        }

        private static DelayResult Play(int roundTripMs, int duels, ulong seed, bool isPractice)
        {
            var result = new DelayResult(roundTripMs, duels);
            var link = new LinkConditions(roundTripMs / 2, JitterMs, LossPerThousand);
            for (int i = 0; i < duels; i++) Play(result, link, seed + (ulong)i, isPractice);
            return result;
        }

        private static void Play(DelayResult result, LinkConditions link, ulong seed, bool isPractice)
        {
            var settings = new MatchSettings { MatchId = MatchId, Seed = seed, PracticeKit = isPractice, TickLimit = MostTicks };
            var host = new MatchHost(settings);
            var rules = new OwnHeroRules(settings.Heroes, settings.Map?.Map);
            var players = new List<DuelPlayer>();
            foreach (int seat in new[] { 0, 3 })
            {
                var (near, far) = MemoryChannel.CreatePair(link, seed * 100 + (ulong)seat);
                host.Add(far);
                var player = new DuelPlayer(new MatchClient(near, MatchId, seat, rules), seed);
                player.Client.Own!.Corrected += result.Add;
                players.Add(player);
            }
            // Twice as long as the longest match is enough for the start and the end.
            for (long now = 0; host.State != HostState.Done && now < 2_000L * MostTicks / Simulation.TicksPerSecond; now += FrameMs)
            {
                foreach (var player in players) player.Update(now);
                host.Advance(now);
            }
            if (host.State != HostState.Done || host.Result!.Outcome == Protocol.MatchOutcome.Void) throw new InvalidOperationException($"The duel with seed {seed} and {result.RoundTripMs} ms did not end well.");
            result.Add(host, players.Select(p => p.Client.Seat));
        }
    }

    /// <summary>What was measured with one delay, over all duels and both players.</summary>
    public sealed class DelayResult
    {
        private readonly List<OwnCorrection> _corrections = new List<OwnCorrection>();
        private int _playerTicks;

        internal DelayResult(int roundTripMs, int duels) => (RoundTripMs, Duels) = (roundTripMs, duels);

        public int RoundTripMs { get; }
        public int Duels { get; }

        /// <summary>How often a guard was opened, and how often it blocked something. The server's own count.</summary>
        public int Guards { get; private set; }

        public int Blocks { get; private set; }

        public int GuardPercent => Guards == 0 ? 0 : 100 * Blocks / Guards;
        public int Corrections => _corrections.Count;
        public int Snaps => _corrections.Count(c => c.IsSnap);

        /// <summary>From here on one is seen. More than any player walks in a tenth of a second is 560 mm, half of it is 280.</summary>
        public const int LargeMm = 300;

        /// <summary>How many were so large. It is counted by time and not as a share: a rule that adds many tiny ones must not look like a better one, nor the other way round.</summary>
        public int Large => _corrections.Count(c => c.SizeMm >= LargeMm);

        public int PlayerSeconds => _playerTicks / Simulation.TicksPerSecond;

        /// <summary>So many percent of the corrections are no larger than this, in millimetres. 0 when there were none.</summary>
        public int SizeOf(int percent)
        {
            var sizes = _corrections.Select(c => c.SizeMm).OrderBy(s => s).ToArray();
            return sizes.Length == 0 ? 0 : sizes[Math.Min(sizes.Length - 1, sizes.Length * percent / 100)];
        }

        internal void Add(OwnCorrection correction) => _corrections.Add(correction);

        internal void Add(MatchHost host, IEnumerable<int> seats)
        {
            foreach (int seat in seats)
            {
                Guards += host.Tally.Casts(seat, AbilitySlot.W);
                Blocks += host.Tally.PaidGuards(seat);
                _playerTicks += host.World.Tick;
            }
        }

        public override string ToString() => string.Format(CultureInfo.InvariantCulture,
            "{0,3} ms: guards {1} of {2} ({3}%), corrections {4} in {5} s, half up to {6} mm, 95% up to {7} mm, largest {8} mm, snaps {9}, large {10}",
            RoundTripMs, Blocks, Guards, GuardPercent, Corrections, PlayerSeconds, SizeOf(50), SizeOf(95), SizeOf(100), Snaps, Large);
    }
}
#endif
