namespace Relay.Sim
{
    /// <summary>
    /// The way of one camp around walls. It is kept because a search is slow, and it belongs to the state because a new search from
    /// halfway would not always give the same way.
    /// </summary>
    public struct CampPath
    {
        /// <summary>The turns that were still ahead when it last walked. The last one is where the walk ends. Null when it has not walked.</summary>
        public Vec2[]? Route { get; set; }

        /// <summary>Where <see cref="Route"/> leads. Whoever it follows may be somewhere else by now.</summary>
        public Vec2 RouteGoal { get; set; }

        /// <summary>The first tick on which it may search again.</summary>
        public int NextSearchTick { get; set; }

        internal readonly CampPath Clone()
        {
            var clone = this;
            clone.Route = (Vec2[]?)Route?.Clone();
            return clone;
        }

        internal readonly void WriteTo(StateHasher hasher)
        {
            int length = Route?.Length ?? 0;
            hasher.AddLength(length);
            for (int i = 0; i < length; i++)
            {
                hasher.Add(Route![i].X);
                hasher.Add(Route[i].Y);
            }
            hasher.Add(RouteGoal.X);
            hasher.Add(RouteGoal.Y);
            hasher.Add(NextSearchTick);
        }
    }
}
