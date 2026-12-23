using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The walls and brush of a map, and who can see what across them. It never changes and holds no match state.
    /// People count as being where their center is: someone is in brush when their center is in it, edge included.
    /// These answers are about enemies and neutrals. A team always knows where its own units are, so do not ask for those.
    /// </summary>
    public sealed class SightMap
    {
        private readonly MapRect[] _walls;
        private readonly MapRect[] _brush;

        public SightMap(IReadOnlyCollection<MapRect> walls, IReadOnlyCollection<MapRect> brush)
        {
            _walls = new List<MapRect>(walls).ToArray();
            _brush = new List<MapRect>(brush).ToArray();
        }

        /// <summary>True when at least one of the viewers sees the target. Their order does not matter.</summary>
        public bool TeamSees(ReadOnlySpan<Viewer> viewers, Vec2 target, bool revealed)
        {
            foreach (Viewer viewer in viewers)
                if (CanSee(viewer, target, revealed)) return true;
            return false;
        }

        /// <summary>
        /// True when the target is in range, not hidden by brush, and no wall touches the line between the two centers.
        /// <paramref name="revealed"/> (see <see cref="Vision.IsRevealed"/>) and being close undo brush only.
        /// Neither one adds range or looks through a wall.
        /// </summary>
        public bool CanSee(Viewer viewer, Vec2 target, bool revealed)
        {
            if (!Ranges.InRange(viewer.Position, target, viewer.RadiusMm)) return false;
            if (!revealed && BrushHides(viewer.Position, target)) return false;
            foreach (MapRect wall in _walls)
                if (wall.Touches(viewer.Position, target)) return false;
            return true;
        }

        /// <summary>
        /// Call this when someone attacks, and keep the result as their new reveal end. From brush it is
        /// <see cref="Vision.RevealTicks"/> after <paramref name="tick"/>. From open ground it is the old value, unchanged.
        /// Start with 0. The reveal stays on the attacker wherever they go next.
        /// </summary>
        public int RevealEnd(Vec2 attacker, int tick, int currentEnd)
        {
            foreach (MapRect patch in _brush)
                if (patch.Contains(attacker)) return Math.Max(currentEnd, tick + Vision.RevealTicks);
            return currentEnd;
        }

        /// <summary>
        /// Call this once in every tick for everyone, and keep the result as their new reveal end. Who has shown himself hides again only outside: as long
        /// as he stays in brush his reveal does not run out, and it lasts <see cref="Vision.RevealTicks"/> from the last tick in it. Otherwise he could
        /// shoot out of it all match long and be gone after every shot. Without a reveal, or on open ground, it is the old value.
        /// </summary>
        public int Linger(Vec2 place, int tick, int currentEnd) => Vision.IsRevealed(currentEnd, tick) ? RevealEnd(place, tick, currentEnd) : currentEnd;

        // Where patches overlap, sharing any one of them is enough to see each other.
        private bool BrushHides(Vec2 viewer, Vec2 target)
        {
            bool inBrush = false;
            foreach (MapRect patch in _brush)
            {
                if (!patch.Contains(target)) continue;
                if (patch.Contains(viewer)) return false;
                inBrush = true;
            }
            return inBrush && !Ranges.InRange(viewer, target, Vision.BrushSeeThroughMm);
        }
    }
}
