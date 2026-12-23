namespace Relay.Sim
{
    /// <summary>
    /// A block that is held (<see cref="GuardDef.IsHeld"/>, ruling R101). It is up as long as its cast runs, so the cast says all there is to know, also to a
    /// client that predicts itself.
    /// </summary>
    internal static class Blocks
    {
        /// <summary>He takes his arms down before the time is over, or a stun does.</summary>
        public static void End(WorldState world, TickData tick, HeroState hero)
        {
            ActiveCast cast = hero.Cast!.Value;
            hero.Cast = null;
            hero.Guard = null;
            CastingStage.AddEvent(world, tick, SimEventKind.CastCancelled, hero, cast.CastId, cast.Slot);
        }

        /// <summary>
        /// He turns a little on each tick: to the one he has the order to attack, otherwise to where he walks. A click behind him makes him step back
        /// with his front where it is.
        /// </summary>
        public static void Turn(WorldState world, HeroState hero)
        {
            ActiveCast cast = hero.Cast!.Value;
            int degrees = hero.Def.Ability(cast.Slot)!.Guard!.Value.TurnDegrees;
            if (degrees == 0 || hero.Has(StatusKind.Stun)) return;
            bool hasFoe = hero.Order == OrderKind.Attack;
            Vec2? to = hasFoe ? world.TryFind(hero.OrderTargetId, out UnitInfo foe) ? foe.Place : (Vec2?)null : hero.MoveGoal;
            if (!(to is Vec2 place) || !Direction.TryFrom(place - hero.Position, out Direction wanted)) return;
            if (!hasFoe && !Angles.WithinHalfAngle(cast.Aim, wanted.Offset(Far), 90)) return;

            Direction aim = Step(cast.Aim, wanted, degrees, hero.Team);
            hero.Cast = cast.TurnedTo(aim);
            hero.Facing = aim;
            if (hero.Guard is GuardWindow open) hero.Guard = new GuardWindow(open.EndTick, aim, open.Absorbed, open.HasBrokenCamp);
        }

        /// <summary>Far enough that a millimetre is no angle.</summary>
        private const int Far = 100_000;

        /// <summary>Right behind him both ways are equally far. Then the teams turn opposite ways, so that one side of the map is the mirror of the other.</summary>
        private static Direction Step(Direction from, Direction to, int degrees, Team team)
        {
            if (Angles.WithinHalfAngle(from, to.Offset(Far), degrees)) return to;
            long cross = (long)from.X * to.Y - (long)from.Y * to.X;
            long sin = Angles.Sin(degrees), cos = Angles.Cos(degrees);
            if (cross < 0 || (cross == 0 && team == Team.Red)) sin = -sin;
            return Direction.From(new Vec2(
                (int)IntMath.DivRound(from.X * cos - from.Y * sin, Direction.Scale),
                (int)IntMath.DivRound(from.X * sin + from.Y * cos, Direction.Scale)));
        }
    }
}
