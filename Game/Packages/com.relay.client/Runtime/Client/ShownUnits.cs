using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client
{
    /// <summary>
    /// Puts the minions, gates, cores and camps of a snapshot into the small world of <see cref="OwnHero"/>, so that the real rules find them as targets,
    /// and what they see for the team. Nobody there moves, hurts or kills them: they stand where the server said last until it says something else.
    /// <para>How much HP is left is not here. A unit can be attacked or it cannot, and no other question is asked in that world.</para>
    /// <para>The small world gives minions numbers of its own, because they can only be handed out in one order.</para>
    /// </summary>
    internal sealed class ShownUnits
    {
        /// <summary>For someone who was there and is not any more. Nobody has this number, so the rules find nobody.</summary>
        public const int Gone = -1;

        /// <summary>The same for a lost target that was no hero. To the rules it is a minion that nobody finds.</summary>
        public const int GoneUnit = int.MaxValue;

        private static readonly LaneUnit[] BothGatesDown = { new LaneUnit(2, UnitKind.Gate, Team.Blue, default, false), new LaneUnit(3, UnitKind.Gate, Team.Blue, default, false) };

        private readonly WorldState _world;
        private readonly MatchField? _field;
        private readonly Dictionary<int, int> _minions = new Dictionary<int, int>(); // from the number in the snapshots to the one in the small world
        private readonly List<int> _minionNames = new List<int>(); // and back, by the place after the first number. Also of those who are gone
        private CampState[] _away = Array.Empty<CampState>(), _here = Array.Empty<CampState>(), _returning = Array.Empty<CampState>(); // by camp

        /// <param name="field">Where gates and camps are. Without it only minions can be shown.</param>
        public ShownUnits(WorldState world, MatchField? field)
        {
            _world = world;
            _field = field;
        }

        /// <summary>Makes the units exactly those of this snapshot.</summary>
        public void Load(MatchSnapshot? match)
        {
            if (match == null) return;
            if (_field != null && _world.Structures.Length == 0) Place(_field);
            LoadMinions(match);
            for (int i = 0; i < _world.Camps.Length; i++)
            {
                ref Camp camp = ref _world.Camps[i];
                camp.State = _away[i];
                if (!(match.Find(camp.Id) is UnitSnapshot seen) || seen.Hp == 0) continue;
                camp.State = seen.Mode == CampMode.Returning ? _returning[i] : _here[i];
                camp.Place = seen.Position;
            }
            LoadStructures(match);
        }

        /// <summary>Who that is in the small world. <see cref="Gone"/> for anyone that is not there. A fallen gate and a camp on its way home are, but the rules let nobody attack them.</summary>
        /// <param name="shownId">The number of a unit in the snapshots, not of a hero.</param>
        public int IdOf(int shownId)
        {
            if (EntityIds.IsMinion(shownId)) return _minions.TryGetValue(shownId, out int id) ? id : Gone;
            if (EntityIds.IsCamp(shownId) && shownId - EntityIds.FirstCamp < _world.Camps.Length)
                return _world.Camps[shownId - EntityIds.FirstCamp].State.IsHere ? shownId : Gone;
            return EntityIds.IsStructure(shownId) && shownId - EntityIds.FirstStructure < _world.Structures.Length ? shownId : Gone;
        }

        /// <summary>The other way round. <see cref="EntityIds.None"/> for <see cref="Gone"/> and <see cref="GoneUnit"/>.</summary>
        public int NameOf(int id) => id == GoneUnit ? EntityIds.None : EntityIds.IsMinion(id) ? _minionNames[id - EntityIds.FirstMinion] : Math.Max(id, EntityIds.None);

        private void LoadMinions(MatchSnapshot match)
        {
            var minions = _world.Minions;
            for (int i = 0; i < minions.Length; i++)
            {
                ref Minion minion = ref minions[i];
                if (!minion.IsAlive) continue;
                int name = NameOf(minion.Id);
                if (match.Find(name) is UnitSnapshot seen && seen.Hp > 0)
                {
                    minion.Place = seen.Position;
                    continue;
                }
                // Dead or out of sight. The loop takes it out at the end of the next tick, and until then nobody can name it.
                minion.State = Dead(minion.Kind);
                _minions.Remove(name);
            }
            for (int i = 0; i < match.Units.Count; i++)
            {
                var seen = match.Units[i];
                if (!EntityIds.IsMinion(seen.Id) || seen.Hp == 0 || _minions.ContainsKey(seen.Id)) continue;
                // The road does not matter to someone who does not walk.
                _minions.Add(seen.Id, _world.SpawnMinion(seen.Kind, seen.Team!.Value, SmithLane.Upper, seen.Position, seen.Facing));
                _minionNames.Add(seen.Id);
            }
        }

        /// <summary>The loop opens the way through a fallen gate by itself, at the end of the next tick, and makes everyone look for a new one.</summary>
        private void LoadStructures(MatchSnapshot match)
        {
            for (int i = 0; i < _world.Structures.Length; i++)
            {
                ref Structure structure = ref _world.Structures[i];
                if (!structure.IsAlive || !(match.Find(structure.Id) is UnitSnapshot seen) || seen.Hp > 0) continue;
                structure.State = Fallen(structure.Kind);
            }
        }

        private void Place(MatchField field)
        {
            foreach (var place in field.Structures) _world.AddStructure(place);
            foreach (var place in field.Camps) _world.AddCamp(place);
            _away = Array.ConvertAll(_world.Camps, c => c.State);
            _here = Array.ConvertAll(_away, Arrived);
            _returning = Array.ConvertAll(_here, SentHome);
        }

        // The units below are made by their own rules, as the match would do it.

        private static MinionState Dead(UnitKind kind)
        {
            var alive = MinionState.Spawn(kind, 0).Act(0, new LaneUnit(1, kind, Team.Blue, default), false, Array.Empty<LaneUnit>()).Next;
            return alive.Hit(0, alive.Hp).Next;
        }

        private static StructureState Fallen(UnitKind kind)
        {
            var standing = StructureState.AtStart(kind).Act(0, new LaneUnit(1, kind, Team.Blue, default), BothGatesDown).Next;
            return standing.Hit(0, 100 * standing.Hp, DamageFormula.FullBp).Next; // many times enough, because nobody escorts the attacker
        }

        private static CampState Arrived(CampState camp)
        {
            while (!camp.IsHere && camp.NextTick < MatchClock.OvertimeTick) camp = camp.Act(camp.NextTick, camp.Home, Array.Empty<CampHero>(), default, default).Next;
            return camp;
        }

        /// <summary>Hit once, and then lured too far.</summary>
        private static CampState SentHome(CampState camp)
        {
            var hero = new[] { new CampHero(1, camp.Home, true) };
            Vec2 tooFar = camp.Home + new Vec2(2 * CampNumbers.LeashMm, 0);
            return camp.Hit(camp.NextTick - 1, 1, 1, false, false).Next.Act(camp.NextTick, tooFar, hero, default, default).Next;
        }
    }
}
