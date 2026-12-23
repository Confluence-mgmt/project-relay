using System;

namespace Relay.Sim
{
    /// <summary>A field that beats, as a team sees it (<see cref="Resonance"/>).</summary>
    public readonly struct SeenField
    {
        public SeenField(bool isOwn, Vec2 place, int radiusMm, int startTick, int endTick)
        {
            IsOwn = isOwn;
            Place = place;
            RadiusMm = radiusMm;
            StartTick = startTick;
            EndTick = endTick;
        }

        public bool IsOwn { get; }
        public Vec2 Place { get; }
        public int RadiusMm { get; }
        public int StartTick { get; }
        public int EndTick { get; }
    }

    /// <summary>
    /// How the bots use a beacon, a field that beats and a shot that heals, and how they get out of the field of somebody else. As everywhere it is read from the ability, never from the
    /// name of the hero.
    /// </summary>
    internal static class BotMystic
    {
        private const int TooNearMm = 3_000, FartherMm = 1_500, SetUpNearMm = 3_500, SetUpFarMm = 8_500, HurtPercent = 65, SongPercent = 80, OutMm = 700;

        /// <summary>A button of this kind in a fight. Null for none.</summary>
        public static BotWish? Against(BotScene scene, in SeenHero foe)
        {
            if (JumpAway(scene) is BotWish jump) return jump;
            var me = scene.Me;
            int distance = scene.DistanceTo(foe.Place);
            for (int i = AbilitySlots.Count - 1; i >= 0; i--)
            {
                var slot = (AbilitySlot)i;
                if (!(me.Def.Ability(slot) is AbilityDef ability) || !scene.CanPress(slot)) continue;
                if (ability.Resonance is ResonanceDef field && WhereToLay(scene, foe, field) is Vec2 there) return BotKit.Cast(scene, slot, there);
                if (ability.Beacon is BeaconDef song && song.SongMm > 0)
                {
                    if (scene.JumpPlace.HasValue || distance > SetUpFarMm || !(MostHurt(scene, me.Place, song.RangeMm) is SeenHero hurt)) continue;
                    return BotKit.Cast(scene, slot, hurt.Place - me.Place);
                }
                // Her way out, before he is there.
                if (ability.Beacon is BeaconDef beacon && scene.HasSense && distance > SetUpNearMm && distance < SetUpFarMm && !scene.JumpPlace.HasValue
                    && Direction.TryFrom(me.Place - foe.Place, out var away)) return BotKit.Cast(scene, slot, away.Offset(beacon.RangeMm));
            }
            return null;
        }

        /// <summary>To the beacon, when somebody is too near and it is clearly further away from him.</summary>
        public static BotWish? JumpAway(BotScene scene)
        {
            if (scene.JumpPlace is Vec2 beacon && Sing(scene, beacon) is BotWish song) return song;
            // Whoever comes back by himself stays as long as he can.
            if (IsBackByPress(scene) && scene.Me.Hp * 100L > (long)scene.Me.MaxHp * HurtPercent) return null;
            if (!(scene.JumpPlace is Vec2 place) || scene.Own.IsRooted || !(scene.NearestFoe(TooNearMm) is SeenHero foe) || (place - foe.Place).Length < scene.DistanceTo(foe.Place) + FartherMm) return null;
            for (int i = 0; i < AbilitySlots.Count; i++)
                if (scene.Me.Def.Ability((AbilitySlot)i) is AbilityDef ability && Beacons.HasSecondPress(ability) && !(ability.Beacon?.SongMm > 0)) return BotKit.Cast(scene, (AbilitySlot)i, place - scene.Me.Place);
            return null;
        }

        private static bool IsBackByPress(BotScene scene)
        {
            for (int i = 0; i < AbilitySlots.Count; i++)
                if (scene.Me.Def.Ability((AbilitySlot)i)?.Leap?.IsBackByPress == true) return true;
            return false;
        }

        /// <summary>A Healer uses her beacon up when a friend who is hurt stands near it.</summary>
        private static BotWish? Sing(BotScene scene, Vec2 beacon)
        {
            for (int i = 0; i < AbilitySlots.Count; i++)
                if (!scene.Own.IsRooted && scene.Me.Def.Ability((AbilitySlot)i)?.Beacon is BeaconDef song && song.SongMm > 0 && MostHurt(scene, beacon, song.SongMm).HasValue)
                    return BotKit.Cast(scene, (AbilitySlot)i, beacon - scene.Me.Place);
            return null;
        }

