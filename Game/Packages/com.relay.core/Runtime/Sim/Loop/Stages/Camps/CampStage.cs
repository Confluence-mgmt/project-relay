using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The jungle. What a camp decides is in <see cref="CampState"/> and how it walks in <see cref="CampMarch"/>. This brings the two together
    /// with everyone else on the map.
    /// </summary>
    public sealed class CampStage : ICampStage
    {
        private readonly List<CampHero> _workHeroes = new List<CampHero>();
        private readonly List<Vec2> _workTurns = new List<Vec2>();

        public void Act(WorldState world, TickData tick)
        {
            _workHeroes.Clear();
            foreach (var hero in world.Heroes) _workHeroes.Add(new CampHero(hero.EntityId, hero.Position, hero.IsAlive));

            for (int i = 0; i < world.Camps.Length; i++)
            {
                ref Camp camp = ref world.Camps[i];
                CampState before = camp.State;
                // While it is away its place is where it died, and nobody looks there.
                Vec2 place = before.IsHere ? camp.Place : before.Home;
                var turn = before.Act(world.Tick, place, _workHeroes, SightOf(world, tick, Team.Blue, place, before.Home), SightOf(world, tick, Team.Red, place, before.Home));
                camp.State = turn.Next;
                for (int e = 0; e < turn.Events.Count; e++) Do(world, tick, ref camp, turn.Events[e], tick.Field!.Camps[i].Facing, before.Tell.HasValue);

                if (turn.Walk is CampWalk walk) CampMarch.Walk(ref camp, walk, tick.Terrain, world.Tick, _workTurns);
                else if (turn.Next.Mode == CampMode.Fighting && !IsSlamming(turn.Next) && world.FindHero(turn.Next.TargetId) is HeroState target
                    && Direction.TryFrom(target.Position - camp.Place, out Direction facing)) camp.Facing = facing;
            }
        }

        /// <summary>A circle on the ground has no front, so it does not turn meanwhile.</summary>
        private static bool IsSlamming(CampState camp) => camp.Kind == CampKind.Shell && camp.Tell.HasValue;

        private static CampSight SightOf(WorldState world, TickData tick, Team team, Vec2 place, Vec2 home)
        {
            bool seesHome = TeamSight.Sees(world, tick.Sight, team, home);
            return new CampSight(place == home ? seesHome : TeamSight.Sees(world, tick.Sight, team, place), seesHome);
        }

        /// <summary>Turns what the rules say into events, hits and shots.</summary>
        /// <param name="calmFacing">Where it looks at home.</param>
        /// <param name="wasTelling">A tell was running before this tick.</param>
        private static void Do(WorldState world, TickData tick, ref Camp camp, in CampEvent what, Direction calmFacing, bool wasTelling)
        {
            switch (what.Kind)
            {
                case CampEventKind.Spawned:
                    camp.Place = camp.StartPlace = camp.State.Home;
                    camp.MoveRemainder = default;
                    camp.Facing = calmFacing;
                    camp.Path = default;
                    tick.Announce(world, MatchEventKind.Spawned, camp.Id, place: camp.Place);
                    break;
                case CampEventKind.BiteStarted:
                case CampEventKind.BoltStarted:
                    StartAttack(world, tick, ref camp, what.HeroId);
                    break;
                case CampEventKind.BiteMissed:
                    tick.AddEvent(world, SimEventKind.Miss, camp.CastId, camp.Id, what.HeroId);
                    break;
                case CampEventKind.TellStopped:
                    StopTell(world, tick, camp, wasTelling);
                    break;
                case CampEventKind.Bite:
                    Hit(world, tick, camp, what, camp.Place);
                    break;
                case CampEventKind.SlamStarted:
                    StartAttack(world, tick, ref camp, EntityIds.None);
                    tick.Announce(world, MatchEventKind.SlamStarted, camp.Id, amount: camp.State.Tell!.Value.LandTick, place: what.Place);
                    break;
                case CampEventKind.SlamLanded:
                    tick.Announce(world, MatchEventKind.SlamLanded, camp.Id, place: what.Place);
                    break;
                case CampEventKind.SlamHit:
                    Hit(world, tick, camp, what, what.Place);
                    break;
                case CampEventKind.BoltLeft:
                    var numbers = CampNumbers.Of(camp.State.Kind);
                    // It belongs to nobody, so it hits heroes of both teams.
                    world.FireShot(camp.Id, camp.CastId, null, new ShotDef(0, UnitGrowth.DamageToHero(UnitKind.Camp, what.Damage, world.Tick), CampNumbers.BoltWidthMm, numbers.ReachMm, numbers.BoltMmPerSec,
                        pierces: false, executeBelowBp: 0), what.Place, what.Direction, HitKind.Magic); // it is fire
                    break;
                case CampEventKind.GaveUp:
                    StopTell(world, tick, camp, wasTelling);
                    tick.Announce(world, MatchEventKind.CampGaveUp, camp.Id);
                    break;
                case CampEventKind.GotHome:
                    camp.Facing = calmFacing;
                    camp.Path = default;
                    tick.Announce(world, MatchEventKind.CampGotHome, camp.Id);
                    break;
                case CampEventKind.Removed:
                    StopTell(world, tick, camp, wasTelling);
                    tick.Announce(world, MatchEventKind.Removed, camp.Id);
                    break;
            }
        }

        private static void StartAttack(WorldState world, TickData tick, ref Camp camp, int targetId)
        {
            camp.CastId = world.TakeCastId();
            tick.AddEvent(world, SimEventKind.AttackStarted, camp.CastId, camp.Id, targetId);
        }

        private static void StopTell(WorldState world, TickData tick, in Camp camp, bool wasTelling)
        {
            if (wasTelling) tick.AddEvent(world, SimEventKind.AttackCancelled, camp.CastId, camp.Id, EntityIds.None);
        }

        /// <summary>A guard can block all of them, the slam too (SPEC section 38). It looks at where they come from.</summary>
        private static void Hit(WorldState world, TickData tick, in Camp camp, in CampEvent what, Vec2 from) =>
            tick.Hits.Add(new PendingHit(camp.CastId, camp.Id, what.HeroId, UnitGrowth.DamageToHero(UnitKind.Camp, what.Damage, world.Tick), toSource: from - world.FindHero(what.HeroId)!.Position));

        public void AfterHits(WorldState world, TickData tick)
        {
            foreach (var death in tick.Deaths)
            {
                if (death.Kind != UnitKind.Camp) continue;
                bool isShared = death.RivalId != EntityIds.None;
                Heal(world, tick, death.KillerId, death.VictimId, isShared);
                if (isShared) Heal(world, tick, death.RivalId, death.VictimId, isShared);
            }
        }

        private static void Heal(WorldState world, TickData tick, int heroId, int campId, bool isShared)
        {
            if (!(world.FindHero(heroId) is HeroState hero)) return;
            int before = hero.Hp;
            hero.Hp = CampNumbers.HpAfterKill(before, hero.MaxHp, isShared);
            if (hero.Hp > before) tick.Announce(world, MatchEventKind.Healed, heroId, campId, hero.Hp - before);
        }
    }
}
