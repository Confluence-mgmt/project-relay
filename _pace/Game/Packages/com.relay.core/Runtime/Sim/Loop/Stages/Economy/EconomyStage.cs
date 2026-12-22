using System;

namespace Relay.Sim
{
    /// <summary>
    /// Gold, ranks, fountains, death and return. When each part runs and what it may change is in Stages.cs. The numbers are in
    /// Sim/Match and <see cref="FountainRules"/>.
    /// </summary>
    public sealed class EconomyStage : IEconomyStage
    {
        /// <summary>2 s in which nothing hurts a hero that came back (SPEC section 07).</summary>
        public const int ImmuneTicks = 2 * Simulation.TicksPerSecond;

        /// <summary>In a crowd a push can leave a gap. More than enough for that.</summary>
        private const int PushedApartMm = 500;

        public void ReturnHeroes(WorldState world, TickData tick)
        {
            var memory = world.EconomyMemory;
            foreach (var hero in world.Heroes)
            {
                int returnTick = memory.ReturnTickOf(hero.Seat);
                if (hero.IsAlive || returnTick == 0 || world.Tick < returnTick) continue;

                memory.SetReturnTick(hero.Seat, 0);
                hero.Hp = hero.MaxHp;
                hero.Shields = Array.Empty<Shield>();
                hero.Statuses = Array.Empty<Status>();
                hero.DamageBuff = null;
                hero.BrushRevealEndTick = 0;
                hero.ImmuneEndTick = world.Tick + ImmuneTicks;
                hero.Facing = Crossroads.StartFacingOf(hero.Seat);
                tick.Teleport(hero, Crossroads.SpawnOf(hero.Seat));
                tick.Announce(world, MatchEventKind.Spawned, hero.EntityId, place: hero.Position, team: hero.Team);
            }
        }

        public void RunFountains(WorldState world, TickData tick)
        {
            if (!FountainRules.ActsOn(world.Tick)) return;
            RunFountain(world, tick, Team.Blue);
            RunFountain(world, tick, Team.Red);
        }

        private static void RunFountain(WorldState world, TickData tick, Team owner)
        {
            Vec2 center = tick.Field!.Fountain(owner);
            int castId = 0;
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitInfo unit = world.UnitAt(i);
                if (!unit.IsAlive || unit.IsStructure || !(unit.Team is Team team)) continue;

                var pulse = FountainRules.At(world.Tick, owner, center, new LaneUnit(unit.Id, unit.Kind, team, unit.Place), unit.Hp, unit.MaxHp);
                if (pulse.Damage > 0)
                {
                    if (castId == 0) castId = world.TakeCastId(); // one pulse is one attack, whoever stands in it
                    tick.Hits.Add(new PendingHit(castId, CoreOf(world, owner), unit.Id, pulse.Damage, toSource: center - unit.Place, canBeBlocked: false));
                }
                else if (pulse.Heal > 0 && world.FindHero(unit.Id) is HeroState hero)
                {
                    hero.Hp += pulse.Heal;
                    tick.Announce(world, MatchEventKind.Healed, unit.Id, CoreOf(world, owner), pulse.Heal);
                }
            }
        }

        private static int CoreOf(WorldState world, Team team)
        {
            for (int i = 0; i < world.Structures.Length; i++)
                if (world.Structures[i].Kind == UnitKind.Core && world.Structures[i].Team == team) return world.Structures[i].Id;
            throw new InvalidOperationException("Each team has one core.");
        }

        public void Settle(WorldState world, TickData tick)
        {
            NoteContacts(world, tick);
            foreach (var death in tick.Deaths) PayFor(world, tick, death);

            Marks(world,tick);
            int passive = GoldRules.Passive(world.Tick);
            if (passive > 0)
                foreach (var hero in world.Heroes) Pay(world, tick, hero.EntityId, passive);

            // Only now, so that nothing on this tick depends on who was paid first.
            foreach (var hero in world.Heroes)
            {
                RaiseRank(world, tick, hero);
                EndImmunity(world, tick, hero);
            }
        }

