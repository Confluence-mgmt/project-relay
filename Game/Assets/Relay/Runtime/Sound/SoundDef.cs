namespace Relay.Game
{
    /// <summary>Which slider of the settings a sound hangs on.</summary>
    public enum SoundGroup
    {
        Fight,
        Interface,
        Music,
        Surroundings,
    }

    /// <summary>One sound of Tools/sound/sounds.toml, where the words are explained.</summary>
    public sealed class SoundDef
    {
        public readonly string Name;
        public readonly int Takes, Rank, Most;

        /// <summary>In dB, 0 or less.</summary>
        public readonly float Volume;

        /// <summary>Semitones up or down, by chance.</summary>
        public readonly float Pitch;

        /// <summary>Milliseconds into the file at which the thing happens that the picture shows.</summary>
        public readonly float Mark;
        public readonly SoundGroup Group;
        public readonly bool InOrder, Ducks, Flight;

        public SoundDef(string name, int takes, float volume, float pitch, float mark, int rank, int most, SoundGroup group, bool inOrder = false, bool ducks = false, bool flight = false)
        {
            Name = name;
            Takes = takes;
            Volume = volume;
            Pitch = pitch;
            Mark = mark;
            Rank = rank;
            Most = most;
            Group = group;
            InOrder = inOrder;
            Ducks = ducks;
            Flight = flight;
        }
    }

    /// <summary>What sounds on a tick of a move, or when a blow of it hits.</summary>
    public readonly struct SoundRow
    {
        public readonly Sound Sound;

        /// <summary>Instead of it: from the second time on, on a minion, on a gate. The same sound where the table says nothing.</summary>
        public readonly Sound Again, Minion, Gate;

        /// <summary>Besides it, when the blow finished somebody off.</summary>
        public readonly Sound? Also;

        /// <summary>Besides it, when the blow was a critical one.</summary>
        public readonly Sound? Crit;

        /// <summary>Ticks after the move began.</summary>
        public readonly float At;

        /// <summary>The blow, from 1, that the server has to confirm first. 0: it needs nobody's word.</summary>
        public readonly int Hit;

        public SoundRow(Sound sound, float at, int hit, Sound? again = null, Sound? also = null, Sound? minion = null, Sound? gate = null, Sound? crit = null)
        {
            Sound = sound;
            At = at;
            Hit = hit;
            Again = again ?? sound;
            Also = also;
            Crit = crit;
            Minion = minion ?? sound;
            Gate = gate ?? sound;
        }
    }
}
