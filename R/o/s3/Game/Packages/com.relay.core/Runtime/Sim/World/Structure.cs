namespace Relay.Sim
{
    /// <summary>
    /// One gate or core on the map. Its rules are in <see cref="StructureState"/>. A fallen one stays in the list.
    /// It is a struct in an array, so change it in place.
    /// </summary>
    public struct Structure
    {
        internal Structure(int id, StructurePlace place, StructureState state) : this()
        {
            Id = id;
            Team = place.Team;
            Lane = place.Lane;
            Place = place.Place;
            GateFlag = place.GateFlag;
            State = state;
        }

        public int Id { get; }
        public Team Team { get; }

        /// <summary>The road a gate stands on. Null for a core.</summary>
        public SmithLane? Lane { get; }

        /// <summary>Center, in whole millimetres. It never moves.</summary>
        public Vec2 Place { get; }

        /// <summary>Its bit in <see cref="WorldState.FallenGates"/>. The loop drops the gate at the end of the tick on which it falls. 0 for a core.</summary>
        public int GateFlag { get; }

        /// <summary>As <see cref="Minion.CastId"/>.</summary>
        public int CastId { get; set; }

        /// <summary>HP, escort, target, attack. Every call gives back the next one: keep that.</summary>
        public StructureState State { get; set; }

        public readonly UnitKind Kind => State.Kind;
        public readonly bool IsAlive => State.Hp > 0;

        internal readonly void WriteTo(StateHasher hasher)
        {
            hasher.Add(Id);
            hasher.Add((int)Team);
            hasher.Add(Lane.HasValue);
            if (Lane.HasValue) hasher.Add((int)Lane.Value);
            hasher.Add(Place.X);
            hasher.Add(Place.Y);
            hasher.Add(GateFlag);
            hasher.Add(CastId);
            State.WriteTo(hasher);
        }
    }
}
