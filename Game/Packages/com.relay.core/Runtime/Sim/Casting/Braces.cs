namespace Relay.Sim
{
    /// <summary>
    /// The part of a guard that comes after its window (<see cref="BraceDef"/>). Whether it is up follows from the running cast and the
    /// numbers of its ability, so nothing has to be remembered.
    /// </summary>
    internal static class Braces
    {
        /// <summary>
        /// False while a cast holds this hero, so that it can start nothing else. After a block the cast of the guard no longer does, but goes
        /// on for its brace until the hero starts something (ruling R72).
        /// </summary>
        public static bool MayAct(HeroState hero) =>
            !(hero.Cast is ActiveCast cast) || (cast.DashStopped && LetsGo(hero.Def.Ability(cast.Slot)));

        /// <summary>True for an ability whose guard sets its hero free when it blocks.</summary>
        public static bool LetsGo(AbilityDef? ability) => ability?.Guard?.Brace != null && !ability.Dash.HasValue;

        /// <summary>The share of a hit from there that this hero takes now, in basis points.</summary>
        public static int TakenBp(HeroState hero, Vec2 toSource, int now) =>
            hero.Cast is ActiveCast cast && hero.Def.Ability(cast.Slot)?.Guard is GuardDef guard && guard.BracesOn(now - cast.StartTick)
            && Angles.WithinHalfAngle(cast.Aim, toSource, guard.HalfAngleDegrees)
                ? guard.Brace!.Value.TakenBp
                : DamageFormula.FullBp;
    }
}