        /// <summary>Of all friends near this place, herself too, the one with the smallest share of his health. Null when nobody is hurt enough.</summary>
        private static SeenHero? MostHurt(BotScene scene, Vec2 place, int radiusMm)
        {
            SeenHero? most = null;
            foreach (var friend in scene.View.Friends)
                if (friend.Hp > 0 && friend.Hp * 100L <= (long)friend.MaxHp * SongPercent && Ranges.InRange(place, friend.Place, radiusMm)
                    && (!most.HasValue || (long)friend.Hp * most.Value.MaxHp < (long)most.Value.Hp * friend.MaxHp)) most = friend;
            return most;
        }

        /// <summary>A bolt for the friend who needs it most, when no foe is there to hit. Also between two fights.</summary>
        public static BotWish? Mend(BotScene scene)
        {
            for (int i = 0; i < AbilitySlots.Count; i++)
            {
                var slot = (AbilitySlot)i;
                if (!scene.CanPress(slot) || !(scene.Me.Def.Ability(slot)?.Shot is ShotDef shot) || shot.Heal == 0) continue;
                SeenHero? weakest = null;
                foreach (var friend in scene.View.Friends)
                {
                    if (friend.Id == scene.Me.Id || friend.Hp * 100L > (long)friend.MaxHp * HurtPercent || scene.DistanceTo(friend.Place) > shot.RangeMm * 2 / 3) continue;
                    if (!weakest.HasValue || (long)friend.Hp * weakest.Value.MaxHp < (long)weakest.Value.Hp * friend.MaxHp) weakest = friend;
                }
                if (weakest is SeenHero hurt && !scene.NearestFoe(shot.RangeMm * 2 / 3).HasValue && BotKit.MayPress(scene)) return BotKit.Cast(scene, slot, hurt.Place - scene.Me.Place);
            }
            return null;
        }

        /// <summary>Out of a field that hurts, by the shortest way. It makes up its mind once for each field.</summary>
        public static BotWish? LeaveField(BotScene scene)
        {
            foreach (var field in scene.View.Fields)
            {
                if (field.IsOwn || scene.Tick < field.StartTick + scene.Skill.ReactionTicks || scene.Tick >= field.EndTick || !Ranges.InRange(field.Place, scene.Me.Place, field.RadiusMm)) continue;
                if (scene.Memory.FieldEndTick != field.EndTick) (scene.Memory.FieldEndTick, scene.Memory.LeavesField) = (field.EndTick, scene.Memory.Happens(scene.Skill.GuardPercent));
                if (!scene.Memory.LeavesField) continue;
                if (!Direction.TryFrom(scene.Me.Place - field.Place, out var outward)) Direction.TryFrom(scene.Ground.Fountain - field.Place, out outward);
                return BotWish.Walk(field.Place + outward.Offset(field.RadiusMm + OutMm));
            }
            return null;
        }

        /// <summary>
        /// Where it counts for two at least: a foe and another one, or a foe and a hurt friend, herself too. Or on one foe who is weak. From her, null when it is not worth it.
        /// </summary>
        private static Vec2? WhereToLay(BotScene scene, in SeenHero foe, ResonanceDef field)
        {
            Vec2 there = scene.Memory.Ahead(foe.Index, field.StartTick);
            if (scene.DistanceTo(there) > field.RangeMm) return null;
            int worth = foe.Hp * 100L <= (long)foe.MaxHp * HurtPercent ? 2 : 1;
            foreach (var other in scene.Foes)
                if (other.Id != foe.Id && Ranges.InRange(there, other.Place, field.RadiusMm)) worth++;
            foreach (var friend in scene.View.Friends)
                if (scene.Me.Spec.Spec != SpecId.Battlemage && friend.Hp * 100L <= (long)friend.MaxHp * HurtPercent && Ranges.InRange(there, friend.Place, field.RadiusMm)) worth++;
            return worth >= 2 ? there - scene.Me.Place : (Vec2?)null;
        }
    }
}
