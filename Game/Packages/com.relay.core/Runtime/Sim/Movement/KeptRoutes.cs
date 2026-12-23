using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The arrays for <see cref="HeroState.Route"/>, used again and again: whoever chases gets a new way on every tick. Each hero has one array for each length.
    /// So what stood in his route is written over, and whoever wants to keep it has to copy it, as <see cref="HeroState.Clone"/> does.
    /// </summary>
    internal sealed class KeptRoutes
    {
        private const int Longest = 16; // longer ones are rare, and made anew

        private readonly HeroState?[] _owners = new HeroState?[WorldState.SeatCount]; // the same seat of another world is somebody else
        private readonly Vec2[]?[][] _arrays = new Vec2[WorldState.SeatCount][][];

        /// <summary>Straight there.</summary>
        public Vec2[] To(HeroState hero, Vec2 goal)
        {
            var route = For(hero, 1);
            route[0] = goal;
            return route;
        }

        public Vec2[] Of(HeroState hero, List<Vec2> turns)
        {
            if (turns.Count == 0) return Array.Empty<Vec2>();
            var route = For(hero, turns.Count);
            turns.CopyTo(route);
            return route;
        }

        /// <summary>His route without its first turns.</summary>
        /// <param name="from">At least 1.</param>
        public Vec2[] Rest(HeroState hero, int from)
        {
            Vec2[] all = hero.Route;
            var rest = For(hero, all.Length - from);
            Array.Copy(all, from, rest, 0, rest.Length);
            return rest;
        }

        private Vec2[] For(HeroState hero, int length)
        {
            if (length > Longest) return new Vec2[length];
            if (_owners[hero.Seat] != hero)
            {
                _owners[hero.Seat] = hero;
                _arrays[hero.Seat] = new Vec2[Longest + 1][];
            }
            return _arrays[hero.Seat][length] ??= new Vec2[length];
        }
    }
}
