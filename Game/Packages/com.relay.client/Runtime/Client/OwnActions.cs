using Relay.Sim;

namespace Relay.Client
{
    /// <summary>The own basic attack that winds up, as this client expects it. Whether it hits, only the server says.</summary>
    public readonly struct OwnWindup
    {
        internal OwnWindup(int targetId, int startTick, int releaseTick)
        {
            TargetId = targetId;
            StartTick = startTick;
            ReleaseTick = releaseTick;
        }

        /// <summary><see cref="EntityIds.None"/> when the target is not seen any more.</summary>
        public int TargetId { get; }

        /// <summary>On the scale of <see cref="OwnHero.Tick"/>, like the other ticks here. It stays as it was first shown, see <see cref="OwnCast.StartTick"/>.</summary>
        public int StartTick { get; }

        public int ReleaseTick { get; }
    }

    /// <summary>The own cast that locks or moves the hero, as this client expects it. An instant one, like a guard, is never here.</summary>
    public readonly struct OwnCast
    {
        internal OwnCast(AbilitySlot slot, int startTick, Vec2 aim)
        {
            Slot = slot;
            StartTick = startTick;
            Aim = aim;
        }

        public AbilitySlot Slot { get; }

        /// <summary>
        /// The server may have started it a tick or so earlier or later. This does not move with that, so an animation can be drawn by it.
        /// </summary>
        public int StartTick { get; }

        /// <summary>As long as <see cref="Direction.Scale"/>.</summary>
        public Vec2 Aim { get; }
    }

    /// <summary>The server put the own hero somewhere else than this client had worked out.</summary>
    public readonly struct OwnCorrection
    {
        internal OwnCorrection(int tick, int sizeMm, bool isHop)
        {
            Tick = tick;
            SizeMm = sizeMm;
            IsHop = isHop;
        }

        /// <summary>Of the snapshot that said so.</summary>
        public int Tick { get; }

        /// <summary>How far apart the two places are, at the moment that is drawn now.</summary>
        public int SizeMm { get; }

        /// <summary>
        /// A mistake of half a metre or more. It counts against the limits of docs/design/PING.md, whether it is then seen as a hop or as a glide.
        /// </summary>
        public bool IsSnap => SizeMm >= OwnHero.SnapMm;

        /// <summary>True when he was drawn at the new place at once, because he would have been too far off. False when he glides there.</summary>
        public bool IsHop { get; }
    }
}
