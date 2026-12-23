namespace Relay.Sim
{
    /// <summary>Something that sees for its team: a hero, a minion, a structure or a beacon.</summary>
    public readonly struct Viewer
    {
        /// <summary>Its center.</summary>
        public readonly Vec2 Position;

        /// <summary>How far it sees, edge included. The usual values are in <see cref="Vision"/>.</summary>
        public readonly int RadiusMm;

        public Viewer(Vec2 position, int radiusMm)
        {
            Position = position;
            RadiusMm = radiusMm;
        }
    }
}
