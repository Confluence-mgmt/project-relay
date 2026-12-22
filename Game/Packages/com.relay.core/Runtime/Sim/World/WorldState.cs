using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Everything a match remembers from one tick to the next. What lives for one tick only is in <see cref="TickData"/>.
    /// Every field must also go into <see cref="WriteTo"/>. A test fails if one is forgotten.
    /// </summary>
    public sealed class WorldState
    {
        /// <summary>Six players: seats 0 to 2 are blue, 3 to 5 red, each team in the order solo, jungle, carry.</summary>
        public const int SeatCount = 6;

        private int _nextEventNumber = 1;
        private int _nextCastId = 1;

        /// <summary>A match at its start: everyone at full HP on their starting spot.</summary>
        /// <param name="seed">The match seed. Nothing in Phase 1 is random yet.</param>
        /// <param name="heroDefs">One hero per seat, in seat order.</param>
        public WorldState(ulong seed, IReadOnlyList<HeroDef> heroDefs)
        {
            if (heroDefs == null) throw new ArgumentNullException(nameof(heroDefs));
            if (heroDefs.Count != SeatCount) throw new ArgumentException($"A match needs {SeatCount} heroes.", nameof(heroDefs));

            Seed = seed;
            Seats = new SeatState[SeatCount];
            Heroes = new HeroState[SeatCount];
            for (int seat = 0; seat < SeatCount; seat++)
            {
                Seats[seat] = new SeatState();
                Heroes[seat] = new HeroState(seat, heroDefs[seat]);
            }
        }

        /// <summary>The tick being worked out. Between steps, the next one to work out. The first is 0.</summary>
        public int Tick { get; set; }

        public ulong Seed { get; }

        /// <summary>By seat number.</summary>
        public SeatState[] Seats { get; private set; }

        /// <summary>In order of entity id, which is also seat order: the hero of seat s is Heroes[s].</summary>
        public HeroState[] Heroes { get; private set; }

        /// <summary>The hero with this entity id, dead or alive. Null when there is none, so untrusted ids are safe to pass.</summary>
        public HeroState? FindHero(int entityId) => entityId >= 1 && entityId <= Heroes.Length ? Heroes[entityId - 1] : null;

        /// <summary>A new id for one attack. Starts at 1 and goes up. Call it in seat order when several start on one tick.</summary>
        public int TakeCastId() => _nextCastId++;

        /// <summary>Used by <see cref="TickData.AddEvent"/>.</summary>
        internal int TakeEventNumber() => _nextEventNumber++;

        /// <summary>A separate match with the same content. Only hero definitions are shared, and those never change.</summary>
        public WorldState Clone()
        {
            var clone = (WorldState)MemberwiseClone();
            clone.Seats = Array.ConvertAll(Seats, s => s.Clone());
            clone.Heroes = Array.ConvertAll(Heroes, h => h.Clone());
            return clone;
        }

        /// <summary>Adds the whole state to a checksum. The field order is fixed. Changing it breaks saved replays.</summary>
        public void WriteTo(StateHasher hasher)
        {
            hasher.Add(Tick);
            hasher.Add(Seed);
            hasher.Add(_nextEventNumber);
            hasher.Add(_nextCastId);
            hasher.AddLength(Seats.Length);
            foreach (var seat in Seats) seat.WriteTo(hasher);
            hasher.AddLength(Heroes.Length);
            foreach (var hero in Heroes) hero.WriteTo(hasher);
        }
    }
}
