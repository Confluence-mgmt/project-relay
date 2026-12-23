using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>Where one hero is drawn in this frame.</summary>
    public readonly struct HeroPose
    {
        public HeroPose(int entityId, Team team, MapPoint position, MapPoint facing, bool isAlive, bool isBlocking = false)
        {
            EntityId = entityId;
            Team = team;
            Position = position;
            Facing = facing;
            IsAlive = isAlive;
            IsBlocking = isBlocking;
        }

        public int EntityId { get; }
        public Team Team { get; }
        public MapPoint Position { get; }

        /// <summary>Length 1.</summary>
        public MapPoint Facing { get; }

        public bool IsAlive { get; }

        /// <summary>His arms are up and he faces the front of his block (<see cref="HeroSnapshot.IsBlocking"/>).</summary>
        public bool IsBlocking { get; }
    }

    /// <summary>
    /// Places between two snapshots. It never guesses past the newest one, and a hero that the server left out of a snapshot
    /// is not drawn from that tick on until it is in one again. Then he is simply there: nobody glides to a place that he may have
    /// reached unseen.
    /// </summary>
    public static class Interpolation
    {
        // Faster than any hero moves, also in a dash. Whoever is further away was out of sight, dead or put there in between.
        private const float LongestStepMetres = 1f;

        // And after a second without news a hero may have died and come back, or gone home. A dash and some steps are less than this.
        private const float LongestWayMetres = 6f;

        /// <param name="recent">Oldest first. Some may be missing in between.</param>
        /// <param name="tick">Usually <see cref="ServerClock.Shown"/>.</param>
        /// <param name="poses">Emptied first.</param>
        public static void At(IReadOnlyList<SnapshotMessage> recent, double tick, List<HeroPose> poses)
        {
            poses.Clear();
            if (recent.Count == 0) return;
            int at = 0;
            while (at + 1 < recent.Count && recent[at + 1].Tick <= tick) at++;
            SnapshotMessage before = recent[at], after = at + 1 < recent.Count ? recent[at + 1] : null;
            float part = after == null || tick <= before.Tick ? 0f : (float)((tick - before.Tick) / (after.Tick - before.Tick));

            for (int i = 0; i < before.Heroes.Count; i++)
            {
                var hero = before.Heroes[i];
                MapPoint position = MapPoint.From(hero.Position), facing = Unit(hero.Facing);
                bool isAlive = hero.Hp > 0;
                if (after != null && TryFind(after, hero.EntityId, out var next) && HasWalked(hero, next, before.Tick, after.Tick))
                {
                    position = MapPoint.Lerp(position, MapPoint.From(next.Position), part);
                    MapPoint turned = MapPoint.Lerp(facing, Unit(next.Facing), part);
                    // Half way through an about-turn there is no direction.
                    if (turned.Length > 0.1f) facing = turned.Normalized();
                }
                poses.Add(new HeroPose(hero.EntityId, hero.Team, position, facing, isAlive, hero.IsBlocking));
            }
        }

        /// <summary>False for a jump: back to life at the fountain, home by a recall, or further than anybody gets by himself. That is never a way to glide.</summary>
        private static bool HasWalked(in HeroSnapshot hero, in HeroSnapshot next, int from, int to)
        {
            if (hero.Hp > 0 != next.Hp > 0) return false;
            // His recall is over and its time was up. Also when he pressed the button again at home, and when home is only a few steps away.
            if (hero.RecallStartTick is int start && next.RecallStartTick != start && to >= start + RecallStage.ChannelTicks) return false;
            return (MapPoint.From(next.Position) - MapPoint.From(hero.Position)).Length <= System.Math.Min(LongestWayMetres, LongestStepMetres * (to - from));
        }

        /// <summary>By id, never by place in the list: the server may leave heroes out.</summary>
        public static bool TryFind(SnapshotMessage snapshot, int entityId, out HeroSnapshot found)
        {
            for (int i = 0; i < snapshot.Heroes.Count; i++)
            {
                var hero = snapshot.Heroes[i];
                if (hero.EntityId != entityId) continue;
                found = hero;
                return true;
            }
            found = default;
            return false;
        }

        public static bool TryFind(IReadOnlyList<HeroPose> poses, int entityId, out HeroPose found)
        {
            for (int i = 0; i < poses.Count; i++)
            {
                if (poses[i].EntityId != entityId) continue;
                found = poses[i];
                return true;
            }
            found = default;
            return false;
        }

        /// <summary>The way a hero of a snapshot faces, with length 1.</summary>
        public static MapPoint Unit(Vec2 facing) => new MapPoint(facing.X, facing.Y).Normalized();
    }
}
