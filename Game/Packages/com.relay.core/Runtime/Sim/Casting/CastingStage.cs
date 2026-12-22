using System;

namespace Relay.Sim
{
    /// <summary>
    /// Cooldowns, casts, the input buffer, dashes, and what leaves a cast (SPEC sections 04, 12 and 38).
    /// When each part runs and what it may change is in Stages.cs.
    /// </summary>
    public sealed class CastingStage : ICastingStage
    {
        /// <summary>A cast ordered in the last this many ticks of a recovery waits for its end (SPEC section 04, ruling R20).</summary>
        public const int BufferTicks = 4;

        public void StartCasts(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                ReturnCharges(hero, world.Tick);
                if (!hero.IsAlive) continue;

                UpdateCast(world, tick, hero);
                bool hasCast = false; // on this tick. An instant cast leaves no other trace.
                foreach (var stamped in tick.Commands)
                {
                    Command command = stamped.Command;
                    if (command.Seat != hero.Seat) continue;
                    // A click to walk or attack keeps the cast that waits. Everything else takes its place (ruling R38).
                    if (command.Verb == Verb.Move || command.Verb == Verb.AttackTarget) continue;
                    hero.BufferedCast = null;
                    if (AbilitySlots.Of(command.Verb) is AbilitySlot slot)
                        hasCast |= Try(world, tick, hero, new BufferedCast(command.Sequence, slot, new Vec2(command.AimXMm, command.AimYMm)), hasCast);
                }

                // A stun refuses it at once, also in the recovery of a cast that goes on.
                if (hero.BufferedCast is BufferedCast waiting && (!hero.Cast.HasValue || hero.Has(StatusKind.Stun)))
                {
                    hero.BufferedCast = null;
                    Try(world, tick, hero, waiting, hasCast);
                }
            }
        }

