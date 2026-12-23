namespace Relay.Sim
{
    /// <summary>The cooldown of one button of one hero.</summary>
    public readonly struct AbilityState
    {
        public AbilityState(int charges, int nextChargeTick, int nextCastTick)
        {
            Charges = charges;
            NextChargeTick = nextChargeTick;
            NextCastTick = nextCastTick;
        }

        /// <summary>Casts left, from 0 to <see cref="AbilityDef.Charges"/>. Always 0 when the hero has no ability here.</summary>
        public int Charges { get; }

        /// <summary>
        /// The tick on which the next charge comes back, in time for a cast on that tick. 0 when all are there.
        /// A cast sets it only when all were there. When a charge comes back and one is still missing,
        /// it moves on by one cooldown. Two casts on ticks 0 and 9 with a cooldown of 240 come back on 240 and 480.
        /// </summary>
        public int NextChargeTick { get; }

        /// <summary>The first tick on which a cast is allowed, because of <see cref="AbilityDef.TicksBetweenCasts"/>, or
        /// before the first cast because of <see cref="AbilityDef.UnlockTick"/>.</summary>
        public int NextCastTick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Charges);
            hasher.Add(NextChargeTick);
            hasher.Add(NextCastTick);
        }
    }

    /// <summary>
    /// A cast that has begun and still locks its hero. Instant abilities never make one.
    /// Which part comes when is in the <see cref="AbilityDef"/> of its slot.
    /// </summary>
    public readonly struct ActiveCast
    {
        public ActiveCast(int castId, AbilitySlot slot, int startTick, Direction aim, bool dashStopped = false)
        {
            CastId = castId;
            Slot = slot;
            StartTick = startTick;
            Aim = aim;
            DashStopped = dashStopped;
        }

        /// <summary>From <see cref="WorldState.TakeCastId"/>. All its hits and events carry it.</summary>
        public int CastId { get; }

        public AbilitySlot Slot { get; }

        /// <summary>
        /// The tick on which it was accepted. All ticks of the definition count from here. After a charge has run into someone it is
        /// earlier, as if the whole way had just been made: so the recovery begins with the contact (ruling R71).
        /// </summary>
        public int StartTick { get; }

        /// <summary>Locked when the cast was accepted, except for a block that is held (<see cref="GuardDef.TurnDegrees"/>). Never the empty direction.</summary>
        public Direction Aim { get; }

        /// <summary>The same cast, but it moves the hero no further.</summary>
        internal ActiveCast WithoutDash() => new ActiveCast(CastId, Slot, StartTick, Aim, dashStopped: true);

        /// <summary>The same cast, but its dash has made its last step on this tick.</summary>
        internal ActiveCast AtDashEnd(int now, DashDef dash) => new ActiveCast(CastId, Slot, now - dash.LastTick, Aim, dashStopped: true);

        internal ActiveCast TurnedTo(Direction aim) => new ActiveCast(CastId, Slot, StartTick, aim, DashStopped);

        /// <summary>The same cast, but what its guard has just blocked sets its hero free.</summary>
        internal ActiveCast AfterBlock() => new ActiveCast(CastId, Slot, StartTick, Aim, dashStopped: true);

        /// <summary>
        /// The cast holds its hero less than it could. With a dash: after a root, a push, a wall or a body there are no more dash steps, and
        /// the rest of the cast goes on. With a <see cref="BraceDef"/> and no dash: the guard has blocked a hit, so the hero may
        /// act, and that ends the cast (ruling R72).
        /// </summary>
        public bool DashStopped { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(CastId);
            hasher.Add((int)Slot);
            hasher.Add(StartTick);
            hasher.Add(Aim.X);
            hasher.Add(Aim.Y);
            hasher.Add(DashStopped);
        }
    }

    /// <summary>
    /// A cast that was ordered up to four ticks too early and waits for its first possible tick (SPEC section 04). That is the end
    /// of the running cast, of a stun or root (ruling R73), or for a second Phantom Step the end of the ticks between two (ruling R20).
    /// </summary>
    public readonly struct BufferedCast
    {
        public BufferedCast(int sequence, AbilitySlot slot, Vec2 aim, int disabledUntil = 0)
        {
            Sequence = sequence;
            Slot = slot;
            Aim = aim;
            DisabledUntil = disabledUntil;
        }

        /// <summary>Of the command it came from, so that a late refusal can name it.</summary>
        public int Sequence { get; }

        public AbilitySlot Slot { get; }

        /// <summary>As in the command: from the hero to the cursor, and it may be zero.</summary>
        public Vec2 Aim { get; }

        /// <summary>
        /// The end of the stun or root in which it was pressed, 0 without one. It waits for that one (ruling R73). A longer one that comes
        /// later still clears it.
        /// </summary>
        public int DisabledUntil { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Sequence);
            hasher.Add((int)Slot);
            hasher.Add(Aim.X);
            hasher.Add(Aim.Y);
            hasher.Add(DisabledUntil);
        }
    }
}
