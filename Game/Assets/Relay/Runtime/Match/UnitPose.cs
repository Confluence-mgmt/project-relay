using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>Where one minion, gate, core or camp is drawn in this frame, and what the newest snapshot says of it.</summary>
    public readonly struct UnitPose
    {
        internal UnitPose(in UnitSnapshot unit, MapPoint position, MapPoint facing, int hp, CampMode mode)
        {
            Id = unit.Id;
            Kind = unit.Kind;
            Team = unit.Team;
            Camp = unit.Camp;
            MaxHp = unit.MaxHp;
            Position = position;
            Facing = facing;
            Hp = hp;
            Mode = mode;
        }

        /// <summary>As <see cref="UnitSnapshot.Id"/>, also for an attack order.</summary>
        public int Id { get; }

        public UnitKind Kind { get; }

        /// <summary>Null for a camp.</summary>
        public Team? Team { get; }

        /// <summary>Null for everyone who is none.</summary>
        public CampKind? Camp { get; }

        public MapPoint Position { get; }

        /// <summary>Length 1.</summary>
        public MapPoint Facing { get; }

        /// <summary>From the newest snapshot and from nowhere else (docs/MUST-HOLD.md, line 3).</summary>
        public int Hp { get; }

        public int MaxHp { get; }
        public CampMode Mode { get; }
        public bool IsAlive => Hp > 0;

        /// <summary>A camp on its way home. Nothing hurts it, so nobody can attack it.</summary>
        public bool IsGoingHome => Mode == CampMode.Returning;

        public bool CanBeAttackedBy(Team team) => IsAlive && !IsGoingHome && Team != team;

        /// <summary>Of the body, in metres. As in the rules.</summary>
        public float Radius => (Kind == UnitKind.Camp ? Sim.Camp.RadiusMm : LaneNumbers.Of(Kind).RadiusMm) / 1000f;

        /// <summary>Of the stand-in, in metres.</summary>
        public float Height => Kind switch
        {
            UnitKind.MeleeMinion => 1.05f,
            UnitKind.RangedMinion => 1.2f,
            UnitKind.SiegeRam => 1.1f,
            UnitKind.Camp => 1.7f,
            _ => 4.4f,
        };
    }

    /// <summary>Places of units between two snapshots, by the same rules as those of the heroes (<see cref="Interpolation"/>).</summary>
    public static class DrawnUnits
    {
        // Three times as fast as a camp that goes home, which is the fastest of them.
        private const float LongestStepMetres = 0.6f;

        /// <param name="recent">Oldest first, as <see cref="Relay.Client.ClientState.Recent"/>.</param>
        /// <param name="tick">Usually <see cref="ServerClock.Shown"/>.</param>
        /// <param name="poses">Emptied first. Lowest id first.</param>
        public static void At(IReadOnlyList<SnapshotMessage> recent, double tick, List<UnitPose> poses)
        {
            poses.Clear();
            if (recent.Count == 0) return;
            int at = 0;
            while (at + 1 < recent.Count && recent[at + 1].Tick <= tick) at++;
            SnapshotMessage before = recent[at], after = at + 1 < recent.Count ? recent[at + 1] : null;
            if (before.Match == null) return;
            float part = after == null || tick <= before.Tick ? 0f : (float)((tick - before.Tick) / (after.Tick - before.Tick));

            // All three go up by id, so one walk through them finds everyone.
            var units = before.Match.Units;
            var next = after?.Match?.Units;
            var newest = recent[recent.Count - 1].Match?.Units;
            int inNext = 0, inNewest = 0;
            for (int i = 0; i < units.Count; i++)
            {
                UnitSnapshot unit = units[i];
                // Whoever the newest one leaves out is dead for a while or out of sight, and nothing more is known of it.
                if (!TryStep(newest, unit.Id, ref inNewest, out UnitSnapshot now)) continue;
                MapPoint position = MapPoint.From(unit.Position), facing = Unit(unit.Facing);
                if (TryStep(next, unit.Id, ref inNext, out UnitSnapshot later) && unit.Hp > 0 == later.Hp > 0
                    && (MapPoint.From(later.Position) - position).Length <= LongestStepMetres * (after.Tick - before.Tick))
                {
                    position = MapPoint.Lerp(position, MapPoint.From(later.Position), part);
                    MapPoint turned = MapPoint.Lerp(facing, Unit(later.Facing), part);
                    if (turned.Length > 0.1f) facing = turned.Normalized();
                }
                poses.Add(new UnitPose(unit, position, facing, now.Hp, now.Mode));
            }
        }

        public static bool TryFind(IReadOnlyList<UnitPose> poses, int id, out UnitPose found)
        {
            int low = 0, high = poses.Count - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                found = poses[middle];
                if (found.Id == id) return true;
                if (found.Id < id) low = middle + 1;
                else high = middle - 1;
            }
            found = default;
            return false;
        }

        private static bool TryStep(IReadOnlyList<UnitSnapshot> units, int id, ref int at, out UnitSnapshot found)
        {
            found = default;
            if (units == null) return false;
            while (at < units.Count)
            {
                found = units[at];
                if (found.Id >= id) return found.Id == id;
                at++;
            }
            return false;
        }

        private static MapPoint Unit(Direction facing) => new MapPoint(facing.X, facing.Y).Normalized();
    }
}
