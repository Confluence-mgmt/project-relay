using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Gold, experience, fountains, death and return. When each part runs and what it may change is in Stages.cs. The numbers are in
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
                hero.Bag.EndUndo(); // before the shop is open again, now for the living
                hero.Revive();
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

        public void Trade(WorldState world, TickData tick)
        {
            foreach (var order in tick.ShopOrders)
            {
                var hero = world.Heroes[order.Seat];
                int earned = world.EconomyMemory.GoldOf(order.Seat);
                bool isOpen = IsShopOpen(hero, tick);
                var refusal = hero.Trade(bag => order.Verb switch
                {
                    Verb.Buy => bag.Buy((ItemId)order.Number, earned, isOpen),
                    Verb.Sell => bag.Sell(order.Number, isOpen),
                    Verb.UndoTrade => bag.Undo(isOpen),
                    _ => BuyNext(hero, bag, earned, isOpen, order.Number != 0),
                });
                // The blow or cast that runs now counts with it, also when it lands on this very tick.
                if (hero.Windup.HasValue || hero.Cast.HasValue) hero.Bag.EndUndo();
                if (refusal != ShopRefusal.None) tick.ShopRefusals.Add(new ShopRefused(order.Seat, order.Sequence, refusal));
            }
        }

        private static ShopRefusal BuyNext(HeroState hero, HeroBag bag, int earned, bool isOpen, bool isSwapped) =>
            hero.Def.Stats is HeroStats stats && ShopAdvice.NextFor(stats, bag, earned, isSwapped, hero.Spec.Spec) is NextPurchase next
                ? bag.Buy(next.Item, earned, isOpen)
                : ShopRefusal.NothingThere;

        private static bool IsShopOpen(HeroState hero, TickData tick) => HeroBag.IsOpen(hero.IsAlive, hero.Position, tick.Field!.Fountain(hero.Team));

        /// <summary>Whoever leaves the fountain, is hurt, casts or attacks may have had something of what he bought. The dead have not.</summary>
        private static void EndUndo(TickData tick, HeroState hero)
        {
            if (hero.Bag.UndoCount == 0) return;
            bool isOver = !IsShopOpen(hero, tick);
            foreach (var done in tick.Events)
            {
                isOver |= done.TargetId == hero.EntityId && (done.Kind == SimEventKind.Damage || done.Kind == SimEventKind.ShieldDamaged || done.Kind == SimEventKind.Executed);
                isOver |= done.SourceId == hero.EntityId && (done.Kind == SimEventKind.AttackStarted || done.Kind == SimEventKind.CastStarted);
            }
            if (isOver) hero.Bag.EndUndo();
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
                    tick.Hits.Add(new PendingHit(castId, CoreOf(world, owner), unit.Id, pulse.Damage, toSource: center - unit.Place, kind: HitKind.True, canBeBlocked: false));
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
            int[] experience = ExperienceOf(world, tick);

            int passive = GoldRules.Passive(world.Tick);
            if (passive > 0)
                foreach (var hero in world.Heroes) Pay(world, tick, hero.EntityId, passive);
            UpdateBounties(world, tick);

            // Only now, so that nothing on this tick depends on who was paid first.
            foreach (var hero in world.Heroes)
            {
                Raise(world, tick, hero, experience[hero.Seat]);
                EndImmunity(world, tick, hero);
                EndUndo(tick, hero);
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
                if (!(world.FindHero(done.SourceId) is HeroState source) || !(world.FindHero(done.TargetId) is HeroState target) || source.Team == target.Team) continue;
                world.EconomyMemory.AddContact(target.Seat, new HeroContact(source.EntityId, world.Tick, isDamage));
                NoteFight(world, source.Seat);
                NoteFight(world, target.Seat);
            }
        }

        /// <summary>For both sides: whoever hurts an enemy hero is in combat as much as the one who is hurt.</summary>
        private static void NoteFight(WorldState world, int seat)
        {
            var bounty = world.EconomyMemory.BountyOf(seat);
            bounty.OutOfCombatTick = world.Tick + BountyRules.OutOfCombatTicks;
            world.EconomyMemory.SetBounty(seat, bounty);
        }

        private static void PayForDeaths(WorldState world, TickData tick)
        {
            if (tick.Deaths.Count == 0) return;
            // So that nothing depends on who died first on this tick.
            int[] goldBefore = world.EconomyMemory.CopyGold();
            HeroBounty[] bountiesBefore = world.EconomyMemory.CopyBounties();
            foreach (var death in tick.Deaths)
            {
                if (world.FindHero(death.VictimId) is HeroState victim) PayForHero(world, tick, death, victim, goldBefore, bountiesBefore);
                else if (death.Kind == UnitKind.Gate) PayForGate(world, tick, death);
                else if (EntityIds.IsHero(death.KillerId)) PayForLastHit(world, tick, death, bountiesBefore);
                else PayForMissedLastHit(world, tick, death, bountiesBefore);
            }
        }

        private static void PayForLastHit(WorldState world, TickData tick, in UnitDeath death, HeroBounty[] bountiesBefore)
        {
            int gold = GoldRules.LastHit(death.Kind);
            if (gold == 0) return;
            if (death.RivalId != EntityIds.None)
            {
                gold = GoldRules.SharedLastHit(death.Kind);
                PayForFarm(world, tick, death.RivalId, gold, death.VictimId, bountiesBefore);
            }
            PayForFarm(world, tick, death.KillerId, gold, death.VictimId, bountiesBefore);
        }

        /// <summary>
        /// Half for the nearest living enemy of the minion (ruling R78), from where all stand at the end of the tick. On ties the lowest seat. Only if
        /// his team sees the place then, or the gold would betray a death that nobody saw (ruling R94).
        /// </summary>
        private static void PayForMissedLastHit(WorldState world, TickData tick, in UnitDeath death, HeroBounty[] bountiesBefore)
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
            if (nearest != null && TeamSight.Sees(world, tick.Sight, nearest.Team, death.Place)) PayForFarm(world, tick, nearest.EntityId, gold, death.VictimId, bountiesBefore);
        }

        private static void PayForFarm(WorldState world, TickData tick, int heroId, int gold, int forId, HeroBounty[] bountiesBefore)
        {
            Pay(world, tick, heroId, gold, forId);
            int seat = world.FindHero(heroId)!.Seat;
            AddWaiting(world, seat, BountyRules.GainFromFarm(bountiesBefore[seat].Units, gold));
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

        private static void PayForHero(WorldState world, TickData tick, in UnitDeath death, HeroState victim, int[] goldBefore, HeroBounty[] bountiesBefore)
        {
            var memory = world.EconomyMemory;
            var contacts = memory.ContactsOf(victim.Seat);
            int taker = TakedownRules.TakerOf(world.Tick, EntityIds.IsHero(death.KillerId) ? death.KillerId : EntityIds.None, contacts);
            if (taker != EntityIds.None)
            {
                int bounty = bountiesBefore[victim.Seat].Units, percent = ShutdownPercentOf(world, victim.Team, goldBefore);
                int killGold = BountyRules.KillGold(bounty, percent), given = killGold;
                tick.Takedowns.Add((victim.EntityId, taker));
                PayForTakedown(taker, killGold, BountyRules.ShutdownGold(bounty, percent));
                foreach (var share in TakedownRules.Assists(world.Tick, taker, contacts, BountyRules.AssistGold(killGold)))
                {
                    tick.Takedowns.Add((victim.EntityId, share.HeroId));
                    PayForTakedown(share.HeroId, share.Gold, 0);
                    given += share.Gold;
                }
                var left = memory.BountyOf(victim.Seat);
                left.Units = BountyRules.AfterDeath(bounty, given);
                memory.SetBounty(victim.Seat, left);
            }
            memory.ForgetContacts(victim.Seat);

            int returnTick = world.Tick + RespawnRules.WaitTicks(world.Tick);
            memory.SetReturnTick(victim.Seat, returnTick);
            tick.Announce(world, MatchEventKind.HeroFell, victim.EntityId, taker, amount: returnTick);

            void PayForTakedown(int heroId, int gold, int shutdownGold)
            {
                Pay(world, tick, heroId, gold, victim.EntityId);
                int seat = world.FindHero(heroId)!.Seat;
                AddWaiting(world, seat, BountyRules.GainFromTakedown(bountiesBefore[seat].Units, gold, shutdownGold));
            }
        }

        private static void AddWaiting(WorldState world, int seat, int units)
        {
            var bounty = world.EconomyMemory.BountyOf(seat);
            bounty.WaitingUnits += units;
            world.EconomyMemory.SetBounty(seat, bounty);
        }

        /// <summary>After all gold of the tick: who is out of combat takes in what it earned, and now and then everybody sees the new numbers.</summary>
        private static void UpdateBounties(WorldState world, TickData tick)
        {
            var memory = world.EconomyMemory;
            bool isShown = world.Tick % BountyRules.ShownEveryTicks == 0;
            foreach (var death in tick.Deaths) isShown |= death.Kind == UnitKind.Hero;
            int[] gold = isShown ? memory.CopyGold() : Array.Empty<int>();
            foreach (var hero in world.Heroes)
            {
                var bounty = memory.BountyOf(hero.Seat);
                if (world.Tick >= bounty.OutOfCombatTick)
                {
                    bounty.Units += bounty.WaitingUnits;
                    bounty.WaitingUnits = 0;
                }
                if (isShown) bounty.ShownGold = BountyRules.ShownGold(bounty.Units, ShutdownPercentOf(world, hero.Team, gold));
                memory.SetBounty(hero.Seat, bounty);
            }
        }

        private static int ShutdownPercentOf(WorldState world, Team victims, int[] gold)
        {
            int own = 0, enemy = 0;
            foreach (var hero in world.Heroes)
                if (hero.Team == victims) own += gold[hero.Seat];
                else enemy += gold[hero.Seat];
            return BountyRules.ShutdownPercent(world.Tick, own, enemy);
        }

        /// <summary>The dead are paid too.</summary>
        private static void Pay(WorldState world, TickData tick, int heroId, int gold, int forId = EntityIds.None)
        {
            world.EconomyMemory.AddGold(world.FindHero(heroId)!.Seat, gold);
            tick.Announce(world, MatchEventKind.GoldEarned, heroId, forId, gold);
        }

        /// <summary>
        /// What each seat gets for everything that died on this tick, in hundredths, from where all stand at its end and with the levels from before it. So
        /// nothing depends on who died first.
        /// </summary>
        private static int[] ExperienceOf(WorldState world, TickData tick)
        {
            var sums = new int[world.Heroes.Length];
            foreach (var death in tick.Deaths)
            {
                if (death.Kind == UnitKind.Camp)
                {
                    bool isShared = death.RivalId != EntityIds.None;
                    if (world.FindHero(death.KillerId) is HeroState killer) sums[killer.Seat] += ExperienceRules.ForCamp(isShared);
                    if (isShared) sums[world.FindHero(death.RivalId)!.Seat] += ExperienceRules.ForCamp(isShared);
                    continue;
                }
                var victim = world.FindHero(death.VictimId);
                var takers = Array.ConvertAll(world.Heroes, h => new ExperienceTaker(h.EntityId, h.Team, h.Position, h.IsAlive, h.Level,
                    hasPart: victim == null ? h.EntityId == death.KillerId : tick.HadPart(victim.EntityId, h.EntityId)));
                foreach (var share in victim == null
                    ? ExperienceRules.ForMinion(death.Kind, death.Team!.Value, death.Place, takers)
                    : ExperienceRules.ForHero(victim.Level, victim.Team, death.Place, takers))
                    sums[world.FindHero(share.HeroId)!.Seat] += share.Hundredths;
            }
            return sums;
        }

        /// <summary>The dead go up too, and stay dead. Whoever lives gets a little health back each second.</summary>
        private static void Raise(WorldState world, TickData tick, HeroState hero, int experience)
        {
            if (hero.Gain(experience) > 0) tick.Announce(world, MatchEventKind.LevelReached, hero.EntityId, amount: hero.Level);
            if (hero.IsAlive && world.Tick % Simulation.TicksPerSecond == 0) hero.Hp = Math.Min(hero.MaxHp, hero.Hp + StatTable.HealthPerSecond);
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
