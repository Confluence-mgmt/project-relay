using System;

namespace Relay.Sim
{
    /// <summary>
    /// Where a beacon may stand and the jump to it (SPEC sections 15 and 38). The first press sets it up, a second one on the same button jumps: at once, without a cast, over walls, and
    /// only once. A root and a stun forbid that as they forbid every E, and it waits through her own cast as every button does.
    /// </summary>
    public static class Beacons
    {
        private const int BackMm = 250, AsideMm = 1_000;

        /// <summary>The state of a button for whoever asks whether it can be pressed: with a beacon that stands it is ready, whatever its cooldown.</summary>
        public static AbilityState ButtonOf(AbilityState state, bool hasBeacon) => hasBeacon ? new AbilityState(1, state.NextChargeTick, 0) : state;

        /// <summary>
        /// The one this hero can jump to with this button, now or as soon as he is free: one that is only announced counts while its own cast still holds him, because it stands before
        /// that is over. So a quick double press jumps (ruling R138).
        /// </summary>
        internal static Beacon? Of(WorldState world, HeroState hero, AbilitySlot slot)
        {
            if (hero.Def.Ability(slot)?.Beacon == null) return null;
            foreach (var beacon in world.Beacons)
                if (beacon.OwnerId == hero.EntityId && Counts(world.Tick, beacon.RiseTick, beacon.EndTick, hero.Cast?.Slot == slot)) return beacon;
            return null;
        }

        /// <summary>The server and the client ask the same.</summary>
        /// <param name="isRaising">The cast that sets it up is still running.</param>
        public static bool Counts(int tick, int riseTick, int endTick, bool isRaising) => tick < endTick && (tick > riseTick || isRaising);

        /// <summary>
        /// Where he points, at most as far as it reaches. If he could not stand there it comes nearer to him until he could: at worst where he is. A wall of the other team counts only
        /// when his own sees it, or the place would tell him of it.
        /// </summary>
        internal static Beacon Place(WorldState world, TickData tick, HeroState hero, int castId, Vec2 aim, BeaconDef def)
        {
            if (!Direction.TryFrom(aim, out Direction way)) way = hero.Facing;
            int far = (int)Math.Min(aim.Length, def.RangeMm);
            while (far > 0 && !CanStand(hero.Position + way.Offset(far))) far = Math.Max(far - BackMm, 0);
            return new Beacon(hero.Team, hero.EntityId, castId, hero.Position + way.Offset(far), world.Tick + def.RiseTick, world.Tick + def.RiseTick + def.Ticks);

            bool CanStand(Vec2 at)
            {
                if (!Crossroads.Contains(at)) return false;
                return tick.Terrain is RampartTerrain ramparts
                    ? ramparts.Ground.FitsAlong(at, at, hero.Def.RadiusMm) && !ramparts.IsSeenAt(hero.Team, at)
                    : tick.Terrain.FitsAlong(at, at, hero.Def.RadiusMm);
            }
        }

        /// <summary>
        /// He is there from now on, and the beacon is gone. If someone or a new wall is in the way he comes to the nearest free place within a metre. Bodies alone never stop him: when they
        /// leave no room they push apart. False when walls leave none at all. Then nothing happens.
        /// </summary>
        internal static bool TryJump(WorldState world, TickData tick, HeroState hero, in Beacon beacon, AbilitySlot slot)
        {
            if (!TryFindRoom(world, tick, hero, beacon.Place, beside: true, out Vec2 place) && !TryFindRoom(world, tick, hero, beacon.Place, beside: false, out place)) return false;
            if (hero.Windup is AttackWindup windup)
            {
                hero.Windup = null;
                tick.AddEvent(world, SimEventKind.AttackCancelled, windup.CastId, hero.EntityId, windup.TargetId);
            }
            tick.Teleport(hero, place);
            // An attack goes on from there. The way to a place does not: he has just left it.
            if (hero.Order == OrderKind.Move)
            {
                hero.Order = OrderKind.None;
                hero.LostTargetId = EntityIds.None;
            }
            AbilityState state = hero.Abilities[(int)slot];
            hero.Abilities[(int)slot] = new AbilityState(state.Charges, state.NextChargeTick, world.Tick);
            world.RemoveBeacon(hero.EntityId);
            CastingStage.AddEvent(world, tick, SimEventKind.CastStarted, hero, world.TakeCastId(), slot);
            return true;
        }

        /// <summary>The nearest place where he fits. Of equal ones the one nearer to where he comes from, then the northern one, then the one on his own side of the map.</summary>
        private static bool TryFindRoom(WorldState world, TickData tick, HeroState hero, Vec2 wanted, bool beside, out Vec2 place)
        {
            place = wanted;
            bool isFound = false;
            long nearest = 0, back = 0;
            const int steps = AsideMm / BackMm;
            int east = hero.Team == Team.Blue ? 1 : -1;
            for (int y = steps; y >= -steps; y--)
                for (int x = -steps; x <= steps; x++)
                {
                    var aside = new Vec2(east * x * BackMm, y * BackMm);
                    Vec2 at = wanted + aside;
                    long distance = aside.LengthSquared, way = (at - hero.Position).LengthSquared;
                    if (distance > (long)AsideMm * AsideMm || isFound && (distance > nearest || distance == nearest && way >= back)) continue;
                    if (!Crossroads.Contains(at) || !tick.Terrain.FitsAlong(at, at, hero.Def.RadiusMm) || beside && IsTaken(at)) continue;
                    (place, nearest, back, isFound) = (at, distance, way, true);
                }
            return isFound;

            bool IsTaken(Vec2 at)
            {
                foreach (var other in world.Heroes)
                    if (other != hero && other.IsAlive && Separation.Overlap(at, other.Position, hero.Def.RadiusMm + other.Def.RadiusMm)) return true;
                return false;
            }
        }
    }
}
