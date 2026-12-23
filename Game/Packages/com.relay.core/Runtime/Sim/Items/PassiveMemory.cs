using System;

namespace Relay.Sim
{
    /// <summary>
    /// What the passives of items must remember on one hero: his stacks and waits, and what others' items did to him. Only
    /// <see cref="PassiveRules"/> writes it.
    /// <para>It belongs to the hero and not to an item. So an item that is sold and bought again is not fresh, and the time of the last hits is
    /// right on the first tick with a new item.</para>
    /// </summary>
    public sealed class PassiveMemory
    {
        // Long before any match, but far enough from the smallest int to subtract it. A whole second, so that those who have not fought yet
        // heal on whole seconds.
        private const int LongAgo = -30_000_000 * Simulation.TicksPerSecond;

        private int[] _hitAt = new int[WorldState.SeatCount];

        public PassiveMemory()
        {
            for (int i = 0; i < _hitAt.Length; i++) _hitAt[i] = LongAgo;
            Block = HealingCut = Moment.Never;
        }

        internal Stacks Grudge;
        internal Stacks Storm;

        /// <summary>The blocks that arm the answer, and the last tick on which it was given.</summary>
        internal Moment Block;
        internal int AnsweredTick = LongAgo;

        internal int UnfallenReadyTick;

        /// <summary>The last time that he hit a hero, was hit by one, or lost health to anything at all.</summary>
        internal int LastFightTick = LongAgo;

        /// <summary>The last hero's ability that hit him.</summary>
        internal int LastAbilityTick = LongAgo;

        /// <summary>When Hush last began, and the ability that it weakens since then: all of its hits.</summary>
        internal int HushTick = LongAgo, HushCastId;

        internal Moment HealingCut;
        internal Burn Cinders;

        /// <summary>How many stacks of Grudge he has, for the number above his stat sheet.</summary>
        public int GrudgeStacks(int now) => Grudge.CountAt(now);

        public int StormStacks(int now) => Storm.CountAt(now);

        /// <summary>
        /// His physical hit on a hero is the answer to a block, from the tick after the block on. On the tick on which he gives it he still has it:
        /// <see cref="PassiveRules.MayAnswer"/> says which of his hits it is.
        /// </summary>
        public bool HasAnswer(int now)
        {
            int blocked = Block.Before(now);
            bool isGiven = AnsweredTick > blocked && AnsweredTick < now;
            return !isGiven && now - blocked < ItemTable.AnswerTicks;
        }

        /// <summary>
        /// Whatever heals him now does it under a healing cut. It begins on the tick after the hit, or two who hit each other on the same tick would
        /// heal differently, by who comes first.
        /// </summary>
        public bool IsHealingCut(int now) => now - HealingCut.Before(now) < ItemTable.HealingCutTicks;

        public bool IsBurning(int now) => Cinders.IsAt(now);

        /// <summary>The hero he hits as if from an ambush: he has not hit him for a while, or never.</summary>
        internal bool IsNewPrey(int heroId, int now) => now - _hitAt[heroId - EntityIds.FirstHero] >= ItemTable.AmbushAfterTicks;

        internal void NoteHitOn(int heroId, int now) => _hitAt[heroId - EntityIds.FirstHero] = now;

        internal void CutHealing(int now) => HealingCut = HealingCut.At(now);

        /// <summary>He died. What was on him is gone, and what waits goes on waiting.</summary>
        public void Fall()
        {
            Grudge = default;
            Storm = default;
            Block = HealingCut = Moment.Never;
            Cinders = default;
        }

        public PassiveMemory Clone()
        {
            var clone = (PassiveMemory)MemberwiseClone();
            clone._hitAt = (int[])_hitAt.Clone();
            return clone;
        }

        public void WriteTo(StateHasher hasher)
        {
            hasher.AddLength(_hitAt.Length);
            foreach (int tick in _hitAt) hasher.Add(tick);
            Grudge.WriteTo(hasher);
            Storm.WriteTo(hasher);
            Block.WriteTo(hasher);
            hasher.Add(AnsweredTick);
            hasher.Add(UnfallenReadyTick);
            hasher.Add(LastFightTick);
            hasher.Add(LastAbilityTick);
            hasher.Add(HushTick);
            hasher.Add(HushCastId);
            HealingCut.WriteTo(hasher);
            Cinders.WriteTo(hasher);
        }

        /// <summary>
        /// When something last happened, and when it did before that tick. So whoever asks during a tick gets the same answer whether it has already
        /// happened again on it or not. It never changes itself.
        /// </summary>
        internal readonly struct Moment
        {
            private readonly int _last, _earlier;

            private Moment(int last, int earlier) => (_last, _earlier) = (last, earlier);

            public static Moment Never => new Moment(LongAgo, LongAgo);

            public Moment At(int now) => now == _last ? this : new Moment(now, _last);

            /// <summary>The last time before this tick.</summary>
            public int Before(int now) => _last < now ? _last : _earlier;

            public void WriteTo(StateHasher hasher)
            {
                hasher.Add(_last);
                hasher.Add(_earlier);
            }
        }

        /// <summary>Hits that add up for a while. Each one starts the time anew, and at the end all of them go.</summary>
        internal struct Stacks
        {
            private int _count, _endTick;

            public readonly int CountAt(int now) => now < _endTick ? _count : 0;

            public void Add(int now, int most, int ticks)
            {
                _count = Math.Min(most, CountAt(now) + 1);
                _endTick = now + ticks;
            }

            public readonly void WriteTo(StateHasher hasher)
            {
                hasher.Add(_count);
                hasher.Add(_endTick);
            }
        }

        /// <summary>One fire for each hero, however many lit it. A new hit makes it last longer, never hotter, and does not disturb its beat.</summary>
        internal struct Burn
        {
            private int _startTick, _lastTick;

            /// <summary>Who is to blame. <see cref="EntityIds.None"/> when nothing ever burned.</summary>
            public int SourceId { get; private set; }

            private readonly int LastPulse => _lastTick + ItemTable.CindersTicks;

            /// <summary>The last pulse still belongs to it.</summary>
            public readonly bool IsAt(int now) => SourceId != EntityIds.None && now <= LastPulse;

            public void Light(int sourceId, int now)
            {
                if (!IsAt(now)) _startTick = now;
                // Of two on the same tick the lower number, whoever comes first here.
                else if (_lastTick == now) sourceId = Math.Min(sourceId, SourceId);
                SourceId = sourceId;
                _lastTick = now;
            }

            /// <summary>The number of the pulse of this tick, from 1. 0 when there is none.</summary>
            public readonly int PulseAt(int now)
            {
                int since = now - _startTick;
                return IsAt(now) && since > 0 && since % ItemTable.CindersEveryTicks == 0 ? since / ItemTable.CindersEveryTicks : 0;
            }

            public readonly void WriteTo(StateHasher hasher)
            {
                hasher.Add(SourceId);
                hasher.Add(_startTick);
                hasher.Add(_lastTick);
            }
        }
    }
}
