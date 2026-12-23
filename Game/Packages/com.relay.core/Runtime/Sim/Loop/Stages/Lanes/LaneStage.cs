using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Waves, minions, gates and cores. Their rules are in Sim/Lanes and the walk is in <see cref="LaneMarch"/>. This brings the two together
    /// with everyone else on the map.
    /// </summary>
    public sealed class LaneStage : ILaneStage
    {
        private readonly List<LaneUnit> _workUnits = new List<LaneUnit>();
        private readonly List<MinionTurn> _workTurns = new List<MinionTurn>();
        private readonly LaneMarch _workMarch = new LaneMarch();

        public void SpawnWaves(WorldState world, TickData tick)
        {
            if (!(WaveSchedule.At(world.Tick) is Wave wave)) return;
            SpawnOn(world, tick, SmithLane.Upper, wave);
            SpawnOn(world, tick, SmithLane.Lower, wave);
            world.LanesMemory.Waves++;
        }

        private static void SpawnOn(WorldState world, TickData tick, SmithLane lane, Wave wave)
        {
            Spawn(world, tick, Team.Blue, lane, wave);
            Spawn(world, tick, Team.Red, lane, wave);
        }

        private static void Spawn(WorldState world, TickData tick, Team team, SmithLane lane, Wave wave)
        {
            // The Smith's rams come last, behind the usual ones.
            wave = new Wave(wave.Melee, wave.Ranged, wave.Rams + world.SmithMemory.ExtraRams(world.Tick, team, lane));
            var road = tick.Field!.Road(team, lane);
            var places = WaveLineUp.Of(wave, road);
            for (int i = 0; i < places.Count; i++)
            {
                int id = world.SpawnMinion(places[i].Kind, team, lane, places[i].Place, Direction.From(road[1] - road[0]));
                // Half of them on each side of a gate (SPEC section 32). The inner way is 5 m shorter, so the front half takes that and the
                // melee minions stay in front (ruling R52). A wave of five cannot be halved: the odd one changes from wave to wave.
                bool isInner = i < (places.Count + world.LanesMemory.Waves % 2) / 2;
                world.Minions[world.Minions.Length - 1].Path = new MinionPath { Side = isInner == (lane == SmithLane.Lower) ? 1 : -1 };
                tick.Announce(world, MatchEventKind.Spawned, id, place: places[i].Place, team: team);
            }
        }

        public void Act(WorldState world, TickData tick)
        {
            MatchField field = tick.Field!;
            ListUnits(world, tick, field);

            // Everyone decides from the same list, and only then does anyone walk.
            for (int i = 0; i < world.Structures.Length; i++)
            {
                ref Structure structure = ref world.Structures[i];
                int aimedAt = structure.State.WindupTargetId;
                var me = new LaneUnit(structure.Id, structure.Kind, structure.Team, structure.Place, structure.IsAlive);
                var turn = structure.State.Act(world.Tick, me, _workUnits);
                structure.State = turn.Next;
                structure.CastId = Do(world, tick, me, turn.Event, structure.CastId, aimedAt);
            }

            _workTurns.Clear();
            for (int i = 0; i < world.Minions.Length; i++)
            {
                ref Minion minion = ref world.Minions[i];
                int aimedAt = minion.State.WindupTargetId;
                bool isOnRoad = LaneGround.IsOnRoad(field, field.Road(minion.Team, minion.Lane), minion.Place);
                var me = new LaneUnit(minion.Id, minion.Kind, minion.Team, minion.Place, minion.IsAlive, isInJungle: !isOnRoad && LaneGround.IsJungle(field, minion.Place));
                var turn = minion.State.Act(world.Tick, me, isOnRoad, _workUnits);
                minion.State = turn.Next;
                minion.CastId = Do(world, tick, me, turn.Event, minion.CastId, aimedAt);
                if (turn.Event.Kind == LaneEventKind.WindupStarted && world.TryFind(turn.TargetId, out UnitInfo target)
                    && Direction.TryFrom(target.Place - minion.Place, out Direction facing)) minion.Facing = facing;
                _workTurns.Add(turn);
            }

            _workMarch.Begin(world, _workTurns);
            _workMarch.Walk(world, tick, _workTurns);
        }

        /// <summary>All but the camps, who are no business of the lanes. Lowest id first.</summary>
        private void ListUnits(WorldState world, TickData tick, MatchField field)
        {
            _workUnits.Clear();
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitInfo unit = world.UnitAt(i);
                if (!(unit.Team is Team team)) continue;
                bool matters = unit.IsAlive && !unit.IsStructure;
                _workUnits.Add(new LaneUnit(unit.Id, unit.Kind, team, unit.Place, unit.IsAlive,
                    isSeen: !matters || TeamSight.Sees(world, tick.Sight, team == Team.Blue ? Team.Red : Team.Blue, unit),
                    isInJungle: matters && LaneGround.IsJungle(field, unit.Place)));
            }
        }

        /// <summary>Turns what the rules say into events, hits and shots.</summary>
        /// <param name="castId">Of its last attack.</param>
        /// <param name="aimedAt">Whom a windup from before this tick is for.</param>
        /// <returns>The cast id to keep.</returns>
        private static int Do(WorldState world, TickData tick, in LaneUnit me, LaneEvent what, int castId, int aimedAt)
        {
            var numbers = LaneNumbers.Of(me.Kind);
            // Heroes grow, so what hurts them grows too. Units hurt each other as ever.
            int damage = EntityIds.IsHero(what.TargetId) && what.Damage > 0 ? UnitGrowth.DamageToHero(me.Kind, what.Damage, world.Tick) : what.Damage;
            switch (what.Kind)
            {
                case LaneEventKind.WindupStarted:
                    if (aimedAt != EntityIds.None) tick.AddEvent(world, SimEventKind.AttackCancelled, castId, me.Id, aimedAt);
                    castId = world.TakeCastId();
                    tick.AddEvent(world, SimEventKind.AttackStarted, castId, me.Id, what.TargetId);
                    break;
                case LaneEventKind.WindupStopped:
                    tick.AddEvent(world, SimEventKind.AttackCancelled, castId, me.Id, aimedAt);
                    break;
                case LaneEventKind.Struck:
                    world.TryFind(what.TargetId, out UnitInfo target);
                    tick.Hits.Add(new PendingHit(castId, me.Id, what.TargetId, damage, toSource: me.Place - target.Place, canBeBlocked: numbers.CanBeBlocked));
                    break;
                case LaneEventKind.ShotLeft:
                    world.FireFollowingShot(me.Id, me.Team, castId, what.TargetId, damage, numbers.ShotMmPerSec, me.Place, canBeBlocked: numbers.CanBeBlocked);
                    break;
                case LaneEventKind.Missed:
                    tick.AddEvent(world, SimEventKind.Miss, castId, me.Id, what.TargetId);
                    break;
                case LaneEventKind.Removed:
                    tick.Announce(world, MatchEventKind.Removed, me.Id);
                    break;
            }
            return castId;
        }

        public void AfterHits(WorldState world, TickData tick)
        {
            for (int e = 0; e < tick.Events.Count; e++)
            {
                SimEvent hurt = tick.Events[e];
                if (hurt.Kind != SimEventKind.Damage && hurt.Kind != SimEventKind.ShieldDamaged || (hurt.Flags & SimEventFlags.Passive) != 0) continue;
                if (!(world.FindHero(hurt.SourceId) is HeroState attacker) || !(world.FindHero(hurt.TargetId) is HeroState victim) || attacker.Team == victim.Team) continue;
                for (int i = 0; i < world.Structures.Length; i++)
                {
                    ref Structure structure = ref world.Structures[i];
                    if (structure.IsAlive && structure.Team == victim.Team)
                        structure.State = structure.State.SeeAllyHurt(world.Tick, structure.Place, attacker.EntityId, victim.Position);
                }
                for (int i = 0; i < world.Minions.Length; i++)
                {
                    ref Minion minion = ref world.Minions[i];
                    if (minion.IsAlive && minion.Team == victim.Team)
                        minion.State = minion.State.SeeAllyHurt(world.Tick, minion.Place, attacker.EntityId, victim.Position);
                }
            }
        }
    }
}
