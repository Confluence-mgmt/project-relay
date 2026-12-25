using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Tools.Matrix
{
    /// <summary>
    /// Whether everything in a meeting has a cause that can be seen. Each hit belongs to one press by its cast id, and the numbers of that
    /// button say on which ticks it may hit and how often. So a press that is long over explains nothing.
    /// </summary>
    public static class Causes
    {
        /// <summary>
        /// Reasons for <see cref="FlagKind.OneTickDecides"/> that are the same for all buttons. Edge: one of them walks or aims beside, and a
        /// few millimetres or degrees more change the result. Together: both fall on the very same tick, or stun each other on it for the same time and about the same damage.
        /// </summary>
        public const string Edge = "edge", Together = "together";

        /// <summary>With more single ticks than this at an edge, a pair is a case of its own.</summary>
        public const int MostEdges = 3;

        /// <summary>The button of one side, or both when the side is below zero or pressed nothing.</summary>
        public static string ButtonOf(Exchange e, int side) =>
            side >= 0 && e.Press(side) is Press press ? $"{e.Id(side)} {press.Name}" : $"{e.Id(0)} {e.Press(0)?.Name} x {e.Id(1)} {e.Press(1)?.Name}";

        /// <summary>An edge is one only when so little changes the result: a hand's width, or the least that a cursor moves.</summary>
        public const int NudgeMm = 50, NudgeDegrees = 2;

        /// <summary>The cause of a single tick.</summary>
        /// <param name="swing">The damage that hangs on it.</param>
        /// <param name="replay">Plays the same meeting, at the same offset, in another scene.</param>
        public static string OfOneTick(Exchange here, int swing, Func<Scene, Exchange> replay)
        {
            string own = ButtonOf(here, -1);
            if (here.DeathOf(0) == here.DeathOf(1) && here.DeathOf(0) < Exchange.Never) return Together;
            var stuns = StunsOf(here, 0);
            var back = StunsOf(here, 1);
            // The same tick is not enough: it has to cost both the same.
            if (stuns.Count > 0 && back.Count > 0 && stuns[0].Tick == back[0].Tick)
                return stuns.SequenceEqual(back) && Math.Abs(here.Damage(0) - here.Damage(1)) < Flags.SwingHp ? Together : own;
            // More than one whole button is no graze any more.
            return swing <= Math.Max(All(here, 0), All(here, 1)) && Nudged(here.Scene).Any(s => Flags.Result(replay(s)) != Flags.Result(here)) ? Edge : own;

            static int All(Exchange e, int side) => e.Press(side) is Press press ? (press with { Away = false }).Hits(e.Def(side)).Sum(h => h.Damage) : 0;
            static List<(int Tick, int End)> StunsOf(Exchange e, int by) =>
                e.Moments.Where(m => m.By == by && m.Kind == SimEventKind.StatusApplied && m.Amount == (int)StatusKind.Stun).Select(m => (m.Tick, e.Frames[1 - by][m.Tick].StunEnd)).ToList();
        }

        /// <summary>The scenes right beside this one. None when both stand and aim well: nothing is at an edge there by accident.</summary>
        private static IEnumerable<Scene> Nudged(Scene s)
        {
            if (s.AimOff == 0 && s.OtherAimOff == 0 && s.Walk == Walk.Stands && s.OtherWalk == Walk.Stands) yield break;
            foreach (int way in new[] { -1, 1 })
            {
                yield return s with { DistanceMm = s.DistanceMm + way * NudgeMm };
                if (s.AimOff != 0) yield return s with { AimOff = s.AimOff + way * NudgeDegrees };
                if (s.OtherAimOff != 0) yield return s with { OtherAimOff = s.OtherAimOff + way * NudgeDegrees };
            }
        }

        /// <summary>A pair that is full of edges is no matter of a few millimetres any more.</summary>
        public static void OwnUpToTooMany(PairResult pair)
        {
            if (pair.Flags.Count(IsEdge) <= MostEdges) return;
            for (int i = 0; i < pair.Flags.Count; i++)
                if (IsEdge(pair.Flags[i])) pair.Flags[i] = pair.Flags[i] with { Cause = pair.Name };

            static bool IsEdge(Flag f) => f.Kind == FlagKind.OneTickDecides && f.Cause == Edge;
        }

        private static bool IsHit(SimEventKind kind) => kind is SimEventKind.Damage or SimEventKind.Blocked or SimEventKind.ShieldDamaged;

        /// <summary>Who has a question, and on which tick.</summary>
        public static IEnumerable<(int Side, int Tick)> Missing(Exchange e)
        {
            foreach (var cast in e.Moments.Where(m => IsHit(m.Kind) || m.Kind is SimEventKind.StatusApplied or SimEventKind.Executed).GroupBy(m => (m.CastId, m.By)))
                foreach (int tick in HitsWithoutCause(e, cast.Key.By, cast.Key.CastId, cast.ToList()))
                    yield return (1 - cast.Key.By, tick);

            foreach (var m in e.Moments)
            {
                bool isStunned = m.Tick > 0 && e.Frames[m.By][m.Tick - 1].StunEnd > m.Tick;
                if (m.Kind == SimEventKind.CastCancelled && !isStunned) yield return (m.By, m.Tick);
                if (m.Kind == SimEventKind.AttackCancelled && !isStunned && e.DeathOf(1 - m.By) >= m.Tick && !Did(e, m.By, m.Tick, SimEventKind.CastStarted))
                    yield return (m.By, m.Tick);
            }
            for (int side = 0; side < 2; side++)
                foreach (int tick in Vanished(e, side)) yield return (side, tick);
        }

        /// <summary>The marked one is hit with the last step.</summary>
        private static bool IsLeapOver(AbilityDef ability, int since) => ability.Leap.HasValue && ability.Dash is DashDef dash && since == dash.FirstTick + dash.Ticks - 1;

        private static bool Did(Exchange e, int side, int tick, SimEventKind kind, int castId = 0) =>
            e.Moments.Any(m => m.By == side && m.Tick == tick && m.Kind == kind && (castId == 0 || m.CastId == castId));

        private static IEnumerable<int> HitsWithoutCause(Exchange e, int by, int castId, List<Moment> hits)
        {
            Moment? started = null;
            int stoppedAt = Exchange.Never;
            foreach (var m in e.Moments)
            {
                if (m.CastId != castId || m.By != by) continue;
                if (m.Kind is SimEventKind.CastStarted or SimEventKind.AttackStarted) started ??= m;
                if (m.Kind is SimEventKind.CastCancelled or SimEventKind.AttackCancelled) stoppedAt = Math.Min(stoppedAt, m.Tick);
            }
            if (!(started is Moment start))
            {
                foreach (var tick in hits.GroupBy(h => h.Tick)) yield return tick.Key;
                yield break;
            }

            HeroDef hero = e.Def(by);
            AbilityDef? ability = start.Kind == SimEventKind.CastStarted ? hero.Ability((AbilitySlot)start.Amount) : null;
            int most = ability == null ? 1 : (ability.Strikes?.Count ?? 0) + (ability.Finisher?.Count ?? 0) + (ability.Dash?.Hit != null ? 1 : 0) + (ability.Shot.HasValue ? 1 : 0) + (ability.Wall?.Damage > 0 ? 1 : 0) + (ability.Leap.HasValue ? 1 : 0) + (ability.Echo.HasValue ? 1 : 0) + (ability.Area?.Count ?? 0) + (ability.Resonance?.Pulses ?? 0);
            int landed = 0;
            foreach (var tick in hits.GroupBy(h => h.Tick).OrderBy(g => g.Key))
            {
                bool isOnce = tick.GroupBy(h => h.Kind == SimEventKind.StatusApplied ? 100 + h.Amount : (int)h.Kind).All(g => g.Count() == 1)
                    && !(tick.Any(h => h.Kind == SimEventKind.Blocked) && tick.Count() > 1);
                bool isBlow = tick.Any(h => IsHit(h.Kind)) || ability?.Area?.Damage == 0; // a status or a finishing blow comes with one, never alone, but for a field that only slows
                int since = tick.Key - start.Tick;
                bool flies = ability == null ? hero.Basic.ProjectileSpeedMmPerSec > 0 : ability.Shot.HasValue && since >= ability.Shot.Value.ReleaseTick;
                bool mayLand = ability == null
                    ? flies ? since >= hero.Basic.WindupTicks && since <= hero.Basic.WindupTicks + FollowingShot.LifeTicks : since == hero.Basic.WindupTicks
                    : ability.Strikes?.LandsOn(since) == true || ability.Finisher?.LandsOn(since) == true || (ability.Dash?.Hit != null && ability.Dash.Value.MovesOn(since))
                        || ability.Wall?.RiseTick == since || IsLeapOver(ability, since) || ability.Echo?.LandTick == since || ability.Area?.WorksOn(since) == true || Beats(ability, since) || (flies && since <= e.Press(by)!.LengthTicks(hero));
                bool wasStopped = tick.Key >= stoppedAt && !(flies && stoppedAt - start.Tick > (ability?.Shot?.ReleaseTick ?? hero.Basic.WindupTicks));
                if (!isOnce || !isBlow || !mayLand || wasStopped || ++landed > most) yield return tick.Key;
            }
        }

        private static bool Beats(AbilityDef ability, int since) =>
            ability.Resonance is ResonanceDef field && since > field.StartTick && since <= field.StartTick + field.EveryTicks * field.Pulses && (since - field.StartTick) % field.EveryTicks == 0;

        /// <summary>Ticks on which a cast or a windup of this side is gone before its time, or should have struck and did not, and no event says why.</summary>
        private static IEnumerable<int> Vanished(Exchange e, int side)
        {
            HeroDef hero = e.Def(side);
            for (int tick = 0; tick + 1 < e.Frames[side].Count; tick++)
            {
                Frame now = e.Frames[side][tick], next = e.Frames[side][tick + 1];
                if (next.Hp == 0) yield break;
                if (now.CastId != 0 && next.CastId != now.CastId && tick + 1 < now.CastEnd && !Did(e, side, tick + 1, SimEventKind.CastCancelled, now.CastId)) yield return tick + 1;
                if (now.WindupId != 0 && next.WindupId != now.WindupId && !Did(e, side, tick + 1, SimEventKind.AttackCancelled, now.WindupId) && !IsOut(now.WindupId, tick + 1)) yield return tick + 1;
            }

            // Every strike and shot of a cast that still ran on its tick has told of itself, whether it hit or not.
            foreach (var start in e.Moments.Where(m => m.By == side && m.Kind == SimEventKind.CastStarted))
            {
                AbilityDef ability = hero.Ability((AbilitySlot)start.Amount)!;
                for (int since = 0; since < ability.ControlTick && start.Tick + since < e.Frames[side].Count; since++)
                {
                    bool isDue = ability.Strikes?.LandsOn(since) == true || ability.Finisher?.LandsOn(since) == true || ability.Shot?.ReleaseTick == since || ability.Wall?.RiseTick == since
                        || IsLeapOver(ability, since) || ability.Echo?.LandTick == since || ability.Area?.ReleaseTick == since || ability.Beacon?.RiseTick == since || ability.Resonance?.StartTick == since;
                    if (!isDue || e.Frames[side][start.Tick + since].CastId != start.CastId) continue;
                    if (!Did(e, side, start.Tick + since, SimEventKind.CastReleased, start.CastId)) yield return start.Tick + since;
                }
            }

            // A blow hits, is blocked or misses. A shot is on its way. Whoever fell a moment before cannot be hit any more.
            bool IsOut(int castId, int tick) => hero.Basic.ProjectileSpeedMmPerSec > 0 || e.DeathOf(1 - side) <= tick
                || e.Moments.Any(m => m.CastId == castId && m.Tick == tick && (IsHit(m.Kind) || m.Kind == SimEventKind.Miss));
        }
    }
}
