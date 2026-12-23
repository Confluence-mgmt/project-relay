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

        /// <summary>When the service ends: so long after the last match everybody can still fetch its result.</summary>
        public TimeSpan FetchTime { get; init; } = TimeSpan.FromSeconds(20);

        /// <summary>A session ends when nobody has used it for so long, and in any case after <see cref="LongestSession"/>.</summary>
        public TimeSpan IdleSession { get; init; } = TimeSpan.FromMinutes(30);

        public TimeSpan LongestSession { get; init; } = TimeSpan.FromHours(12);

        /// <summary>The longest that a question for news is held open.</summary>
        public TimeSpan LongestWait { get; init; } = TimeSpan.FromSeconds(25);

        /// <summary>Results are only in memory until T-101 stores them.</summary>
        public TimeSpan ResultLife { get; init; } = TimeSpan.FromHours(1);

        public int MostResults { get; init; } = 1000;

        /// <summary>Each is a process of its own that needs about a core while it starts.</summary>
        public int MostMatches { get; init; } = 8;

        /// <summary>
        /// Within <see cref="StartsWithin"/>. Whoever starts a match alone with bots and leaves at once, again and again, would keep the machine busy with starting
        /// processes. A start counts for whoever broke it off, and if nobody did, for the leader of the room.
        /// </summary>
        public int StartsPerPlayer { get; init; } = 8;

        public TimeSpan StartsWithin { get; init; } = TimeSpan.FromMinutes(5);

        /// <summary>Of those, the ones that were started from one address. Else one person could take all of them.</summary>
        public int MatchesPerAddress { get; init; } = 4;

        /// <summary>A match in which nobody has had his seat for so long can go when others need its place. One in which all have pressed "leave" can go at once.</summary>
        public TimeSpan EmptyFor { get; init; } = TimeSpan.FromSeconds(20);

        public int MostRooms { get; init; } = 500;

        /// <summary>
        /// From one address. One more only takes the place of one that nobody uses, see <see cref="UnusedSession"/>. If there is none, the new one is refused: many
        /// people can be behind one address, and none of them may be thrown out by another.
        /// </summary>
        public int SessionsPerAddress { get; init; } = 32;

        /// <summary>A session outside of any room that nobody has used for so long can go when others need the place. A window asks more often than that.</summary>
        public TimeSpan UnusedSession { get; init; } = TimeSpan.FromSeconds(40);

        public int ConnectionsPerAddress { get; init; } = 64;

        /// <summary>Requests of one player, and of one address without a session: so many at once, and so many more each second.</summary>
        public (int Burst, int PerSecond) PlayerRate { get; init; } = (40, 15);

        public (int Burst, int PerSecond) StrangerRate { get; init; } = (30, 5);

        /// <summary>How strong the bots of a new room are, until its leader chooses. One of <see cref="RoomSettings.BotLevels"/>.</summary>
        public string Bots { get; init; } = "regular";

        /// <summary>Null for a whole match. Tests want a short one.</summary>
        public int? TickLimit { get; init; }

        private static IReadOnlyList<RoomHero> Playable() =>
            new RoomSettings().Heroes.Where(h => HeroKinds.Named(h.Id) != null).ToArray();
    }
}
