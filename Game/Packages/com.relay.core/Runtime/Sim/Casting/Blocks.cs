namespace Relay.Sim
{
    /// <summary>
    /// A block that is held (<see cref="GuardDef.IsHeld"/>, ruling R101). It is up as long as its cast runs, so the cast says all there is to know, also to a
    /// client that predicts itself.
    /// </summary>
    internal static class Blocks
    {
        /// <summary>
        /// The share of this hit that the hero takes, in basis points: less behind a block that has stopped its one hit already, and less of what no
        /// guard stops (<see cref="GuardDef.LaterTakenBp"/>).
        /// </summary>
        public static int TakenBp(HeroState hero, in PendingHit hit) =>
            hero.Guard is GuardWindow open && (open.HasBlocked || !hit.CanBeBlocked) && hero.Def.W?.Guard is GuardDef guard && guard.LaterTakenBp > 0
            && IsInFront(open, guard, hit)
                ? guard.LaterTakenBp
                : DamageFormula.FullBp;

        /// <summary>Against the Smith every way is the front: with the aim the hero says where the wave goes back to (SPEC section 10).</summary>
        public static bool IsInFront(in GuardWindow open, in GuardDef guard, in PendingHit hit) =>
            hit.Wave == WaveKind.Strike || Angles.WithinHalfAngle(open.Facing, hit.ToSource, guard.HalfAngleDegrees);

        /// <summary>He takes his arms down before the time is over, or a stun does.</summary>
        public static void End(WorldState world, TickData tick, HeroState hero)
        {
            ActiveCast cast = hero.Cast!.Value;
            hero.Cast = null;
            hero.Guard = null;
            CastingStage.AddEvent(world, tick, SimEventKind.CastCancelled, hero, cast.CastId, cast.Slot);
        }
    }
}
