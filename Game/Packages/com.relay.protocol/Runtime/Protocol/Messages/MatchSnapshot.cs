using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// What a match with minions, gates and camps has besides its heroes, as one player may know it. A match without them has none of this.
    /// Like the heroes: whoever is not seen is not in it.
    /// </summary>
    public sealed class MatchSnapshot
    {
        /// <summary>The most the message can name. What does not fit into a packet is left out by whoever makes the snapshot.</summary>
        public const int MaxUnits = 255;

        public const int MaxTimers = 9;

        /// <summary>No gold and no tick is higher than this. That is many times the longest match.</summary>
        public const int MaxNumber = (1 << 20) - 1;

        public MatchSnapshot(int gold, MatchPhase phase, IReadOnlyList<CampTimerSnapshot> timers, IReadOnlyList<HeroReturn> returns, IReadOnlyList<UnitSnapshot> units,
            BagSnapshot? bag = null, IReadOnlyList<SpecSnapshot>? specs = null)
        {
            Gold = gold;
            Phase = phase;
            Timers = timers.ToArray();
            Returns = returns.ToArray();
            Units = units.ToArray();
            Bag = bag ?? BagSnapshot.Empty;
            Specs = specs?.ToArray() ?? new SpecSnapshot[WorldState.SeatCount];
        }

        /// <summary>What the player of this hero has earned. Nobody else is told, teammates included.</summary>
        public int Gold { get; }

        /// <summary>What he owns. With <see cref="Gold"/> it says what he can spend.</summary>
        public BagSnapshot Bag { get; }

        public MatchPhase Phase { get; }

        /// <summary>What the team knows about each camp, in order of their ids. Also about those it sees.</summary>
        public IReadOnlyList<CampTimerSnapshot> Timers { get; }

        /// <summary>All heroes that are dead now, of both teams, in order of their ids. A death is announced to everybody, and the rest is arithmetic.</summary>
        public IReadOnlyList<HeroReturn> Returns { get; }

        /// <summary>Everyone who is no hero and whom the team sees, in order of <see cref="UnitSnapshot.Id"/>. The structures are always all here.</summary>
        public IReadOnlyList<UnitSnapshot> Units { get; }

        /// <summary>By seat, always six: what this player may know of the choices, also of heroes whom he does not see.</summary>
        public IReadOnlyList<SpecSnapshot> Specs { get; }

        /// <summary>Null when it is not seen now.</summary>
        public UnitSnapshot? Find(int id)
        {
            int low = 0, high = Units.Count - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                if (Units[middle].Id == id) return Units[middle];
                if (Units[middle].Id < id) low = middle + 1;
                else high = middle - 1;
            }
            return null;
        }

        internal MessageRefusal Check(int tick)
        {
            var refusal = CheckParts(Gold, Phase, Timers, Returns, Bag, Specs);
            if (refusal != MessageRefusal.None) return refusal;
            if (Units.Count > MaxUnits) return MessageRefusal.BadCount;
            for (int i = 0; i < Units.Count; i++)
            {
                if (!WireLimits.IsUnit(Units[i].Id) || i > 0 && Units[i].Id <= Units[i - 1].Id) return MessageRefusal.BadOrder;
                refusal = Units[i].Check(tick);
                if (refusal != MessageRefusal.None) return refusal;
            }
            return MessageRefusal.None;
        }

        internal static MessageRefusal CheckParts(int? gold, MatchPhase? phase, IReadOnlyList<CampTimerSnapshot>? timers, IReadOnlyList<HeroReturn>? returns, BagSnapshot? bag,
            IReadOnlyList<SpecSnapshot>? specs)
        {
            if (gold < 0 || gold > MaxNumber) return MessageRefusal.OutOfRange;
            var refusal = phase?.Check() ?? MessageRefusal.None;
            if (refusal == MessageRefusal.None) refusal = bag?.Check() ?? MessageRefusal.None;
            if (refusal != MessageRefusal.None) return refusal;
            if (timers?.Count > MaxTimers || returns?.Count > WorldState.SeatCount) return MessageRefusal.BadCount;
            for (int i = 0; i < (timers?.Count ?? 0); i++)
            {
                refusal = timers![i].Check();
                if (refusal != MessageRefusal.None) return refusal;
                if (i > 0 && timers[i].CampId <= timers[i - 1].CampId) return MessageRefusal.BadOrder;
            }
            for (int i = 0; i < (returns?.Count ?? 0); i++)
            {
                if (!EntityIds.IsHero(returns![i].HeroId) || returns[i].Tick < 0 || returns[i].Tick > MaxNumber) return MessageRefusal.OutOfRange;
                if (i > 0 && returns[i].HeroId <= returns[i - 1].HeroId) return MessageRefusal.BadOrder;
            }
            if (specs != null && specs.Count != WorldState.SeatCount) return MessageRefusal.BadCount;
            for (int i = 0; i < (specs?.Count ?? 0); i++)
            {
                refusal = specs![i].Check();
                if (refusal != MessageRefusal.None) return refusal;
            }
            return MessageRefusal.None;
        }

        internal void Write(ref WireWriter writer) => MatchChange.ToNew(this).Write(ref writer);
    }

    /// <summary>How the match stands. Everybody knows it.</summary>
    public readonly struct MatchPhase
    {
        /// <param name="ringHolder">Null when nobody or both are in the ring.</param>
        /// <param name="ringTicks">As <see cref="RingProgress.Ticks"/>, 0 without a holder.</param>
        public MatchPhase(MatchStatus status, Team? ringHolder = null, int ringTicks = 0)
        {
            Status = status;
            RingHolder = ringHolder;
            RingTicks = ringTicks;
        }

        public MatchStatus Status { get; }

        /// <summary>Who is alone in the ring of overtime.</summary>
        public Team? RingHolder { get; }

        /// <summary>For how long. At <see cref="RingProgress.CaptureTicks"/> that team has won.</summary>
        public int RingTicks { get; }

        internal MessageRefusal Check()
        {
            if (Status < MatchStatus.Playing || Status > MatchStatus.Draw || RingHolder < Team.Blue || RingHolder > Team.Red) return MessageRefusal.UnknownEnum;
            return RingHolder.HasValue == RingTicks > 0 && RingTicks >= 0 && RingTicks <= RingProgress.CaptureTicks ? MessageRefusal.None : MessageRefusal.OutOfRange;
        }
    }

    /// <summary>
    /// What a team knows about when a camp comes back, from <see cref="CampState.TimerFor"/>. It says nothing about a death that the team has
    /// not seen, so it can say that a camp stands there when it does not.
    /// </summary>
    public readonly struct CampTimerSnapshot
    {
        public CampTimerSnapshot(int campId, CampTimerKind kind, int returnTick)
        {
            CampId = campId;
            Kind = kind;
            ReturnTick = returnTick;
        }

        public int CampId { get; }

        public CampTimerKind Kind { get; }

        /// <summary>Zero for every kind except <see cref="CampTimerKind.Returns"/>.</summary>
        public int ReturnTick { get; }

        internal MessageRefusal Check()
        {
            if (Kind < CampTimerKind.Standing || Kind > CampTimerKind.Over) return MessageRefusal.UnknownEnum;
            if (!EntityIds.IsCamp(CampId) || ReturnTick < 0 || ReturnTick > MatchSnapshot.MaxNumber) return MessageRefusal.OutOfRange;
            return ReturnTick == 0 || Kind == CampTimerKind.Returns ? MessageRefusal.None : MessageRefusal.Contradiction;
        }
    }

    /// <summary>When a dead hero is back.</summary>
    public readonly struct HeroReturn
    {
        public HeroReturn(int heroId, int tick)
        {
            HeroId = heroId;
            Tick = tick;
        }

        public int HeroId { get; }

        /// <summary>The first tick on which it obeys orders again.</summary>
        public int Tick { get; }
    }
}