        /// <summary>
        /// Remembers who hurt or controlled whom. A push that comes with no damage has no event, but no hero has one. What a guard
        /// blocked does not count.
        /// </summary>
        private static void NoteContacts(WorldState world, TickData tick)
        {
            foreach (var done in tick.Events)
            {
                bool isDamage = done.Kind == SimEventKind.Damage || done.Kind == SimEventKind.ShieldDamaged || done.Kind == SimEventKind.Executed;
                if (!isDamage && done.Kind != SimEventKind.StatusApplied) continue;
                // Who gives a friend something is no enemy.
                if (world.FindHero(done.SourceId) is HeroState source && world.FindHero(done.TargetId) is HeroState target && source.Team != target.Team)
                    world.EconomyMemory.AddContact(target.Seat, new HeroContact(source.EntityId, world.Tick, isDamage));
            }
        }

        private static void Marks(WorldState world, TickData tick) {
            if (Tune.MarkLocal==0) return;
            foreach (var s in world.Structures) { if (s.Kind!=UnitKind.Gate) continue; int i=s.Id-EntityIds.FirstStructure;
              int broken = s.State.Hp==0?4 : (Tune.GateHp-s.State.Hp)/(Tune.GateHp/4); 
              while (Tune.GateMark[i]<broken) { int m=++Tune.GateMark[i];
                if (m==4) { foreach (var h in world.Heroes) if (h.Team!=s.Team) { Pay(world,tick,h.EntityId,Tune.MarkLast,s.Id); Tune.GoldGates+=Tune.MarkLast; } }
                else { var near=new System.Collections.Generic.List<HeroState>(); foreach (var h in world.Heroes) if (h.Team!=s.Team&&h.IsAlive&&(h.Position-s.Place).LengthSquared<=12_000L*12_000) near.Add(h);
                  foreach (var h in near) { Pay(world,tick,h.EntityId,Tune.MarkLocal/near.Count,s.Id); Tune.GoldGates+=Tune.MarkLocal/near.Count; } } } }
        }
        private static void PayFor(WorldState world, TickData tick, in UnitDeath death)
        {
            if (world.FindHero(death.VictimId) is HeroState victim)
            {
                PayForHero(world, tick, death, victim);
                return;
            }
            int gold = GoldRules.LastHit(death.Kind);
            if (gold!=0 && Tune.HalfMiss && death.Team is Team lost && !EntityIds.IsHero(death.KillerId)) {
                HeroState? best=null; long bd=10_000L*10_000;
                foreach (var h in world.Heroes) { long d=(h.Position-death.Place).LengthSquared; if (h.IsAlive && h.Team!=lost && d<=bd) {best=h;bd=d;} }
                if (best!=null) { Pay(world,tick,best.EntityId,gold/2,death.VictimId); Tune.GoldHalf+=gold/2; } return; }
            if (gold == 0 || !EntityIds.IsHero(death.KillerId)) return;
            if (death.RivalId != EntityIds.None)
            {
                gold = GoldRules.SharedLastHit(death.Kind);
                Pay(world, tick, death.RivalId, gold, death.VictimId);
            }
            Pay(world, tick, death.KillerId, gold, death.VictimId);
        }

        private static void PayForHero(WorldState world, TickData tick, in UnitDeath death, HeroState victim)
        {
            var memory = world.EconomyMemory;
            var contacts = memory.ContactsOf(victim.Seat);
            int taker = TakedownRules.TakerOf(world.Tick, EntityIds.IsHero(death.KillerId) ? death.KillerId : EntityIds.None, contacts);
            int price=GoldRules.LastHit(UnitKind.Hero);
            if (Tune.Price) { int own=0, foe=0; foreach (var h in world.Heroes) { if (h.Team==victim.Team) own+=memory.GoldOf(h.Seat); else foe+=memory.GoldOf(h.Seat);} 
               int lead=memory.GoldOf(victim.Seat)-foe/3, team=own-foe; int b = lead>0 ? Math.Max(0,Math.Min(lead,team))/Tune.PriceDiv : lead/Tune.PriceDiv;
               price=Math.Max(Tune.PriceMin,Math.Min(Tune.PriceMax,price+b)); Tune.GoldBounty+=Math.Max(0,price-120); }
            if (taker != EntityIds.None) Pay(world, tick, taker, price, victim.EntityId);
            foreach (var share in TakedownRules.Assists(world.Tick, taker, contacts)) Pay(world, tick, share.HeroId, share.Gold, victim.EntityId);
            memory.ForgetContacts(victim.Seat);

            int returnTick = world.Tick + RespawnRules.WaitTicks(world.Tick);
            memory.SetReturnTick(victim.Seat, returnTick);
            tick.Announce(world, MatchEventKind.HeroFell, victim.EntityId, amount: returnTick);
        }

