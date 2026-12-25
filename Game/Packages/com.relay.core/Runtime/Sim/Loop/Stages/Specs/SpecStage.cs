using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The choices of the match, and what specs and items do besides hits. The rules are in <see cref="ChoiceState"/>, <see cref="SpecChoice"/> and <see cref="SpecRules"/>.
    /// What they do to a hit is in <see cref="CombatStage"/>.
    /// </summary>
    public sealed class SpecStage : ISpecStage
    {
        public void Choose(WorldState world, TickData tick)
        {
            // Most of the match there is nothing to do here, and then nothing has to be made.
            if (tick.ChoiceCommands.Count == 0 && !IsDue(world)) return;
            var choices = world.Choices.Advance(world.Tick).Next;
            foreach (var stamped in tick.ChoiceCommands)
            {
                Command command = stamped.Command;
                var turn = choices.Pick(world.Tick, command.Seat, NodeOf(choices, command));
                choices = turn.Next;
                if (turn.Refusal != ChoiceRefusal.None) tick.ChoiceRefusals.Add(new ChoiceRefused(command.Seat, command.Sequence, turn.Refusal));
            }
            foreach (var hero in world.Heroes)
            {
                // On the tick on which a cast gives control back it is over, though the casts have not looked yet.
                bool isCasting = hero.IsAlive && hero.Cast is ActiveCast cast && world.Tick - cast.StartTick < CastingStage.DefOf(hero, cast).ControlTick;
                var turn = SpecChoice.Apply(choices, world.Tick, hero.Seat, isCasting);
                choices = turn.Next;
                if (turn.Events.Count > 0 && hero.Kit.Stats is HeroStats stats)
                {
                    hero.Cast = null;
                    hero.Take(SpecChoice.Of(stats, choices.Of(hero.Seat).Active), world.Tick);
                }
            }
            world.Choices = choices;
        }

        /// <summary>A time is up for somebody, or somebody still plays without what he has.</summary>
        private static bool IsDue(WorldState world)
        {
            if (world.Tick < ChoiceClock.DeadlineTick(ChoiceTier.Branch)) return false;
            var now = world.Tick < ChoiceClock.DeadlineTick(ChoiceTier.Upgrade) ? ChoiceTier.Branch : ChoiceTier.Upgrade;
            for (int seat = 0; seat < WorldState.SeatCount; seat++)
                if (!(world.Choices.Of(seat).Active is ChoiceNode active) || active.Tier < now) return true;
            return false;
        }

        /// <summary>1 and 2 are the specs, 3 and 4 the upgrades of the one he has.</summary>
        private static ChoiceNode NodeOf(ChoiceState choices, Command command)
        {
            var side = command.TargetId % 2 == 1 ? ChoiceSide.Left : ChoiceSide.Right;
            return command.TargetId <= 2 ? new ChoiceNode(side) : new ChoiceNode(choices.Of(command.Seat).Picked?.Branch ?? ChoiceSide.Left, side);
        }

        public void Taunt(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                int by = hero.Memory.TauntedBy(world.Tick);
                if (by == EntityIds.None) continue;
                var braum = world.FindHero(by)!;
                if (!hero.IsAlive || !braum.IsAlive || !world.TryFind(by, out UnitInfo seen) || !TeamSight.Sees(world, tick.Sight, hero.Team, seen))
                {
                    hero.Memory.EndTaunt();
                    hero.Statuses = Array.FindAll(hero.Statuses, s => s.Kind != StatusKind.Taunt);
                    continue;
                }
                hero.Order = OrderKind.Attack;
                hero.OrderTargetId = by;
                hero.LostTargetId = EntityIds.None;
                hero.WaitingClaim = null;
            }
        }

        public void Run(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || hero.Spec.Upgrade != UpgradeId.BloodTrail || !(hero.MoveGoal is Vec2 goal) || !Direction.TryFrom(goal - hero.Position, out Direction way)) continue;
                var seen = new List<(int, Vec2)>();
                foreach (var foe in world.Heroes)
                    if (foe.IsAlive && foe.Team != hero.Team && world.TryFind(foe.EntityId, out UnitInfo unit) && TeamSight.Sees(world, tick.Sight, hero.Team, unit)) seen.Add((foe.EntityId, foe.Position));
                int more = SpecRules.TrailSpeedBp(hero.ForSpecs!.Value, hero.Position, way, seen);
                // The strongest counts. This one is over with the tick.
                if (more > (hero.SpeedBuff?.BonusBp ?? 0)) hero.SpeedBuff = new SpeedBuff(more, world.Tick + 1);
            }
        }

        /// <summary>His voice, on this tick of his W, if the shield is still up.</summary>
        internal static void Shout(WorldState world, TickData tick, HeroState braum, ActiveCast cast)
        {
            var enemies = new List<ShoutTarget>();
            foreach (var foe in world.Heroes)
                if (foe.Team != braum.Team && foe.ForSpecs is SpecHero hears) enemies.Add(new ShoutTarget(hears, foe.Position, foe.IsAlive && world.Tick >= foe.ImmuneEndTick));
            var done = SpecRules.Shout(world.Tick, braum.ForSpecs!.Value, braum.Position, enemies);
            CastingStage.AddEvent(world, tick, SimEventKind.CastReleased, braum, cast.CastId, cast.Slot);
            foreach (int id in done.Taunted)
            {
                var foe = world.FindHero(id)!;
                int ticks = StatFormulas.HeldTicks(SpecTable.TauntTicks, foe.Sheet![StatKind.Tenacity]);
                // The memory says who it is, and this one that he is held and for how long, for everything that asks for statuses.
                foe.Statuses = Array.FindAll(foe.Statuses, s => s.Kind != StatusKind.Taunt);
                HeroEffects.AddStatus(foe, new Status(StatusKind.Taunt, braum.EntityId, 0, world.Tick + ticks + 1));
                tick.AddEvent(world, SimEventKind.StatusApplied, cast.CastId, braum.EntityId, id, (int)StatusKind.Taunt);
            }
            if (done.Shield > 0) HeroEffects.GiveShield(world, tick, braum, cast.CastId, braum.EntityId, done.Shield, done.ShieldTicks);
            if (done.Shield > 0) HeroEffects.Help(world, braum, braum);
        }

        public void Settle(WorldState world, TickData tick)
        {
            bool hasFallen = false;
            foreach (var death in tick.Deaths) hasFallen |= death.Kind == UnitKind.Hero;
            if (!hasFallen) return;
            foreach (var hero in world.Heroes)
            {
                if (!(hero.ForSpecs is SpecHero me)) continue;
                var fallen = new List<int>();
                foreach (var part in tick.Takedowns) if (part.HeroId == hero.EntityId) fallen.Add(part.VictimId);
                bool hasDied = tick.Deaths.Exists(d => d.VictimId == hero.EntityId);
                if (hero.IsAlive)
                {
                    foreach (int id in fallen)
                    {
                        var gift = SpecRules.Takedown(me, id, world.Tick);
                        if (gift.ResetsQ) hero.Refill(AbilitySlot.Q);
                        if (gift.ResetsE) hero.Refill(AbilitySlot.E);
                    }
                    if (fallen.Count > 0)
                    {
                        var night = PassiveRules.Takedown(hero.Owned);
                        if (night.ResetsE) hero.Refill(AbilitySlot.E);
                        if (night.Speed.Amount > 0) HeroEffects.Hurry(hero, night.Speed.Amount, world.Tick + night.Speed.Ticks);
                    }
                }
                SpecRules.EndTick(me, fallen, hasDied);
            }
        }
    }
}