        public void MoveDashes(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || !(hero.Cast is ActiveCast cast) || cast.DashStopped) continue;
                if (!(DefOf(hero, cast).Dash is DashDef dash)) continue;
                Vec2 step = dash.StepOn(world.Tick - cast.StartTick, cast.Aim);
                if (step == default) continue;
                Vec2 wanted = hero.Position + step;
                hero.Position = tick.Terrain.StopOf(hero.Position, wanted, hero.Def.RadiusMm);
                if (hero.Position != wanted) hero.Cast = cast.WithoutDash(); // even if someone pushes the hero clear again
            }
        }

        public void ReleaseCasts(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || !(hero.Cast is ActiveCast cast)) continue;
                AbilityDef ability = DefOf(hero, cast);
                int castTick = world.Tick - cast.StartTick;

                if (ability.Strikes is StrikeDef strikes && strikes.LandsOn(castTick)) Strike(world, tick, hero, cast, strikes);
                if (ability.Finisher is StrikeDef finisher && finisher.LandsOn(castTick)) Strike(world, tick, hero, cast, finisher);
                if (ability.Shot is ShotDef shot && shot.ReleaseTick == castTick)
                {
                    world.FireShot(hero, cast.CastId, shot);
                    AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
                }
            }
        }

        private static void ReturnCharges(HeroState hero, int now)
        {
            for (int slot = 0; slot < hero.Abilities.Length; slot++)
            {
                if (!(hero.Def.Ability((AbilitySlot)slot) is AbilityDef ability)) continue;
                AbilityState state = hero.Abilities[slot];
                while (state.NextChargeTick != 0 && state.NextChargeTick <= now)
                {
                    int charges = state.Charges + 1;
                    int next = charges < ability.Charges ? state.NextChargeTick + ability.CooldownTicks : 0;
                    state = new AbilityState(charges, next, state.NextCastTick);
                }
                hero.Abilities[slot] = state;
            }
        }

        private static void UpdateCast(WorldState world, TickData tick, HeroState hero)
        {
            if (!(hero.Cast is ActiveCast cast)) return;
            AbilityDef ability = DefOf(hero, cast);
            int castTick = world.Tick - cast.StartTick;

            if (castTick >= ability.ControlTick)
            {
                hero.Cast = null;
            }
            else if (hero.Has(StatusKind.Stun) && castTick <= ability.LastEffectTick)
            {
                hero.Cast = null;
                AddEvent(world, tick, SimEventKind.CastCancelled, hero, cast.CastId, cast.Slot);
            }
            else if (hero.Has(StatusKind.Root) && ability.Dash?.MovesOn(castTick) == true) // ruling R21
            {
                hero.Cast = cast.WithoutDash();
            }
        }

        /// <summary>Accepts the cast, keeps it for later, or refuses it. True when it was accepted.</summary>
        private static bool Try(WorldState world, TickData tick, HeroState hero, BufferedCast order, bool hasCast)
        {
            AbilityDef? ability = hero.Def.Ability(order.Slot);
            if (ability == null) return Refuse(tick, hero, order, CastRefusalReason.NoAbility);
            // Being locked is no recovery, so it is never kept, whatever else the hero is doing.
            if (world.Tick < ability.UnlockTick) return Refuse(tick, hero, order, CastRefusalReason.NotReady);
            if (hero.Has(StatusKind.Stun) || (order.Slot == AbilitySlot.E && hero.Has(StatusKind.Root)))
                return Refuse(tick, hero, order, CastRefusalReason.Disabled);

            // Between two charges the wait for the next cast counts as recovery too (ruling R20).
            AbilityState state = hero.Abilities[(int)order.Slot];
            if (hero.Cast is ActiveCast running)
            {
                int freeTick = Math.Max(running.StartTick + DefOf(hero, running).ControlTick, state.NextCastTick);
                if (world.Tick < freeTick - BufferTicks) return Refuse(tick, hero, order, CastRefusalReason.Busy);
                hero.BufferedCast = order;
                return false;
            }
            if (hasCast || (hero.Windup.HasValue && !ability.Guard.HasValue))
                return Refuse(tick, hero, order, CastRefusalReason.Busy);

            if (state.Charges == 0 || world.Tick < state.NextCastTick - BufferTicks)
                return Refuse(tick, hero, order, CastRefusalReason.NotReady);
            if (world.Tick < state.NextCastTick)
            {
                hero.BufferedCast = order;
                return false;
            }

            Accept(world, tick, hero, order, ability);
            return true;
        }

        private static bool Refuse(TickData tick, HeroState hero, BufferedCast order, CastRefusalReason reason)
        {
            tick.CastRefusals.Add(new CastRefusal(hero.Seat, order.Sequence, reason));
            return false;
        }

        private static void Accept(WorldState world, TickData tick, HeroState hero, BufferedCast order, AbilityDef ability)
        {
            int castId = world.TakeCastId();
            AbilityState state = hero.Abilities[(int)order.Slot];
            // Charges come back one after another, so a count that already runs goes on.
            int nextCharge = state.NextChargeTick != 0 ? state.NextChargeTick : world.Tick + ability.CooldownTicks;
            hero.Abilities[(int)order.Slot] = new AbilityState(state.Charges - 1, nextCharge, world.Tick + ability.TicksBetweenCasts);

            if (Direction.TryFrom(order.Aim, out Direction aim)) hero.Facing = aim;
            else aim = hero.Facing;

            if (ability.Guard is GuardDef guard)
            {
                if (hero.Windup is AttackWindup windup)
                {
                    hero.Windup = null;
                    tick.AddEvent(world, SimEventKind.AttackCancelled, windup.CastId, hero.EntityId, windup.TargetId);
                }
                hero.Guard = new GuardWindow(world.Tick + guard.WindowTicks, aim);
            }
            if (ability.ControlTick > 0) hero.Cast = new ActiveCast(castId, order.Slot, world.Tick, aim);
            AddEvent(world, tick, SimEventKind.CastStarted, hero, castId, order.Slot);
        }

        private static void Strike(WorldState world, TickData tick, HeroState hero, ActiveCast cast, StrikeDef strike)
        {
            // Everyone hostile, lowest id first. Abilities do nothing to structures (SPEC section 05).
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitInfo target = world.UnitAt(i);
                if (!target.IsAlive || !target.IsHostileTo(hero.Team) || target.IsStructure) continue;
                Vec2 toTarget = target.Place - hero.Position;
                if (!Ranges.InRange(hero.Position, target.Place, strike.RangeMm)) continue;
                if (!Angles.WithinHalfAngle(cast.Aim, toTarget, strike.HalfAngleDegrees)) continue;
                tick.Hits.Add(new PendingHit(cast.CastId, hero.EntityId, target.Id, strike.Damage, hero.AttackerBp, toSource: -toTarget, attackerRank: hero.Rank));
            }
            AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
        }

        private static AbilityDef DefOf(HeroState hero, ActiveCast cast) => hero.Def.Ability(cast.Slot)!;

        private static void AddEvent(WorldState world, TickData tick, SimEventKind kind, HeroState hero, int castId, AbilitySlot slot) =>
            tick.AddEvent(world, kind, castId, hero.EntityId, EntityIds.None, (int)slot);
    }
}
