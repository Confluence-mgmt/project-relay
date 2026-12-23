namespace Relay.Sim
{
    /// <summary>
    /// The attack of one minion or structure: a windup of six ticks for one target, and the time until the next one.
    /// The default value is ready to attack.
    /// </summary>
    internal struct LaneAttack
    {
        private int _startTick;
        private int _readyTick;

        /// <summary>Who the windup is for, <see cref="EntityIds.None"/> when there is none.</summary>
        public int TargetId { get; private set; }

        public readonly bool IsWindingUp => TargetId != EntityIds.None;

        /// <summary>Its target is gone. The attack never happened, so the next one may start at once.</summary>
        public LaneEvent Stop()
        {
            Drop();
            return new LaneEvent(LaneEventKind.WindupStopped);
        }

        private void Drop()
        {
            TargetId = EntityIds.None;
            _startTick = 0;
        }

        /// <summary>Nothing while the last attack still counts.</summary>
        public LaneEvent TryStart(int tick, int targetId)
        {
            if (tick < _readyTick) return default;
            TargetId = targetId;
            _startTick = tick;
            return new LaneEvent(LaneEventKind.WindupStarted, targetId);
        }

        /// <summary>Lets go when the windup is over. Hit or miss, the attack is spent.</summary>
        /// <param name="target">As it is now. It must be the one the windup is for.</param>
        public LaneEvent TryRelease(int tick, LaneNumbers numbers, Vec2 place, in LaneUnit target)
        {
            if (tick < _startTick + LaneNumbers.WindupTicks) return default;
            _readyTick = _startTick + numbers.PeriodTicks;
            Drop();

            int damage = LaneNumbers.IsStructure(target.Kind) ? numbers.Damage * numbers.StructureFactor : numbers.Damage;
            if (numbers.ShotMmPerSec > 0) return new LaneEvent(LaneEventKind.ShotLeft, target.Id, damage);

            // Only a blow checks its reach again (SPEC section 11).
            return Ranges.InRange(place, target.Place, ReachTo(numbers, target.Kind) + CombatStage.ReleaseGraceMm)
                ? new LaneEvent(LaneEventKind.Struck, target.Id, damage)
                : new LaneEvent(LaneEventKind.Missed, target.Id);
        }

        /// <summary>From center to center. The surface of a structure is its radius nearer (SPEC section 38).</summary>
        public static int ReachTo(LaneNumbers numbers, UnitKind target) =>
            LaneNumbers.IsStructure(target) ? numbers.ReachMm + LaneNumbers.Of(target).RadiusMm : numbers.ReachMm;

        public readonly void WriteTo(StateHasher hasher)
        {
            hasher.Add(TargetId);
            hasher.Add(_startTick);
            hasher.Add(_readyTick);
        }
    }
}
