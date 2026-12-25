namespace Relay.Sim
{
    /// <summary>How the bots use a button that raises a wall: behind a foe who is weak, so that he cannot leave, and between themselves and whoever hunts them.</summary>
    internal static class BotWalls
    {
        private const int WeakPercent = 65, BehindMm = 700, HuntedMm = 6_000;

        /// <summary>Where to point to shut his way, from the bot. Null when it is too far or not worth it.</summary>
        public static Vec2? Behind(BotScene scene, in SeenHero foe, WallDef wall)
        {
            var (before, kind) = wall.Damage > 0 ? scene.Me.DamageOf(wall.Amount, wall.Damage) : default;
            long damage = new BotDefence(foe).Left(before, kind);
            if (scene.DistanceTo(foe.Place) > wall.RangeMm || foe.Hp > damage && foe.Hp * 100L > (long)foe.MaxHp * WeakPercent) return null;
            Vec2 there = scene.Memory.Ahead(foe.Index, wall.RiseTick) - scene.Me.Place;
            return Direction.TryFrom(there, out var way) ? there + way.Offset(BehindMm) : there;
        }

        /// <summary>The button and where to point to stop the nearest foe. Null when nobody is after it or it has no such button.</summary>
        public static (AbilitySlot Slot, Vec2 Aim)? Before(BotScene scene)
        {
            if (!(scene.NearestFoe(HuntedMm) is SeenHero foe)) return null;
            for (int i = 0; i < AbilitySlots.Count; i++)
            {
                if (!scene.CanPress((AbilitySlot)i) || !(scene.Me.Def.Ability((AbilitySlot)i)?.Wall is WallDef wall)) continue;
                Vec2 there = scene.Memory.Ahead(foe.Index, wall.RiseTick) - scene.Me.Place;
                return ((AbilitySlot)i, new Vec2(there.X / 2, there.Y / 2));
            }
            return null;
        }
    }
}
