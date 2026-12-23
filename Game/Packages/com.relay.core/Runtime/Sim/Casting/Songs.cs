namespace Relay.Sim
{
    /// <summary>What a Healer's beacon does in place of the jump: it is used up and heals every friend near it, and her too if she stands there.</summary>
    internal static class Songs
    {
        public static void Sing(WorldState world, TickData tick, HeroState hero, in Beacon beacon, AbilitySlot slot)
        {
            Heal(world, tick, hero, beacon.Place, StatTable.FullBp, Beacons.UseUp(world, tick, hero, slot));
            (hero.Memory.SongPlace, hero.Memory.SongTick) = (beacon.Place, world.Tick);
        }

        /// <summary>A second later half of it once more, for whoever stands there then.</summary>
        public static void Echo(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
                if (hero.IsAlive && hero.Spec.Upgrade == UpgradeId.Echo && world.Tick == hero.Memory.SongTick + SpecTable.EchoTicks)
                    Heal(world, tick, hero, hero.Memory.SongPlace, SpecTable.EchoBp, world.TakeCastId());
        }

        private static void Heal(WorldState world, TickData tick, HeroState hero, Vec2 place, int shareBp, int castId)
        {
            bool isFar = hero.Spec.Upgrade == UpgradeId.FarSong;
            StatSheet sheet = hero.Sheet!;
            int amount = StatFormulas.Healing((int)((long)sheet.AmountOf(SpecTable.SongHeal) * shareBp / StatTable.FullBp), sheet[StatKind.HealPower], isCut: false);
            foreach (var friend in world.Heroes)
            {
                if (friend.Team != hero.Team || !friend.IsAlive || !Ranges.InRange(place, friend.Position, isFar ? SpecTable.FarSongMm : SpecTable.SongMm)) continue;
                tick.Heals.Add(new PendingHeal(castId, hero.EntityId, friend.EntityId, amount));
                if (isFar) HeroEffects.FreeFromSlows(friend);
            }
        }
    }
}
