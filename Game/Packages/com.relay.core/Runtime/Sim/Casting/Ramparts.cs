using System;

namespace Relay.Sim
{
    /// <summary>
    /// Where a rampart may stand, how it rises and who has to make room (SPEC sections 14 and 38). What it does while it stands is in
    /// <see cref="RampartTerrain"/> and <see cref="TeamSight"/>, and when it falls in <see cref="WorldState.CloseUnits"/>.
    /// </summary>
    public static class Ramparts
    {
        /// <summary>Nobody raises one in himself.</summary>
        private const int NearestMm = 1_000;

        private const int BackMm = 250;

        /// <summary>From one side of a wall to the other. Nobody is thrown further only because others stand in the way.</summary>
        private const int AcrossMm = 1_600;

        /// <summary>
        /// The seam where he points, at most <see cref="WallDef.RangeMm"/> away. Its middle has to be on open ground: if it is not, it comes nearer to him until it is.
        /// A wall counts for that only when his team sees it, or his own press would tell him of it. Its ends may reach into the forest, or no way through the jungle could ever be shut. False when it would touch a gate, a core or a fountain,
        /// stand on the middle of the pit, or off the map.
        /// </summary>
        internal static bool TryPlace(WorldState world, TickData tick, HeroState hero, int castId, Vec2 aim, WallDef wall, out Rampart rampart)
        {
            if (!Direction.TryFrom(aim, out Direction way)) way = hero.Facing;
            int far = (int)Math.Clamp(aim.Length, NearestMm, wall.RangeMm);
            while (far > NearestMm && IsTaken(hero.Position + way.Offset(far))) far = Math.Max(far - BackMm, NearestMm);
            Rampart there = rampart = new Rampart(hero.Team, hero.EntityId, castId, hero.Position + way.Offset(far), way, wall.LengthMm, wall.WidthMm,
                world.Tick + wall.RiseTick, world.Tick + wall.RiseTick + wall.Ticks);
            if (!Crossroads.Contains(rampart.Place)) return false; // he stands on the very edge

            // The corners of the ground of a structure reach a little further than its radius.
            for (int i = 0; i < world.Structures.Length; i++)
                if (world.Structures[i].IsAlive && Covers(world.Structures[i].Place, LaneNumbers.Of(world.Structures[i].Kind).RadiusMm + NavGrid.CellMm)) return false;
            return !(tick.Field is MatchField field && (Covers(field.Fountain(Team.Blue), FountainRules.RadiusMm) || Covers(field.Fountain(Team.Red), FountainRules.RadiusMm)
                || Covers(SmithState.Place, NearestMm)));

            bool IsTaken(Vec2 at) => tick.Terrain is RampartTerrain ramparts
                ? ramparts.Ground.StopsShot(at, at, out _) || ramparts.IsSeenAt(hero.Team, at)
                : tick.Terrain.StopsShot(at, at, out _);

            bool Covers(Vec2 middle, int radius) => there.Overlaps(middle, middle, radius);
        }

        /// <summary>It is up from now on. Whoever is hostile and near its line is hurt, from where he stands before he is moved.</summary>
        internal static void Rise(WorldState world, TickData tick, HeroState hero, ActiveCast cast, WallDef wall)
        {
            foreach (var rampart in world.Ramparts)
            {
                if (rampart.CastId != cast.CastId) continue;
                var (damage, kind) = wall.Damage > 0 ? hero.DamageOf(wall.Amount, wall.Damage) : default;
                for (int i = 0; i < world.UnitCount && wall.Damage > 0; i++)
                {
                    UnitInfo target = world.UnitAt(i);
                    if (!target.IsAlive || target.IsStructure || !target.IsHostileTo(hero.Team)) continue;
                    // From its line: the middle of the wall, from end to end. A place on it counts as in front of whoever stands there.
                    Vec2 seen = rampart.Seen(target.Place);
                    Vec2 nearest = rampart.At(Math.Clamp(seen.X, -rampart.LengthMm / 2, rampart.LengthMm / 2), 0);
                    if (Ranges.InRange(nearest, target.Place, wall.HurtsWithinMm))
                        tick.Hits.Add(new PendingHit(cast.CastId, hero.EntityId, target.Id, damage, hero.AttackerBp, nearest - target.Place, kind: kind, canBeBlocked: false));
                }
                CastingStage.AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
            }
        }

        /// <summary>
        /// Whoever stands in one goes to its nearest clear side, friend or foe. That happens when it rises, and to whoever comes to the map in it. Nobody can walk
        /// or be pushed into one that stands.
        /// </summary>
        internal static void MakeRoom(WorldState world, TickData tick)
        {
            if (world.Ramparts.Length > 0) MakeRoomBeside(world, tick);
        }

        // Alone, because what a lambda uses is made anew where a method begins, whether it gets to the lambda or not.
        private static void MakeRoomBeside(WorldState world, TickData tick)
        {
            tick.Terrain = RampartTerrain.On(tick.Terrain, world, tick.Sight, world.Tick + 1);
            if (!(tick.Terrain is RampartTerrain terrain)) return;
            // Rather to a side where nobody stands, if it is not far. Otherwise to the nearest one, and the bodies push apart. Those who have to move too do not count, or it would matter who is first.
            var moved = Array.FindAll(world.Heroes, h => h.IsAlive && terrain.IsInside(h.Position, h.Def.RadiusMm));
            var standing = Array.FindAll(world.Heroes, h => h.IsAlive && Array.IndexOf(moved, h) < 0);
            foreach (var hero in moved)
            {
                bool IsTaken(Vec2 at) => Array.Exists(standing, h => Separation.Overlap(at, h.Position, h.Def.RadiusMm + hero.Def.RadiusMm));
                bool isFree = terrain.TryAside(hero.Position, hero.Position, hero.Def.RadiusMm, out Vec2 place, IsTaken) && Ranges.InRange(hero.Position, place, AcrossMm);
                if (!isFree && !IsMoved(hero.Position, hero.Def.RadiusMm, out place)) continue;
                hero.Position = place;
                tick.PutAside.Add(hero.EntityId);
                hero.MoveRemainder = default;
                // As with every push, a dash ends here (SPEC section 38).
                if (hero.Cast is ActiveCast cast && !cast.DashStopped && hero.Def.Ability(cast.Slot)?.Dash is DashDef dash && dash.MovesOn(world.Tick - cast.StartTick))
                    hero.Cast = cast.WithoutDash();
            }
            for (int i = 0; i < world.Minions.Length; i++)
            {
                if (!world.Minions[i].IsAlive || !IsMoved(world.Minions[i].Place, LaneNumbers.Of(world.Minions[i].Kind).RadiusMm, out Vec2 place)) continue;
                world.Minions[i].Place = place;
                world.Minions[i].MoveRemainder = default;
            }
            for (int i = 0; i < world.Camps.Length; i++)
            {
                if (!world.Camps[i].IsAlive || !IsMoved(world.Camps[i].Place, Camp.RadiusMm, out Vec2 place)) continue;
                world.Camps[i].Place = place;
                world.Camps[i].MoveRemainder = default;
            }

            bool IsMoved(Vec2 from, int radius, out Vec2 to) => terrain.TryAside(from, from, radius, out to) && to != from;
        }
    }
}
