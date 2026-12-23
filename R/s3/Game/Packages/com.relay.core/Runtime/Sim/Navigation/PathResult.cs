namespace Relay.Sim
{
    public enum PathResult
    {
        /// <summary>The goal can be stood on, but there is no way to it. Or there is nowhere to stand at all.</summary>
        NoRoute = 0,

        /// <summary>The route ends on the goal.</summary>
        Goal = 1,

        /// <summary>The goal is blocked or outside the grid. The route ends on the nearest cell that can be reached.</summary>
        NearestToGoal = 2,
    }
}
