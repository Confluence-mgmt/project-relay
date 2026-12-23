using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>The best of the targets offered so far: the lowest rank, then the nearest, then the lowest id.</summary>
    internal struct LaneChoice
    {
        private int _rank;
        private long _distance;

        /// <summary>Only right when <see cref="IsMade"/>.</summary>
        public LaneUnit Best { get; private set; }

        public bool IsMade { get; private set; }

        /// <summary>Units have to come lowest id first: of two equal ones the first one stays.</summary>
        public void Offer(in LaneUnit unit, int rank, long distance)
        {
            if (IsMade && (rank > _rank || rank == _rank && distance >= _distance)) return;
            IsMade = true;
            Best = unit;
            _rank = rank;
            _distance = distance;
        }

        /// <summary>Reads the list exactly once per unit, and checks its order on the way.</summary>
        public static LaneUnit Read(IReadOnlyList<LaneUnit> units, int index, ref int lastId)
        {
            var unit = units[index];
            if (unit.Id <= lastId) throw new ArgumentException("Units come lowest id first, each once.", nameof(units));
            lastId = unit.Id;
            return unit;
        }

        /// <summary>The state and the unit have to be the same one, and still alive.</summary>
        public static void CheckSelf(in LaneUnit me, UnitKind kind, int hp)
        {
            if (me.Kind != kind) throw new ArgumentException($"This is the state of a {kind}, not of a {me.Kind}.", nameof(me));
            if (me.IsAlive != hp > 0) throw new ArgumentException($"Unit {me.Id} has {hp} HP here.", nameof(me));
        }
    }
}
