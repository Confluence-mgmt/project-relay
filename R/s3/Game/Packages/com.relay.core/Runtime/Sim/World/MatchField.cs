using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>Where a gate or core stands.</summary>
    public readonly struct StructurePlace
    {
        /// <param name="gateFlag">Its bit in <see cref="WorldState.FallenGates"/>, 0 for a core.</param>
        public StructurePlace(Team team, UnitKind kind, Vec2 place, SmithLane? lane = null, int gateFlag = 0)
        {
            if (!LaneNumbers.IsStructure(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
            if (kind == UnitKind.Core ? lane.HasValue || gateFlag != 0 : !lane.HasValue || gateFlag <= 0 || (gateFlag & (gateFlag - 1)) != 0)
                throw new ArgumentException("A gate has a road and one bit, a core has neither.", nameof(gateFlag));
            Team = team;
            Kind = kind;
            Place = place;
            Lane = lane;
            GateFlag = gateFlag;
        }

        public Team Team { get; }
        public UnitKind Kind { get; }
        public Vec2 Place { get; }
        public SmithLane? Lane { get; }
        public int GateFlag { get; }
    }

    /// <summary>Where a camp lives.</summary>
    public readonly struct CampPlace
    {
        public CampPlace(CampKind kind, Vec2 home, Direction facing)
        {
            Kind = kind;
            Home = home;
            Facing = facing;
        }

        public CampKind Kind { get; }
        public Vec2 Home { get; }

        /// <summary>Where it looks until someone wakes it.</summary>
        public Direction Facing { get; }
    }

    /// <summary>
    /// The places a match with minions, structures, camps and gold needs, in the form the stages take. The content makes it, and it
    /// never changes. A match without one has six heroes and nothing else.
    /// </summary>
    public sealed class MatchField
    {
        private readonly Vec2[][] _roads; // upper and lower for blue, then for red
        private readonly Vec2[] _fountains, _cores;

        /// <param name="structures">Blue first, then red in the same order.</param>
        /// <param name="camps">West first, then east in the same order.</param>
        /// <param name="upperRoad">Its middle, from the blue core to the red one.</param>
        /// <param name="lowerRoad">The same.</param>
        /// <param name="roadWidthMm">The whole width.</param>
        /// <param name="blueFountain">Its middle. The radius is in <see cref="FountainRules"/>.</param>
        /// <param name="redFountain">Its middle.</param>
        /// <param name="baseRadiusMm">Of the open ground around each core.</param>
        public MatchField(IReadOnlyCollection<StructurePlace> structures, IReadOnlyCollection<CampPlace> camps,
            IReadOnlyCollection<Vec2> upperRoad, IReadOnlyCollection<Vec2> lowerRoad, int roadWidthMm,
            Vec2 blueFountain, Vec2 redFountain, int baseRadiusMm)
        {
            var all = new List<StructurePlace>(structures ?? throw new ArgumentNullException(nameof(structures)));
            var homes = new List<CampPlace>(camps ?? throw new ArgumentNullException(nameof(camps)));
            var upper = new List<Vec2>(upperRoad ?? throw new ArgumentNullException(nameof(upperRoad))).ToArray();
            var lower = new List<Vec2>(lowerRoad ?? throw new ArgumentNullException(nameof(lowerRoad))).ToArray();
            if (upper.Length < 2 || lower.Length < 2) throw new ArgumentException("A road goes from one place to another.");
            if (roadWidthMm <= 0) throw new ArgumentOutOfRangeException(nameof(roadWidthMm));
            if (baseRadiusMm <= 0) throw new ArgumentOutOfRangeException(nameof(baseRadiusMm));
            Structures = all.AsReadOnly();
            Camps = homes.AsReadOnly();
            _cores = new[] { FindCore(Team.Blue), FindCore(Team.Red) };
            _roads = new[] { upper, lower, Backwards(upper), Backwards(lower) };
            _fountains = new[] { blueFountain, redFountain };
            RoadWidthMm = roadWidthMm;
            BaseRadiusMm = baseRadiusMm;
            foreach (var gate in all) GateFlags |= gate.GateFlag;

            Vec2 FindCore(Team team)
            {
                var cores = all.FindAll(s => s.Kind == UnitKind.Core && s.Team == team);
                return cores.Count == 1 ? cores[0].Place : throw new ArgumentException("Each team has one core.", nameof(structures));
            }
        }

        /// <summary>In the order of their ids, from <see cref="EntityIds.FirstStructure"/> up.</summary>
        public IReadOnlyList<StructurePlace> Structures { get; }

        /// <summary>In the order of their ids, from <see cref="EntityIds.FirstCamp"/> up.</summary>
        public IReadOnlyList<CampPlace> Camps { get; }

        public int RoadWidthMm { get; }

        /// <summary>Of the open ground around each core.</summary>
        public int BaseRadiusMm { get; }

        /// <summary>The bits of all gates together.</summary>
        internal int GateFlags { get; }

        /// <summary>The middle of a road as this team walks it, from its own core to the other one.</summary>
        public IReadOnlyList<Vec2> Road(Team team, SmithLane lane) => _roads[2 * IndexOf(team) + (lane switch
        {
            SmithLane.Upper => 0,
            SmithLane.Lower => 1,
            _ => throw new ArgumentOutOfRangeException(nameof(lane)),
        })];

        public Vec2 Fountain(Team team) => _fountains[IndexOf(team)];
        public Vec2 Core(Team team) => _cores[IndexOf(team)];

        private static int IndexOf(Team team) => team switch
        {
            Team.Blue => 0,
            Team.Red => 1,
            _ => throw new ArgumentOutOfRangeException(nameof(team)),
        };

        private static Vec2[] Backwards(Vec2[] road)
        {
            var back = (Vec2[])road.Clone();
            Array.Reverse(back);
            return back;
        }
    }
}
