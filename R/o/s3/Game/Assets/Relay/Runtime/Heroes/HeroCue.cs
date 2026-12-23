namespace Relay.Game
{
    public enum CueKind
    {
        /// <summary>A move began, <see cref="HeroCue.Late"/> ticks ago. It may be predicted.</summary>
        Began,

        /// <summary>A move ended before its time: what still sounds of it has to stop.</summary>
        BrokenOff,

        /// <summary>From here on only what the server said. A blow hit <see cref="HeroCue.TargetId"/>.</summary>
        Hit,
        Executed,

        /// <summary>The hero blocked a blow.</summary>
        Blocked,
        Stunned,
        Died,
    }

    /// <summary>
    /// Something to be heard. Nothing listens yet: Tools/sound (T-089) has the table that says what sounds when, and whoever plays it reads
    /// <see cref="HeroStage.Cues"/> once a frame.
    /// </summary>
    public readonly struct HeroCue
    {
        internal HeroCue(CueKind kind, Move move, int heroId, int targetId, int blow, float metres, double late, MapPoint place)
        {
            Kind = kind;
            Move = move;
            HeroId = heroId;
            TargetId = targetId;
            Blow = blow;
            Metres = metres;
            Late = late;
            Place = place;
        }

        public CueKind Kind { get; }

        /// <summary>The move that it belongs to.</summary>
        public Move Move { get; }

        /// <summary>Who did it. For the last three kinds: to whom it happened.</summary>
        public int HeroId { get; }

        public int TargetId { get; }

        /// <summary>For a hit: which blow of the move, from 0.</summary>
        public int Blow { get; }

        /// <summary>For a basic attack: how far away the target is.</summary>
        public float Metres { get; }

        /// <summary>Ticks since it happened. More than a few: he came into sight in the middle of it.</summary>
        public double Late { get; }

        public MapPoint Place { get; }
    }
}
