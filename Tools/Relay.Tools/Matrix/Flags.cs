using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Tools.Matrix
{
    /// <summary>What a player would complain about. The first nine are broken: they must never happen. The others are janky and need a verdict.</summary>
    public enum FlagKind
    {
        HitFromTheDead,
        HitOnTheDead,
        EffectWithoutCause,
        StuckInEachOther,
        SeatDecides,
        DashThrowsHim,
        ShovedWithoutAHit,
        CaughtInAWall,
        OrderEaten,

        BothLost,
        OneTickDecides,
        HitWithoutWarning,
        ShotFromTheGrave,
        StunNotFelt,
        SlowNotFelt,
        StunLeadsNowhere,
        BlockCostsMore,
        WalksOutOfIt,
    }

    /// <summary>One complaint about one meeting.</summary>
    /// <param name="Side">Who complains: 0 for the first, 1 for the second, -1 for both.</param>
    /// <param name="Amount">How bad. What it counts is in <see cref="Flags.Rule"/>.</param>
    /// <param name="Cause">What brought it about: a button like "braum E", or both like "braum E x kite R", or one of the reasons in <see cref="Causes"/>. Verdicts are given for it.</param>
    public sealed record Flag(FlagKind Kind, int Side, Scene Scene, int Offset, int Tick, int Amount, string Cause)
    {
        public bool IsBroken => Flags.IsBroken(Kind);
    }

    /// <summary>The written rules. They look only at what happened, never at who the heroes are.</summary>
    public static class Flags
    {
        /// <summary>
        /// 200 ms, about the fastest an average person answers to a simple picture, and 80 ms until his answer is there: 280 ms, so 9 ticks.
        /// </summary>
        public const int ReactionTicks = 9;

        /// <summary>200 ms. What is shorter, nobody feels.</summary>
        public const int FeltTicks = 6;

        /// <summary>100 ms. A hit that comes faster cannot show anything before it lands.</summary>
        public const int WarningTicks = 3;

        /// <summary>About one basic at level 1, against armor: 74 of Jinwoo or Braum against each other. A smaller difference is not worth a complaint.</summary>
        public const int SwingHp = 74;

        /// <summary>More than rounding.</summary>
        private const int StuckMm = 20, ShoveMm = 20;

        /// <summary>For these a small number is the bad one: so little was felt, so little warning was there.</summary>
        public static bool LessIsWorse(FlagKind kind) =>
            kind is FlagKind.HitWithoutWarning or FlagKind.StunNotFelt or FlagKind.SlowNotFelt or FlagKind.StunLeadsNowhere;

        /// <summary>Whether the first one is worse than the second.</summary>
        public static bool IsWorse(FlagKind kind, int amount, int than) => LessIsWorse(kind) ? amount < than : amount > than;

        public static bool IsBroken(FlagKind kind) => kind <= FlagKind.OrderEaten;

        /// <summary>Each rule as a player would say it, and what its number counts.</summary>
        public static (string Rule, string Unit) Rule(FlagKind kind) => kind switch
        {
            FlagKind.HitFromTheDead => ("A blow of someone who was already dead before this tick.", "damage"),
            FlagKind.HitOnTheDead => ("Something still happens to someone who is dead.", ""),
            FlagKind.EffectWithoutCause => ("I am hurt, stunned or stopped, or my own move is gone, and nothing on the screen explains it. Or one blow hits twice.", ""),
            FlagKind.StuckInEachOther => ("We stand in each other and do not come apart.", "mm"),
            FlagKind.SeatDecides => ("The same press at the same time has another result only because I sit in the other seat.", ""),
            FlagKind.BothLost => ("We both pressed, both would have worked alone, and together neither did anything.", ""),
            FlagKind.OneTickDecides => ("Exactly one tick (33 ms) gives another result than the tick before and the tick after, and at least one basic of damage or a stun hangs on it.", "damage"),
            FlagKind.HitWithoutWarning => ("I am hit less than 100 ms after the press, so there was nothing to see.", "ticks of warning"),
            FlagKind.ShotFromTheGrave => ("The shot of a dead hero still hits me.", "ticks after the death"),
            FlagKind.StunNotFelt => ("I stunned him, but he was busy anyway and lost less than 200 ms.", "ticks lost"),
            FlagKind.SlowNotFelt => ("I slowed him, but he could not have walked faster anyway and lost less than 200 ms.", "ticks slowed"),
            FlagKind.StunLeadsNowhere => ("I stunned him, but before I am free and my fastest other hit lands, he can act again.", "ticks ahead of him"),
            FlagKind.DashThrowsHim => ("His dash ends where I stand, and I am the one who is moved.", "mm"),
            FlagKind.ShovedWithoutAHit => ("I stood still, no hit touched me, and his dash or slide moved me. What moves me after a hit is not counted.", "mm"),
            FlagKind.BlockCostsMore => ("I blocked, and while I am still held he hits me for more than I blocked.", "damage taken"),
            FlagKind.WalksOutOfIt => ("I caught him in reach and attacked, and he got away only by walking on. For the basic: an aimed button may be walked out of, a target may not.", "mm too far"),
            FlagKind.CaughtInAWall => ("I stand in a wall, or I want to walk around it and stay where I am.", "ticks"),
            FlagKind.OrderEaten => ("I pressed at most 4 ticks too early, and the press is lost instead of kept.", "ticks too early"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        /// <summary>Everything that one meeting shows by itself.</summary>
        /// <param name="aloneA">The same with only the first one pressing.</param>
        /// <param name="aloneB">The same with only the second one pressing.</param>
        public static List<Flag> Of(Exchange e, Exchange aloneA, Exchange aloneB, int offset)
        {
            var found = new List<Flag>();
            // The cause is the button of one side. Without one, both.
            void Add(FlagKind kind, int side, int tick, int amount = 0, int cause = -1) =>
                found.Add(new Flag(kind, side, e.Scene, offset, tick, amount, Causes.ButtonOf(e, cause)));
            foreach (var (side, tick) in Causes.Missing(e)) Add(FlagKind.EffectWithoutCause, side, tick);

            foreach (var m in e.Moments)
            {
                int foe = 1 - m.By;
                bool isHit = m.Kind is SimEventKind.Damage or SimEventKind.Blocked or SimEventKind.ShieldDamaged or SimEventKind.StatusApplied or SimEventKind.Executed;
                if (isHit)
                {
                    int deadAt = e.DeathOf(m.By), start = StartOf(e, m.CastId);
                    if (deadAt < m.Tick)
                    {
                        bool isShot = e.Press(m.By)?.IsShot(e.Def(m.By)) == true;
                        if (m.Kind != SimEventKind.StatusApplied) Add(isShot ? FlagKind.ShotFromTheGrave : FlagKind.HitFromTheDead, foe, m.Tick, isShot ? m.Tick - deadAt : m.Amount, m.By);
                    }
                    if (e.DeathOf(foe) < m.Tick || e.DeathOf(foe) == m.Tick && m.Kind == SimEventKind.StatusApplied) Add(FlagKind.HitOnTheDead, foe, m.Tick, cause: m.By);
                    if (start >= 0 && m.Tick - start < WarningTicks && m.Kind is SimEventKind.Damage or SimEventKind.Blocked) Add(FlagKind.HitWithoutWarning, foe, m.Tick, m.Tick - start, m.By);
                }

                if (m.Kind == SimEventKind.StatusApplied && m.Amount == (int)StatusKind.Stun) ForStun(e, m, Add);
                if (m.Kind == SimEventKind.StatusApplied && m.Amount == (int)StatusKind.Slow) ForSlow(e, m, Add);
                if (m.Kind == SimEventKind.Blocked) ForBlock(e, m, Add);
            }

            if (e.OverlapMm > StuckMm) Add(FlagKind.StuckInEachOther, -1, e.Frames[0].Count - 1, e.OverlapMm);
            if (HasLostAll(e, aloneA, 0) && HasLostAll(e, aloneB, 1)) Add(FlagKind.BothLost, -1, Math.Max(e.PressTicks[0], e.PressTicks[1]));
            for (int side = 0; side < 2; side++)
            {
                if (e.ThrownMm[side] > ShoveMm && e.Damage(side) == 0) Add(FlagKind.DashThrowsHim, 1 - side, e.PressTicks[side], e.ThrownMm[side], side);
                if (e.ShovedMm[side] > ShoveMm) Add(FlagKind.ShovedWithoutAHit, side, e.PressTicks[1 - side], e.ShovedMm[side], 1 - side);
            }
            for (int side = 0; side < 2; side++)
                if (e.CaughtTicks[side] > 0) Add(FlagKind.CaughtInAWall, side, e.PressTicks[side], e.CaughtTicks[side], -1);
            if (offset == 0) // once for each scene: when the other one presses has nothing to do with it
            {
                if (WalkedOutOf(aloneA, 0) is Flag first) found.Add(first);
                if (WalkedOutOf(aloneB, 1) is Flag second) found.Add(second);
            }
            foreach (var refusal in e.Refusals)
            {
                int free = refusal.Tick == 0 ? 0 : e.Frames[refusal.Side][refusal.Tick - 1].FreeAt;
                if (free > refusal.Tick && free - refusal.Tick <= CastingStage.BufferTicks) Add(FlagKind.OrderEaten, refusal.Side, refusal.Tick, free - refusal.Tick, refusal.Side);
            }
            return found;
        }

        /// <summary>
        /// Ticks in which only one of the neighbours' results is possible: the result on this tick is another one than right before and right
        /// after it, and what hangs on it is worth a complaint.
        /// </summary>
        /// <param name="row">One scene, by rising offset without gaps.</param>
        /// <param name="replay">Plays the same two buttons in another scene, at this offset.</param>
        public static List<Flag> OneTick(IReadOnlyList<Exchange> row, int firstOffset, Func<Scene, int, Exchange> replay)
        {
            var found = new List<Flag>();
            for (int i = 1; i + 1 < row.Count; i++)
            {
                Exchange before = row[i - 1], here = row[i], after = row[i + 1];
                if (here.Scene.Health == Health.LastBlow) continue; // who is dead first is always a matter of one tick
                long result = Result(here);
                if (result == Result(before) || result == Result(after)) continue;
                int swing = Math.Min(Math.Abs(Lead(here) - Lead(before)), Math.Abs(Lead(here) - Lead(after)));
                bool isStun = Stuns(here) != Stuns(before) && Stuns(here) != Stuns(after);
                if (swing < SwingHp && !isStun) continue;
                int offset = firstOffset + i;
                found.Add(new Flag(FlagKind.OneTickDecides, -1, here.Scene, offset, Math.Max(here.PressTicks[0], here.PressTicks[1]), swing, Causes.OfOneTick(here, swing, s => replay(s, offset))));
            }
            return found;

            static int Lead(Exchange e) => e.Damage(0) - e.Damage(1);
            static int Stuns(Exchange e) => Stun(e, 0) + 16 * Stun(e, 1);
            static int Stun(Exchange e, int by) => e.Moments.Count(m => m.By == by && m.Kind == SimEventKind.StatusApplied && m.Amount == (int)StatusKind.Stun);
        }

        /// <summary>What a player would call the result: who hit and blocked how often, who was stopped, who died.</summary>
        public static long Result(Exchange e)
        {
            long result = 0;
            for (int side = 0; side < 2; side++)
                foreach (int part in new[] { e.Count(side, SimEventKind.Damage), e.Count(side, SimEventKind.Blocked), e.WasStopped(side) ? 1 : 0, e.DeathOf(side) < Exchange.Never ? 1 : 0 })
                    result = result * 16 + part;
            return result;
        }

        /// <summary>The tick on which this cast or windup began. Below zero when it never did.</summary>
        private static int StartOf(Exchange e, int castId)
        {
            foreach (var m in e.Moments)
                if (m.CastId == castId && m.Kind is SimEventKind.CastStarted or SimEventKind.AttackStarted) return m.Tick;
            return -1;
        }

        /// <summary>It worked alone, was pressed here too, and did nothing.</summary>
        private static bool HasLostAll(Exchange e, Exchange alone, int side) =>
            e.Started(side) && alone.Count(side, SimEventKind.Damage) > 0 && e.Count(side, SimEventKind.Damage) + e.Count(side, SimEventKind.Blocked) == 0;

        /// <summary>His basic on someone who was in reach on the tick of the press, only walks away and presses nothing. Null when it lands.</summary>
        /// <param name="alone">The meeting with only his press in it, on tick 0.</param>
        private static Flag? WalkedOutOf(Exchange alone, int side)
        {
            Scene scene = alone.Scene;
            int reach = alone.Def(side).Basic.RangeMm;
            if (alone.Press(side) is not Press { Slot: null } || (side == 0 ? scene.OtherWalk : scene.Walk) != Walk.Away || scene.DistanceMm > reach) return null;
            if (alone.Count(side, SimEventKind.Damage) > 0) return null;
            foreach (var m in alone.Moments)
                if (m.By == side && m.Kind == SimEventKind.Miss)
                {
                    long apart = (alone.Frames[1 - side][m.Tick].Place - alone.Frames[side][m.Tick].Place).LengthSquared;
                    return new Flag(FlagKind.WalksOutOfIt, side, scene, 0, m.Tick, (int)Math.Sqrt(apart) - reach, Causes.ButtonOf(alone, side));
                }
            // It never even came to a blow. That is another matter than a blow that lands too short, so no verdict about those speaks for it.
            return new Flag(FlagKind.WalksOutOfIt, side, scene, 0, 0, Math.Max(0, (int)(alone.LastPlace(0) - alone.LastPlace(1)).Length - reach), $"{Causes.ButtonOf(alone, side)} never strikes");
        }

        /// <summary>
        /// A stun or a slow is to blame itself when any quick button of 200 ms already leaves too little of it to be felt. Otherwise the victim's own button
        /// is: that one holds him for unusually long.
        /// </summary>
        private static int WhoMadeItShort(Moment m, int endTick) => endTick - (m.Tick + 1) < 2 * FeltTicks ? m.By : 1 - m.By;

        private static void ForStun(Exchange e, Moment m, Action<FlagKind, int, int, int, int> add)
        {
            Frame victim = e.Frames[1 - m.By][m.Tick], self = e.Frames[m.By][m.Tick];
            if (victim.Hp == 0) return;
            int lost = victim.StunEnd - Math.Max(m.Tick + 1, victim.FreeWithoutStun);
            if (lost < FeltTicks) add(FlagKind.StunNotFelt, m.By, m.Tick, Math.Max(0, lost), WhoMadeItShort(m, victim.StunEnd));
            if (self.Hp == 0) return;

            // Two who stun each other: this rule is about his own recovery, not about the stun he got himself.
            self.FreeAt = self.FreeWithoutStun;
            // A press on the tick on which he is free again comes before every hit of that tick.
            int ahead = victim.FreeAt - self.FreeAt;
            if (!FollowUps(e, m.By, self, victim.FreeAt).Any()) add(FlagKind.StunLeadsNowhere, m.By, m.Tick, ahead, m.By);
        }

        private static void ForSlow(Exchange e, Moment m, Action<FlagKind, int, int, int, int> add)
        {
            Frame victim = e.Frames[1 - m.By][m.Tick];
            if (victim.Hp == 0) return;
            int from = Math.Max(m.Tick + 1, victim.IsSlowHidden ? victim.FreeWithoutStun : victim.WalksAt);
            // A field slows for as long as he stays in it, and tells of it only once.
            int end = victim.SlowEnd;
            while (end - 1 < e.Frames[1 - m.By].Count && e.Frames[1 - m.By][end - 1].SlowEnd > end) end = e.Frames[1 - m.By][end - 1].SlowEnd;
            if (end - from < FeltTicks) add(FlagKind.SlowNotFelt, m.By, m.Tick, Math.Max(0, end - from), WhoMadeItShort(m, end));
        }

        private static void ForBlock(Exchange e, Moment m, Action<FlagKind, int, int, int, int> add)
        {
            int blocker = 1 - m.By;
            Frame self = e.Frames[blocker][m.Tick], foe = e.Frames[m.By][m.Tick];
            if (self.Hp == 0 || foe.Hp == 0) return;
            int worst = FollowUps(e, m.By, foe, self.FreeAt)
                .Select(f => f.Hits.Sum(h => h.Damage)).DefaultIfEmpty().Max();
            if (worst > m.Amount) add(FlagKind.BlockCostsMore, blocker, m.Tick, worst, blocker);
        }

        /// <summary>
        /// For each other button of this one the hits that land before the foe can act again, when he presses it as soon as he is free. Reach
        /// is not looked at.
        /// </summary>
        public static IEnumerable<(Press Press, List<(int Tick, int Damage)> Hits)> FollowUps(Exchange e, int side, Frame self, int foeFreeAt)
        {
            foreach (Press press in Matrix.Press.Of(e.Def(side)))
            {
                if (press.Slot != null && press.Slot == e.Press(side)?.Slot) continue; // on cooldown
                int start = press.Slot == null ? Math.Max(self.FreeAt, self.BasicAt) : self.FreeAt;
                var hits = press.Hits(e.Def(side)).Select(h => (Tick: start + h.Tick, h.Damage)).Where(h => h.Tick < foeFreeAt).ToList();
                if (hits.Count > 0) yield return (press, hits);
            }
        }
    }
}
