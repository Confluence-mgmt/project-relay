using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>Orders and walking (SPEC sections 04 and 05, ruling R9). Pushing apart is in <see cref="Separation"/>.</summary>
    public sealed class MovementStage : IMovementStage
    {
        /// <summary>
        /// Walking counts in thirtieths of a millimetre, so a speed in mm per second is a whole number per tick.
        /// </summary>
        private const int StepsPerMm = 30;

        /// <summary>How near a taken goal a blocked hero must be to settle for the spot it has. Six heroes in a row up to it fit.</summary>
        private const int SettleRangeMm = 5_500;

        public void ApplyOrders(WorldState world, TickData tick)
        {
            foreach (var stamped in tick.Commands)
            {
                Command command = stamped.Command;
                HeroState hero = world.Heroes[command.Seat];
                if (!hero.IsAlive) continue;
                if (AbilitySlots.Of(command.Verb).HasValue) continue; // StartCasts takes these, and the hero then goes on with its order

                // MoveRemainder stays. Dropping it would slow down a player who clicks every tick.
                hero.OrderTargetId = EntityIds.None;
                hero.MoveGoal = null;
                switch (command.Verb)
                {
                    case Verb.Move:
                        hero.Order = OrderKind.Move;
                        hero.MoveGoal = new Vec2(command.AimXMm, command.AimYMm);
                        break;
                    case Verb.AttackTarget:
                        hero.Order = OrderKind.Attack;
                        hero.OrderTargetId = command.TargetId;
                        break;
                    case Verb.Stop:
                        hero.Order = OrderKind.None;
                        break;
                    case Verb.Hold:
                        hero.Order = OrderKind.Hold;
                        break;
                    default:
                        throw new ArgumentException($"Stage 1 let the unknown verb {command.Verb} through.", nameof(tick));
                }
            }
        }

        public void Move(WorldState world, TickData tick)
        {
            // The dead neither walk nor stand in the way.
            var living = new List<HeroState>(world.Heroes.Length);
            foreach (var hero in world.Heroes)
            {
                if (hero.IsAlive) living.Add(hero);
            }

            var starts = new Vec2[living.Count];
            var places = new Vec2[living.Count];
            var radii = new int[living.Count];
            for (int i = 0; i < living.Count; i++)
            {
                starts[i] = living[i].Position;
                radii[i] = living[i].Def.RadiusMm;
                if (living[i].CanWalk && living[i].MoveGoal is Vec2 goal) Walk(living[i], Separation.OntoMap(goal));
                places[i] = living[i].Position;
            }

            Separation.Resolve(living, radii, places);

            for (int i = 0; i < living.Count; i++)
            {
                HeroState hero = living[i];
                if (places[i] != hero.Position)
                {
                    hero.Position = places[i];
                    // A pushed hero stands on a whole millimetre. A leftover would make two who block each other tremble.
                    hero.MoveRemainder = default;
                }
            }

            for (int i = 0; i < living.Count; i++)
            {
                HeroState hero = living[i];
                if (!hero.CanWalk || !(hero.MoveGoal is Vec2 goal)) continue;
                goal = Separation.OntoMap(goal);
                bool there = hero.Position == goal && hero.MoveRemainder == default;
                if (!there && !IsBlockedAtTakenGoal(i, starts[i], goal, places, radii)) continue;
                hero.MoveGoal = null;
                if (hero.Order == OrderKind.Move) hero.Order = OrderKind.None;
            }
        }

        private static void Walk(HeroState hero, Vec2 goal)
        {
            var exact = new Vec2(hero.Position.X * StepsPerMm + hero.MoveRemainder.X, hero.Position.Y * StepsPerMm + hero.MoveRemainder.Y);
            Vec2 way = new Vec2(goal.X * StepsPerMm, goal.Y * StepsPerMm) - exact;
            if (!Direction.TryFrom(way, out Direction direction)) return;
            if (hero.Position != goal) hero.Facing = direction; // a leftover of under a millimetre is nothing to turn for

            int speed = HeroEffects.WalkingSpeed(hero);
            exact += way.LengthSquared <= (long)speed * speed ? way : direction.Offset(speed);

            // Nearest millimetre, ties away from zero (SPEC section 32).
            hero.Position = new Vec2((int)IntMath.DivRound(exact.X, StepsPerMm), (int)IntMath.DivRound(exact.Y, StepsPerMm));
            hero.MoveRemainder = new Vec2(exact.X - hero.Position.X * StepsPerMm, exact.Y - hero.Position.Y * StepsPerMm);
        }

        /// <summary>
        /// Someone else covers the goal, and this tick brought the hero no nearer to it. Then this is as good as arriving.
        /// While a hero does get nearer it keeps going, and that must end, because each tick is at least a millimetre nearer
        /// or the last. So nobody pushes at a taken spot forever.
        /// </summary>
        private static bool IsBlockedAtTakenGoal(int self, Vec2 start, Vec2 goal, Vec2[] places, int[] radii)
        {
            Vec2 place = places[self];
            if ((goal - place).LengthSquared < (goal - start).LengthSquared || !Ranges.InRange(place, goal, SettleRangeMm)) return false;
            for (int other = 0; other < places.Length; other++)
            {
                if (other != self && Separation.Overlap(places[other], goal, radii[other] + radii[self])) return true;
            }
            return false;
        }
    }
}
