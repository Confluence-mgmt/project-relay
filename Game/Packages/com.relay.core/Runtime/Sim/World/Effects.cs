namespace Relay.Sim
{
    // Things on a hero that end by themselves. EndTick is always the first tick on which it is over: from tick 100 for
    // 6 ticks ends on 106, so 105 is the last one. HeroState.Expire removes them, so what is there still counts.

    /// <summary>Takes damage before HP does.</summary>
    public readonly struct Shield
    {
        public Shield(int amount, int endTick, bool isOverflow = false)
        {
            IsOverflow = isOverflow;
            Amount = amount;
            EndTick = endTick;
        }

        /// <summary>Damage it can still take. Above zero: an empty shield is removed.</summary>
        public int Amount { get; }

        public int EndTick { get; }

        /// <summary>The one from <see cref="ItemPassive.Overflow"/>. There is never more than one.</summary>
        public bool IsOverflow { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Amount);
            hasher.Add(EndTick);
            hasher.Add(IsOverflow);
        }
    }

    /// <summary>The numbers go into events. Add new ones at the end.</summary>
    public enum StatusKind
    {
        /// <summary>Walks slower. Only the strongest one counts.</summary>
        Slow = 1,

        /// <summary>No walking and no E.</summary>
        Root = 2,

        /// <summary>No walking, attacks or casts. Ends a windup, a dash and a cast that is not all out yet.</summary>
        Stun = 3,

        /// <summary>He walks to the one who taunted him and hits him with basics. No orders and no casts, and it ends a cast and a dash as a stun does.</summary>
        Taunt = 4,
    }

    /// <summary>One slow, root or stun from one source.</summary>
    public readonly struct Status
    {
        public Status(StatusKind kind, int sourceId, int amountBp, int endTick)
        {
            Kind = kind;
            SourceId = sourceId;
            AmountBp = amountBp;
            EndTick = endTick;
        }

        public StatusKind Kind { get; }

        /// <summary>The entity that did it.</summary>
        public int SourceId { get; }

        /// <summary>How much speed a slow takes away: 2500 is 25%. 0 for the others.</summary>
        public int AmountBp { get; }

        public int EndTick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Kind);
            hasher.Add(SourceId);
            hasher.Add(AmountBp);
            hasher.Add(EndTick);
        }
    }

    /// <summary>An open guard. Its angle and reward are in the hero's <see cref="GuardDef"/>, which is always on W.</summary>
    public readonly struct GuardWindow
    {
        public GuardWindow(int endTick, Direction facing, long absorbed = 0, bool hasBlocked = false)
        {
            EndTick = endTick;
            Facing = facing;
            Absorbed = absorbed;
            HasBlocked = hasBlocked;
        }

        public int EndTick { get; }

        /// <summary>Locked when it opened, even if the hero turns.</summary>
        public Direction Facing { get; }

        /// <summary>The damage of heroes that it has blocked so far. Only a block that is held outlives its first one.</summary>
        public long Absorbed { get; }

        /// <summary>It has stopped a hit, whoever dealt it. For some that was all, and the rest only gets weaker (<see cref="GuardDef.LaterTakenBp"/>).</summary>
        public bool HasBlocked { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(EndTick);
            hasher.Add(Facing.X);
            hasher.Add(Facing.Y);
            hasher.Add(Absorbed);
            hasher.Add(HasBlocked);
        }
    }

    /// <summary>The reward for a block: more damage for a while.</summary>
    public readonly struct DamageBuff
    {
        public DamageBuff(int bonusBp, int endTick)
        {
            BonusBp = bonusBp;
            EndTick = endTick;
        }

        /// <summary>On top of the usual 100%: 4000 means 140%.</summary>
        public int BonusBp { get; }

        public int EndTick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(BonusBp);
            hasher.Add(EndTick);
        }
    }
}
