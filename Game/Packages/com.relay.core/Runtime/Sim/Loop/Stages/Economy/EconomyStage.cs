using System;
using System.Collections.Generic;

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

        /// <summary>This far outside its fountain a hero is no longer safe, whoever moved it (ruling R53). A shove over the edge is less.</summary>
        public const int SafeOutsideMm = 3_000;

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
                hero.SpeedBuff = null;
                hero.NextBasic = null;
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
            PayForDeaths(world, tick);
            PayForPieces(world, tick);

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

        private static void PayForDeaths(WorldState world, TickData tick)
        {
            if (tick.Deaths.Count == 0) return;
            int[] goldBefore = world.EconomyMemory.CopyGold(); // so that no price depends on who died first on this tick
            foreach (var death in tick.Deaths)
            {
                if (world.FindHero(death.VictimId) is HeroState victim) PayForHero(world, tick, death, victim, goldBefore);
                else if (death.Kind == UnitKind.Gate) PayForGate(world, tick, death);
                else if (EntityIds.IsHero(death.KillerId)) PayForLastHit(world, tick, death);
                else PayForMissedLastHit(world, tick, death);
            }
        }

        private static void PayForLastHit(WorldState world, TickData tick, in UnitDeath death)
        {
            int gold = GoldRules.LastHit(death.Kind);
            if (gold == 0) return;
            if (death.RivalId != EntityIds.None)
            {
                gold = GoldRules.SharedLastHit(death.Kind);
                Pay(world, tick, death.RivalId, gold, death.VictimId);
            }
            Pay(world, tick, death.KillerId, gold, death.VictimId);
        }

        /// <summary>Half for the nearest living enemy of the minion (ruling R78), from where all stand at the end of the tick. On ties the lowest seat.</summary>
        private static void PayForMissedLastHit(WorldState world, TickData tick, in UnitDeath death)
        {
            int gold = GoldRules.MissedLastHit(death.Kind);
            if (gold == 0) return;
            HeroState? nearest = null;
            long least = (long)GoldRules.MissedLastHitMm * GoldRules.MissedLastHitMm;
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || hero.Team == death.Team) continue;
                long distance = (hero.Position - death.Place).LengthSquared;
                if (distance > least || nearest != null && distance == least) continue;
                nearest = hero;
                least = distance;
            }
            if (nearest != null) Pay(world, tick, nearest.EntityId, gold, death.VictimId);
        }

        private static void PayForGate(WorldState world, TickData tick, in UnitDeath death)
        {
            foreach (var hero in world.Heroes)
                if (hero.Team != death.Team) Pay(world, tick, hero.EntityId, GoldRules.GateFall, death.VictimId);
        }

        /// <summary>Each quarter that a gate lost on this tick (ruling R80), whoever broke it. All of its damage is in the events, so nothing has to be remembered.</summary>
        private static void PayForPieces(WorldState world, TickData tick)
        {
            foreach (var gate in world.Structures)
            {
                if (gate.Kind != UnitKind.Gate) continue;
                int lost = 0;
                foreach (var done in tick.Events)
                    if (done.Kind == SimEventKind.Damage && done.TargetId == gate.Id) lost += done.Amount;
                int pieces = GoldRules.GatePieces(gate.State.Hp + lost, gate.State.Hp);
                if (pieces == 0) continue;

                var near = new List<int>();
                foreach (var hero in world.Heroes)
                    if (hero.IsAlive && hero.Team != gate.Team && Ranges.InRange(hero.Position, gate.Place, GoldRules.GatePieceMm)) near.Add(hero.EntityId);
                for (int i = 0; i < pieces; i++)
                    foreach (var share in GoldRules.Split(GoldRules.GatePiece, near)) Pay(world, tick, share.HeroId, share.Gold, gate.Id);
            }
        }

        private static void PayForHero(WorldState world, TickData tick, in UnitDeath death, HeroState victim, int[] goldBefore)
        {
            var memory = world.EconomyMemory;
            var contacts = memory.ContactsOf(victim.Seat);
            int taker = TakedownRules.TakerOf(world.Tick, EntityIds.IsHero(death.KillerId) ? death.KillerId : EntityIds.None, contacts);
            if (taker != EntityIds.None) Pay(world, tick, taker, PriceOf(world, victim, goldBefore), victim.EntityId);
            foreach (var share in TakedownRules.Assists(world.Tick, taker, contacts)) Pay(world, tick, share.HeroId, share.Gold, victim.EntityId);
            memory.ForgetContacts(victim.Seat);

            int returnTick = world.Tick + RespawnRules.WaitTicks(world.Tick);
            memory.SetReturnTick(victim.Seat, returnTick);
            tick.Announce(world, MatchEventKind.HeroFell, victim.EntityId, amount: returnTick);
        }

        private static int PriceOf(WorldState world, HeroState victim, int[] gold)
        {
            int own = 0, other = 0;
            foreach (var hero in world.Heroes)
                if (hero.Team == victim.Team) own += gold[hero.Seat];
                else other += gold[hero.Seat];
            return GoldRules.PriceOf(gold[victim.Seat], own, other);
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
        /// It ends early for a hero that attacks or gets too far from its fountain (ruling R53). This tick is still safe, the next one is not. The windup of an
        /// attack is longer than that, so nobody hits from safety.
        /// </summary>
        private static void EndImmunity(WorldState world, TickData tick, HeroState hero)
        {
            if (!hero.IsAlive || world.Tick >= hero.ImmuneEndTick) return;
            const long end = FountainRules.RadiusMm + SafeOutsideMm;
            bool isFar = (hero.Position - tick.Field!.Fountain(hero.Team)).LengthSquared >= end * end;
            if (isFar || HasAttacked(tick, hero)) hero.ImmuneEndTick = world.Tick;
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
