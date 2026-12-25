using System;

namespace Relay.Sim
{
    /// <summary>
    /// Cooldowns, casts, the input buffer, dashes, and what leaves a cast (SPEC sections 04, 12 and 38).
    /// When each part runs and what it may change is in Stages.cs.
    /// </summary>
    public sealed class CastingStage : ICastingStage
    {
        /// <summary>
        /// A cast ordered in the last this many ticks of a stun, a root or the time between two charges waits for its end (rulings R20 and R73).
        /// Through his own running cast it waits however long that takes (<see cref="KeptCasts"/>).
        /// </summary>
        public const int BufferTicks = 4;

        public void StartCasts(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                ReturnCharges(hero, world.Tick);
                if (!hero.IsAlive) continue;
                Lances.Offer(hero, world.Tick);

                UpdateCast(world, tick, hero);
                Beacons.GoBack(world, tick, hero);
                bool hasCast = false; // on this tick. An instant cast leaves no other trace.
                foreach (var stamped in tick.Commands)
                {
                    Command command = stamped.Command;
                    if (command.Seat != hero.Seat) continue;
                    // A click to walk or attack keeps the cast that waits (ruling R38). A recall takes it away itself, if it starts.
                    if (command.Verb == Verb.AttackTarget && hero.IsBlocking) Blocks.End(world, tick, hero);
                    if (command.Verb == Verb.Move || command.Verb == Verb.AttackTarget || command.Verb == Verb.Recall) continue;
                    BufferedCast? waited = hero.BufferedCast;
                    hero.BufferedCast = null;
                    if (!(AbilitySlots.Of(command.Verb) is AbilitySlot slot)) continue;
                    int refusals = tick.CastRefusals.Count;
                    hasCast |= Try(world, tick, hero, new BufferedCast(command.Sequence, slot, new Vec2(command.AimXMm, command.AimYMm)), hasCast);
                    // A button that does nothing takes nothing away either.
                    if (tick.CastRefusals.Count > refusals) hero.BufferedCast = waited;
                }

                if (hero.BufferedCast is BufferedCast waiting)
                {
                    hero.BufferedCast = null;
                    Try(world, tick, hero, waiting, hasCast, isKept: true);
                }
            }
        }

        public void MoveDashes(WorldState world, TickData tick)
        {
            // A wall rises before anyone moves, so that whoever is put aside is pushed apart from the others on this same tick, and nobody walks into it.
            foreach (var hero in world.Heroes)
                if (hero.IsAlive && hero.Cast is ActiveCast cast && DefOf(hero, cast).Wall is WallDef wall && wall.RiseTick == world.Tick - cast.StartTick)
                    Ramparts.Rise(world, tick, hero, cast, wall);
            Ramparts.MakeRoom(world, tick);
            Leaps.Follow(world, tick);
            Dashes.Move(world, tick);
        }

        /// <summary>How far this hero's cast would move it on this tick. Zero when it does not.</summary>
        internal static Vec2 StepOf(WorldState world, HeroState hero) =>
            hero.IsAlive && hero.Cast is ActiveCast cast && !cast.DashStopped && DefOf(hero, cast).Dash is DashDef dash
                ? DefOf(hero, cast).Leap.HasValue ? Leaps.StepOn(world, hero, dash, world.Tick - cast.StartTick) : dash.StepOn(world.Tick - cast.StartTick, cast.Aim)
                : default;

        public void ReleaseCasts(WorldState world, TickData tick)
        {
            Resonances.Beat(world, tick);
            Songs.Echo(world, tick);
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || !(hero.Cast is ActiveCast cast)) continue;
                AbilityDef ability = DefOf(hero, cast);
                int castTick = world.Tick - cast.StartTick;

