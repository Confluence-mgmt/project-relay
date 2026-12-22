namespace Relay.Sim
{
    /// <summary>
    /// The part of a guard that comes after its window (<see cref="BraceDef"/>). Whether it is up follows from the running cast and the
    /// numbers of its ability, so nothing has to be remembered.
    /// </summary>
    internal static class Braces
    {
        /// <summary>The share of a hit from there that this hero takes now, in basis points.</summary>
        public static int TakenBp(HeroState hero, Vec2 toSource, int now) =>
            hero.Cast is ActiveCast cast && hero.Def.Ability(cast.Slot)?.Guard is GuardDef guard && guard.BracesOn(now - cast.StartTick)
            && Angles.WithinHalfAngle(cast.Aim, toSource, guard.HalfAngleDegrees)
                ? guard.Brace!.Value.TakenBp
                : DamageFormula.FullBp;
    }
}
