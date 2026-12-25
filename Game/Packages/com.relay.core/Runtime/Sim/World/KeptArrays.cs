using System;

namespace Relay.Sim
{
    /// <summary>
    /// Arrays for something that a hero has, such as his route, used again and again so that a tick makes nothing new. Each hero has one for each length.
    /// So what he had is written over, and whoever wants to keep it has to copy it, as <see cref="HeroState.Clone"/> does.
    /// It is only working memory of whoever holds it: a match goes on the same with a new one.
    /// </summary>
    internal sealed class KeptArrays<T>
    {
        private const int Longest = 16; // longer ones are rare, and made anew

        private readonly HeroState?[] _owners = new HeroState?[WorldState.SeatCount]; // the same seat of another world is somebody else
        private readonly T[][][] _arrays = new T[WorldState.SeatCount][][];

        /// <summary>Whatever was in it is still there: write all of it.</summary>
        public T[] For(HeroState hero, int length)
        {
            if (length > Longest) return new T[length];
            if (_owners[hero.Seat] != hero)
            {
                _owners[hero.Seat] = hero;
                var all = new T[Longest + 1][];
                for (int i = 0; i < all.Length; i++) all[i] = i == 0 ? Array.Empty<T>() : new T[i];
                _arrays[hero.Seat] = all;
            }
            return _arrays[hero.Seat][length];
        }
    }
}
