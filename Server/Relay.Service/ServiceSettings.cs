using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;
using Relay.Rooms;

namespace Relay.Service
{
    /// <summary>All numbers of the service. Those of SPEC sections 22 and 39 say so.</summary>
    public sealed class ServiceSettings
    {
        /// <summary>Only heroes that can be played. A room must never promise one that a match server does not know.</summary>
        public RoomSettings Rooms { get; init; } = new RoomSettings { Heroes = Playable() };

        /// <summary>SPEC section 22: a match server that is not ready by then never will be.</summary>
        public TimeSpan ReadyWithin { get; init; } = TimeSpan.FromSeconds(30);

        /// <summary>SPEC section 22: so long without a heartbeat and the match is void. After half of it the log says so.</summary>
        public TimeSpan SilentFor { get; init; } = TimeSpan.FromSeconds(30);

        /// <summary>SPEC section 22: a seat token.</summary>
        public TimeSpan TicketLife { get; init; } = TimeSpan.FromSeconds(60);

        /// <summary>How often time passes for rooms and matches. What a player does is seen at once.</summary>
        public TimeSpan TickEvery { get; init; } = TimeSpan.FromMilliseconds(250);

        /// <summary>For the match server to say goodbye to its clients after the result.</summary>
        public TimeSpan GoodbyeTime { get; init; } = TimeSpan.FromSeconds(15);

        /// <summary>A session ends when nobody has used it for so long, and in any case after <see cref="LongestSession"/>.</summary>
        public TimeSpan IdleSession { get; init; } = TimeSpan.FromMinutes(30);

        public TimeSpan LongestSession { get; init; } = TimeSpan.FromHours(12);

        /// <summary>The longest that a question for news is held open.</summary>
        public TimeSpan LongestWait { get; init; } = TimeSpan.FromSeconds(25);

        /// <summary>Results are only in memory until T-101 stores them.</summary>
        public TimeSpan ResultLife { get; init; } = TimeSpan.FromHours(1);

        /// <summary>Each is a process of its own that needs about a core while it starts.</summary>
        public int MostMatches { get; init; } = 8;

        /// <summary>
        /// Of one player within <see cref="StartsWithin"/>. Whoever starts a match alone with bots and leaves at once, again and again, would keep the machine busy with
        /// starting processes.
        /// </summary>
        public int StartsPerPlayer { get; init; } = 8;

        public TimeSpan StartsWithin { get; init; } = TimeSpan.FromMinutes(5);

        public int MostRooms { get; init; } = 500;

        /// <summary>From one address. One more, and its oldest is over. So nobody can use up the room of others.</summary>
        public int SessionsPerAddress { get; init; } = 32;

        public int ConnectionsPerAddress { get; init; } = 64;

        /// <summary>Requests of one player, and of one address without a session: so many at once, and so many more each second.</summary>
        public (int Burst, int PerSecond) PlayerRate { get; init; } = (40, 15);

        public (int Burst, int PerSecond) StrangerRate { get; init; } = (30, 5);

        /// <summary>Of the bots in empty seats, as for <c>--bots</c> of the match server.</summary>
        public string Bots { get; init; } = "regular";

        /// <summary>Null for a whole match. Tests want a short one.</summary>
        public int? TickLimit { get; init; }

        private static IReadOnlyList<RoomHero> Playable() =>
            new RoomSettings().Heroes.Where(h => HeroKinds.Named(h.Id) != null).ToArray();
    }
}