                if (ability.Strikes is StrikeDef strikes && strikes.LandsOn(castTick)) Strike(world, tick, hero, cast, strikes);
                if (ability.Finisher is StrikeDef finisher && finisher.LandsOn(castTick)) Strike(world, tick, hero, cast, finisher);
                if (ability.Leap is LeapDef leap) Leaps.Land(world, tick, hero, cast, ability.Dash!.Value, leap, castTick);
                if (ability.Echo is EchoDef echo && echo.LandTick == castTick) Echoes.Land(world, tick, hero, cast, echo);
                if (ability.Beacon?.RiseTick == castTick || ability.Resonance?.StartTick == castTick) AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
                if (ability.Shot is ShotDef shot && shot.ReleaseTick == castTick)
                {
                    world.FireShot(hero, cast.CastId, shot);
                    AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
                }
                if (ability.Area is AreaDef area && area.ReleaseTick == castTick)
                {
                    GroundAreas.Release(world, hero, cast.CastId);
                    AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
                }
                if (hero.Spec.Spec == SpecId.Vanguard && cast.Slot == AbilitySlot.W && castTick == SpecTable.ShoutTick) SpecStage.Shout(world, tick, hero, cast);
            }
            GroundAreas.Work(world, tick);
        }

        private static void ReturnCharges(HeroState hero, int now)
        {
            for (int slot = 0; slot < hero.Abilities.Length; slot++)
            {
                if (!(hero.Def.Ability((AbilitySlot)slot) is AbilityDef ability)) continue;
                AbilityState state = hero.Abilities[slot];
                while (state.NextChargeTick != 0 && state.NextChargeTick <= now)
                {
                    int charges = Math.Min(state.Charges + 1, ability.Charges);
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
            else if (hero.IsStunned && castTick <= ability.LastEffectTick)
            {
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
            if (hero.Abilities[(int)order.Slot].IsLocked) return Refuse(tick, hero, order, CastRefusalReason.NotReady);
            // The same button takes the arms down again. Not at once, or a nervous double press would.
            if (hero.IsBlocking && hero.Cast!.Value.Slot == order.Slot)
            {
                if (world.Tick < hero.Abilities[(int)order.Slot].NextCastTick) return Refuse(tick, hero, order, CastRefusalReason.Busy);
                Blocks.End(world, tick, hero);
                return false;
            }

            Beacon? beacon = Beacons.Of(world, hero, order.Slot);
            AbilityState state = Beacons.ButtonOf(hero.Abilities[(int)order.Slot], beacon.HasValue);
            // It waited for the jump, and the beacon is gone. It does not become a new one seconds later.
            if (isKept && Beacons.HasSecondPress(ability) && state.Charges == 0 && state.NextChargeTick > world.Tick + BufferTicks) return Refuse(tick, hero, order, CastRefusalReason.NotReady);
            int heldUntil = hero.Cast is ActiveCast cast ? KeptCasts.HeldUntil(hero.Def, cast.Slot, cast.StartTick) : 0;
            int stunnedUntil = Math.Max(EndOf(hero, StatusKind.Stun), EndOf(hero, StatusKind.Taunt));
            int disabledUntil = order.Slot == AbilitySlot.E ? Math.Max(stunnedUntil, EndOf(hero, StatusKind.Root)) : stunnedUntil;
            CastRefusalReason? why = isKept
                ? KeptCasts.WhyNoLonger(order.DisabledUntil, heldUntil, stunnedUntil, disabledUntil)
                : KeptCasts.WhyNot(world.Tick, heldUntil, disabledUntil, state);
            if (why.HasValue) return Refuse(tick, hero, order, why.Value);
            // Said at the press: it must not take the place of the leap that waits and would make it possible.
            if (ability.Echo.HasValue && !hero.Trail.HasValue) return Refuse(tick, hero, order, CastRefusalReason.NoTrail);

            // One cast on a tick. The second of two buttons comes on the next one.
            if (hasCast || world.Tick < KeptCasts.FreeAt(heldUntil, disabledUntil, state))
            {
                hero.BufferedCast = isKept ? order : new BufferedCast(order.Sequence, order.Slot, order.Aim, disabledUntil);
                return false;
            }

            // Not at the press: whoever cuts now marks someone a moment later.
            HeroState? marked = null;
            if (ability.Leap.HasValue && !Leaps.TryAim(world, tick, hero, ability.Dash!.Value, out marked)) return Refuse(tick, hero, order, CastRefusalReason.NoMark);
            if (beacon is Beacon there)
            {
                if (!Beacons.TryJump(world, tick, hero, there, order.Slot)) return Refuse(tick, hero, order, CastRefusalReason.NoRoom);
                return true;
            }

            int castId = world.TakeCastId();
            if (ability.Beacon is BeaconDef mark) world.Add(Beacons.Place(world, tick, hero, castId, order.Aim, mark));
            if (ability.Resonance is ResonanceDef field) world.Add(Resonances.Place(world, hero, castId, order.Aim, field));
            if (ability.Wall is WallDef wall)
            {
                if (!Ramparts.TryPlace(world, tick, hero, castId, order.Aim, wall, out Rampart rampart)) return Refuse(tick, hero, order, CastRefusalReason.NoRoom);
                world.Add(rampart);
            }
            if (marked != null)
            {
                Leaps.Start(hero, marked, ability.Dash!.Value, ability.Leap!.Value, world.Tick);
                if (hero.Spec.Spec == SpecId.Executioner) hero.Mark = null; // he uses it up
                order = new BufferedCast(order.Sequence, order.Slot, marked.Position - hero.Position);
            }
            if (ability.Echo is EchoDef echo) Echoes.Start(hero, echo, world.Tick);
            if (ability.Area is AreaDef area) world.Add(GroundAreas.Place(world, hero, castId, order.Aim, area));
            Accept(world, tick, hero, order, ability, castId);
            if (order.Slot == AbilitySlot.Q) Lances.Throw(hero, castId);
            if (ability.Shot?.Amount == AmountId.MiraBolt && hero.ForSpecs is SpecHero mage) SpecRules.BeganBolt(mage, castId, world.Tick);
            return true;
        }

        /// <summary>The first tick without this effect. 0 when he has none.</summary>
        private static int EndOf(HeroState hero, StatusKind kind)
        {
            int end = 0;
            foreach (var status in hero.Statuses)
                if (status.Kind == kind) end = Math.Max(end, status.EndTick);
            return end;
        }

        private static bool Refuse(TickData tick, HeroState hero, BufferedCast order, CastRefusalReason reason)
        {
            tick.CastRefusals.Add(new CastRefusal(hero.Seat, order.Sequence, reason));
            return false;
        }

        private static void Accept(WorldState world, TickData tick, HeroState hero, BufferedCast order, AbilityDef ability, int castId)
        {
            if (hero.IsBlocking) Blocks.End(world, tick, hero);
            AbilityState state = hero.Abilities[(int)order.Slot];
            // Charges come back one after another, so a count that already runs goes on.
            int nextCharge = state.NextChargeTick != 0 ? state.NextChargeTick : world.Tick + ability.CooldownTicks;
            hero.Abilities[(int)order.Slot] = new AbilityState(state.Charges - 1, nextCharge, world.Tick + ability.TicksBetweenCasts);

            if (Direction.TryFrom(order.Aim, out Direction aim)) hero.Facing = aim;
            else aim = hero.Facing;

            // The newer order takes the place of a blow that has not landed, and that blow costs nothing: only one that lands moves AttackReadyTick.
            if (hero.Windup is AttackWindup windup)
            {
                hero.Windup = null;
                tick.AddEvent(world, SimEventKind.AttackCancelled, windup.CastId, hero.EntityId, windup.TargetId);
            }
            if (ability.Guard is GuardDef guard)
            {
                hero.Guard = new GuardWindow(world.Tick + guard.WindowTicks, aim);
            }
            if (ability.NextBasic is NextBasicDef next) hero.NextBasic = new NextBasicBuff(next.MoreRangeMm, world.Tick + next.Ticks);
            // Hunter: the next arrow is ready at once.
            if (order.Slot == AbilitySlot.E && hero.ForSpecs is SpecHero leaping && SpecRules.Leapt(leaping, world.Tick)) hero.AttackReadyTick = Math.Min(hero.AttackReadyTick, world.Tick);
            hero.Cast = ability.ControlTick > 0 ? new ActiveCast(castId, order.Slot, world.Tick, aim) : (ActiveCast?)null;
            AddEvent(world, tick, SimEventKind.CastStarted, hero, castId, order.Slot);
        }

        private static void Strike(WorldState world, TickData tick, HeroState hero, ActiveCast cast, StrikeDef strike)
        {
            var (damage, kind) = hero.DamageOf(strike.Amount, strike.Damage);
            int onOthers = hero.DamageOf(strike.Amount, strike.Damage, onHero: false).Damage;
            // Everyone hostile, lowest id first. Abilities do nothing to structures (SPEC section 05).
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitInfo target = world.UnitAt(i);
                if (!target.IsAlive || !target.IsHostileTo(hero.Team) || target.IsStructure) continue;
                Vec2 toTarget = target.Place - hero.Position;
                if (!Ranges.InRange(hero.Position, target.Place, strike.RangeMm)) continue;
                if (!Angles.WithinHalfAngle(cast.Aim, toTarget, strike.HalfAngleDegrees)) continue;
                tick.Hits.Add(new PendingHit(cast.CastId, hero.EntityId, target.Id, target.IsHero ? damage : onOthers, hero.AttackerBp, toSource: -toTarget,
                    status: strike.Status, kind: kind, campBp: strike.CampBp, markTicks: target.IsHero ? strike.MarkTicks : 0, amount: strike.Amount));
            }
            AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
        }

        internal static AbilityDef DefOf(HeroState hero, ActiveCast cast) => hero.Def.Ability(cast.Slot)!;

        internal static void AddEvent(WorldState world, TickData tick, SimEventKind kind, HeroState hero, int castId, AbilitySlot slot) =>
            tick.AddEvent(world, kind, castId, hero.EntityId, EntityIds.None, (int)slot);
    }
}
