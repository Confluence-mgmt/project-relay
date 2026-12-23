using System;

namespace Relay.Sim
{
    /// <summary>
    /// Cooldowns, casts, the input buffer, dashes, and what leaves a cast (SPEC sections 04, 12 and 38).
    /// When each part runs and what it may change is in Stages.cs.
    /// </summary>
    public sealed class CastingStage : ICastingStage
    {
        /// <summary>A cast ordered in the last this many ticks of a recovery, a stun or a root waits for its end (SPEC section 04, rulings R20 and R73).</summary>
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
                    // A recall takes it away itself, if it starts.
                    if (command.Verb == Verb.AttackTarget && hero.IsBlocking) Blocks.End(world, tick, hero);
                    if (command.Verb == Verb.Move || command.Verb == Verb.AttackTarget || command.Verb == Verb.Recall) continue;
                    hero.BufferedCast = null;
                    if (AbilitySlots.Of(command.Verb) is AbilitySlot slot)
                        hasCast |= Try(world, tick, hero, new BufferedCast(command.Sequence, slot, new Vec2(command.AimXMm, command.AimYMm)), hasCast);
                }

                // A stun that came after the press refuses it at once, also in the recovery of a cast that goes on.
                if (hero.BufferedCast is BufferedCast waiting && (Braces.MayAct(hero) || hero.IsBlocking || hero.Has(StatusKind.Stun) || hero.Has(StatusKind.Taunt)))
                {
                    hero.BufferedCast = null;
                    Try(world, tick, hero, waiting, hasCast, isKept: true);
                }
            }
        }

        public void MoveDashes(WorldState world, TickData tick) => Dashes.Move(world, tick);

        /// <summary>How far this hero's cast would move it on this tick. Zero when it does not.</summary>
        internal static Vec2 StepOf(WorldState world, HeroState hero) =>
            hero.IsAlive && hero.Cast is ActiveCast cast && !cast.DashStopped && DefOf(hero, cast).Dash is DashDef dash
                ? dash.StepOn(world.Tick - cast.StartTick, cast.Aim)
                : default;

        public void ReleaseCasts(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || !(hero.Cast is ActiveCast cast)) continue;
                AbilityDef ability = DefOf(hero, cast);
                int castTick = world.Tick - cast.StartTick;

                if (cast.Slot == AbilitySlot.W && castTick == 12 && hero.Def.S?.Spec == "vanguard") Rules095.Taunt(world, tick, hero, cast.CastId);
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
            else if ((hero.Has(StatusKind.Stun) || hero.Has(StatusKind.Taunt)) && castTick <= ability.LastEffectTick)
            {
                if (hero.IsBlocking)
                {
                    Blocks.End(world, tick, hero);
                    return;
                }
                hero.Cast = null;
                Dashes.StopInTheAir(tick, hero, cast, ability, castTick);
                if (ability.Guard.HasValue) hero.Guard = null; // ruling R66. A guard that came at once is no part of this cast and stays
                AddEvent(world, tick, SimEventKind.CastCancelled, hero, cast.CastId, cast.Slot);
            }
            else if (hero.Has(StatusKind.Root) && ability.Dash?.MovesOn(castTick) == true) // ruling R21
            {
                Dashes.StopInTheAir(tick, hero, cast, ability, castTick);
                hero.Cast = cast.WithoutDash();
            }
        }

        /// <summary>Accepts the cast, keeps it for later, or refuses it. True when it was accepted.</summary>
        /// <param name="isKept">It is not pressed now, but was kept before.</param>
        private static bool Try(WorldState world, TickData tick, HeroState hero, BufferedCast order, bool hasCast, bool isKept = false)
        {
            AbilityDef? ability = hero.Def.Ability(order.Slot);
            if (ability == null) return Refuse(tick, hero, order, CastRefusalReason.NoAbility);
            // Being locked is no recovery, so it is never kept, whatever else the hero is doing.
            if (world.Tick < ability.UnlockTick) return Refuse(tick, hero, order, CastRefusalReason.NotReady);
            int disabledUntil = DisabledUntil(hero, order.Slot);
            if (disabledUntil > (isKept ? order.DisabledUntil : world.Tick + BufferTicks))
                return Refuse(tick, hero, order, CastRefusalReason.Disabled);

            // The same button takes the arms down again. Not at once, or a nervous double press would.
            if (hero.IsBlocking && hero.Cast!.Value.Slot == order.Slot)
            {
                if (world.Tick < hero.Abilities[(int)order.Slot].NextCastTick) return Refuse(tick, hero, order, CastRefusalReason.Busy);
                Blocks.End(world, tick, hero);
                return false;
            }

            // Between two charges the wait for the next cast counts as recovery too (ruling R20).
            AbilityState state = hero.Abilities[(int)order.Slot];
            ActiveCast? running = Braces.MayAct(hero) || hero.IsBlocking ? null : hero.Cast;
            if (running.HasValue || (disabledUntil > 0 && state.Charges > 0))
            {
                int castEnd = running is ActiveCast cast ? cast.StartTick + DefOf(hero, cast).ControlTick : 0;
                int freeTick = Math.Max(Math.Max(castEnd, disabledUntil), state.NextCastTick);
                if (world.Tick < freeTick - BufferTicks)
                    return Refuse(tick, hero, order, running.HasValue ? CastRefusalReason.Busy : CastRefusalReason.NotReady);
                hero.BufferedCast = new BufferedCast(order.Sequence, order.Slot, order.Aim, disabledUntil);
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

        /// <summary>The first tick on which no stun, and for E no root, forbids this button. 0 when none does now.</summary>
        private static int DisabledUntil(HeroState hero, AbilitySlot slot)
        {
            int end = 0;
            foreach (var status in hero.Statuses)
                if (status.Kind == StatusKind.Stun || status.Kind == StatusKind.Taunt || (status.Kind == StatusKind.Root && slot == AbilitySlot.E)) end = Math.Max(end, status.EndTick);
            return end;
        }

        private static bool Refuse(TickData tick, HeroState hero, BufferedCast order, CastRefusalReason reason)
        {
            tick.CastRefusals.Add(new CastRefusal(hero.Seat, order.Sequence, reason));
            return false;
        }

        private static void Accept(WorldState world, TickData tick, HeroState hero, BufferedCast order, AbilityDef ability)
        {
            if (hero.IsBlocking) Blocks.End(world, tick, hero);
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
            hero.Y.Slot[castId] = (int)order.Slot;
            if (order.Slot == AbilitySlot.E && hero.Def.S?.Spec == "hunter") { hero.AttackReadyTick = 0; hero.Y.TauntHits = 1; }
            if (ability.NextBasic is NextBasicDef next) hero.NextBasic = new NextBasicBuff(next.MoreRangeMm, world.Tick + next.Ticks);
            // Whatever he does ends the brace that a block has left him (ruling R72).
            hero.Cast = ability.ControlTick > 0 ? new ActiveCast(castId, order.Slot, world.Tick, aim) : (ActiveCast?)null;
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
                tick.Hits.Add(new PendingHit(cast.CastId, hero.EntityId, target.Id, strike.Damage, hero.AttackerBp, toSource: -toTarget,
                    status: strike.Status, attackerRank: hero.Rank, campBp: strike.CampBp));
            }
            AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
        }

        internal static AbilityDef DefOf(HeroState hero, ActiveCast cast) => hero.Def.Ability(cast.Slot)!;

        internal static void AddEvent(WorldState world, TickData tick, SimEventKind kind, HeroState hero, int castId, AbilitySlot slot) =>
            tick.AddEvent(world, kind, castId, hero.EntityId, EntityIds.None, (int)slot);
    }
}