        /// <summary>The dead are paid too.</summary>
        private static void Pay(WorldState world, TickData tick, int heroId, int gold, int forId = EntityIds.None)
        {
            world.EconomyMemory.AddGold(world.FindHero(heroId)!.Seat, gold);
            tick.Announce(world, MatchEventKind.GoldEarned, heroId, forId, gold);
        }

        private static void RaiseRank(WorldState world, TickData tick, HeroState hero)
        {
            int rank = RankRules.RankOf(world.EconomyMemory.GoldOf(hero.Seat));
            if (rank <= hero.Rank) return;
            hero.Hp = RankRules.HpAfterRankChange(hero.Hp, hero.Rank, rank);
            hero.Rank = rank;
            tick.Announce(world, MatchEventKind.RankReached, hero.EntityId, amount: rank);
        }

        /// <summary>
        /// It ends early for a hero that attacks or leaves the fountain by itself (ruling R53). This tick is still safe, the next one is not. The windup of an
        /// attack is longer than that, so nobody hits from safety.
        /// </summary>
        private static void EndImmunity(WorldState world, TickData tick, HeroState hero)
        {
            if (!hero.IsAlive || world.Tick >= hero.ImmuneEndTick) return;
            if (HasAttacked(tick, hero) || HasLeft(world, tick, hero)) hero.ImmuneEndTick = world.Tick;
        }

        /// <summary>
        /// It is outside, and its own walk or dash of this tick led out or further away. Whom an enemy shoved out has not left, until he goes on by himself.
        /// </summary>
        private static bool HasLeft(WorldState world, TickData tick, HeroState hero)
        {
            Vec2 center = tick.Field!.Fountain(hero.Team), start = tick.StartPositions[hero.Seat];
            if (Ranges.InRange(center, hero.Position, FountainRules.RadiusMm)) return false;
            Vec2 own = OwnStep(world, hero, start);
            return !Ranges.InRange(center, own, FountainRules.RadiusMm) && (own - center).LengthSquared > (start - center).LengthSquared;
        }

        /// <summary>Where its own walk or dash of this tick would have taken it from here, had nobody pushed it.</summary>
        private static Vec2 OwnStep(WorldState world, HeroState hero, Vec2 start)
        {
            if (!CanHaveBeenPushed(world, hero)) return hero.Position;
            if (hero.Cast is ActiveCast cast && hero.Def.Ability(cast.Slot)?.Dash is DashDef dash && dash.MovesOn(world.Tick - cast.StartTick))
                return start + dash.StepOn(world.Tick - cast.StartTick, cast.Aim);
            // Movement forgets the goal on arrival. With someone this near, that last step counts as a push, in his favour.
            if (!(hero.MoveGoal is Vec2 goal) || !hero.CanWalk) return start;
            Vec2 way = (hero.Route.Length > 0 ? hero.Route[0] : goal) - start;
            int step = HeroEffects.WalkingSpeed(hero) / Simulation.TicksPerSecond;
            return Direction.TryFrom(way, out Direction toward) && !Ranges.InRange(default, way, step) ? start + toward.Offset(step) : start + way;
        }

        /// <summary>Only bodies push who is immune, and after that they still stand next to each other.</summary>
        private static bool CanHaveBeenPushed(WorldState world, HeroState hero)
        {
            foreach (var other in world.Heroes)
                if (other != hero && other.IsAlive && Ranges.InRange(hero.Position, other.Position, hero.Def.RadiusMm + other.Def.RadiusMm + PushedApartMm)) return true;
            return false;
        }

        /// <summary>It started a basic, or an ability that hurts. A guard or a dash is no attack.</summary>
        private static bool HasAttacked(TickData tick, HeroState hero)
        {
            foreach (var started in tick.Events)
            {
                if (started.SourceId != hero.EntityId) continue;
                if (started.Kind == SimEventKind.AttackStarted) return true;
                if (started.Kind != SimEventKind.CastStarted || !(hero.Def.Ability((AbilitySlot)started.Amount) is AbilityDef ability)) continue;
                if (ability.Strikes.HasValue || ability.Finisher.HasValue || ability.Shot.HasValue) return true;
            }
            return false;
        }
    }
}
