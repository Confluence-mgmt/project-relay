using System;
using System.Globalization;
using Relay.Protocol;

namespace Relay.Client.Rooms
{
    /// <summary>What went wrong before the rooms themselves could say anything.</summary>
    public enum RoomProblem
    {
        None,

        /// <summary>The service cannot be reached, or is silent. For a press: nobody knows whether it counted. The room shows it as soon as there is news.</summary>
        NoAnswer,

        /// <summary>It asks us to come back later. This client does so by itself.</summary>
        Busy,

        /// <summary>Too many people from this address are signed in. This client goes on trying.</summary>
        TooManyFromHere,

        /// <summary>The game has to be updated.</summary>
        WrongVersion,

        /// <summary>The service does not believe who he is.</summary>
        WrongProof,

        /// <summary>The same person has signed in with another window, again and again. One of the two has to give in, and it is this one.</summary>
        SignedInElsewhere,

        TooManyRooms,

        /// <summary>The service will stop soon. What is being played goes on, and nothing new starts.</summary>
        ServiceIsEnding,
        NoSuchMatch,

        /// <summary>A newer choice has taken the place of this one before it was sent.</summary>
        Replaced,

        /// <summary>One side says something that the other does not understand. That is a fault in the program.</summary>
        Misunderstood,
    }

    /// <summary>Something that was asked of the service. It changes only in <see cref="RoomClient.Update"/>.</summary>
    public abstract class RoomRequest
    {
        private protected RoomRequest(string path, byte[]? body, long lifeMs) => (Path, Body, LifeMs) = (path, body, lifeMs);

        public bool IsDone { get; private set; }

        /// <summary>None when the service has answered.</summary>
        public RoomProblem Problem { get; private set; }

        internal string Path { get; }

        /// <summary>Null for a GET.</summary>
        internal byte[]? Body { get; }

        internal long LifeMs { get; }

        /// <summary>Counted from the first <see cref="RoomClient.Update"/> that sees it: before that nobody knows what time it is.</summary>
        internal long? GiveUpAt { get; set; }

        internal long NotBefore { get; set; }
        internal int Tries { get; set; }

        /// <summary>Those come in the order in which they were made. The others may overtake.</summary>
        internal virtual bool IsPress => false;

        internal void Finish(RoomProblem problem = RoomProblem.None) => (IsDone, Problem) = (true, problem);

        /// <summary>Throws FormatException when it is not what the contract says.</summary>
        /// <returns>False when it has to be asked again in a moment.</returns>
        internal abstract bool Read(JsonNode answer);
    }

    /// <summary>One press of a button. It is sent again until there is an answer, and counts once.</summary>
    public sealed class RoomPress : RoomRequest
    {
        internal RoomPress(string path, byte[]? body, long lifeMs, bool isPreview = false) : base(path, body, lifeMs) => IsPreview = isPreview;

        /// <summary>What the room says to it. Null as long as it is open, and when there is a <see cref="RoomRequest.Problem"/>.</summary>
        public RoomOutcome? Outcome { get; private set; }

        internal bool IsPreview { get; }
        internal override bool IsPress => true;

        internal void Finish(RoomOutcome outcome)
        {
            Outcome = outcome;
            Finish();
        }

        internal override bool Read(JsonNode answer)
        {
            Outcome = answer.Enum<RoomOutcome>("outcome");
            return true;
        }
    }

    /// <summary>The way into a match. It waits until the match server is ready.</summary>
    public sealed class SeatRequest : RoomRequest
    {
        private const string SteamHost = "steam:";

        internal SeatRequest(ulong matchId, byte[] body, long lifeMs) : base($"/v1/matches/{matchId}/connect", body, lifeMs) => MatchId = matchId;

        public ulong MatchId { get; }

        /// <summary>Join at once: the token is good for a minute, and once.</summary>
        public MatchSeat? Seat { get; private set; }

        internal override bool Read(JsonNode answer)
        {
            switch (answer.Text("outcome"))
            {
                case "Starting": return false;
                case "NoSuchMatch":
                    Finish(RoomProblem.NoSuchMatch);
                    return true;
                case "Done":
                    if (answer.MatchId("matchId") != MatchId) throw new FormatException();
                    string host = answer.Text("host");
                    ulong steam = 0;
                    if (host.StartsWith(SteamHost, StringComparison.Ordinal) && (!ulong.TryParse(host.Substring(SteamHost.Length), NumberStyles.None, CultureInfo.InvariantCulture, out steam) || steam == 0))
                        throw new FormatException();
                    Seat = new MatchSeat(host, steam, answer.Whole("port", 1, ushort.MaxValue), MatchId, answer.Whole("seat", 0, 5), Hex.Bytes(answer.Text("token")));
                    return true;
                default: throw new FormatException();
            }
        }
    }

    /// <summary>
    /// Where a match runs, and what lets this player in. With it goes a new channel, and a <c>MatchClient</c> with this token. Lost the connection? Ask for another one.
    /// </summary>
    public sealed class MatchSeat
    {
        internal MatchSeat(string host, ulong steamId, int port, ulong matchId, int seat, byte[] token) => (Host, SteamId, Port, MatchId, Seat, Token) = (host, steamId, port, matchId, seat, token);

        /// <summary>An address. Not for a match over Steam, that has a <see cref="SteamId"/>.</summary>
        public string Host { get; }

        /// <summary>The Steam number of the match server, to connect to over Steam. 0 when it has an address.</summary>
        public ulong SteamId { get; }

        public int Port { get; }
        public ulong MatchId { get; }
        public int Seat { get; }

        /// <summary>Whoever has it can take the seat, so it goes into no log and no text.</summary>
        public ReadOnlyMemory<byte> Token { get; }
    }

    public sealed class ResultRequest : RoomRequest
    {
        internal ResultRequest(ulong matchId, long lifeMs) : base($"/v1/matches/{matchId}/result", null, lifeMs) { }

        /// <summary>Null while the match runs, and when there is a <see cref="RoomRequest.Problem"/>.</summary>
        public MatchOutcome? Outcome { get; private set; }

        public FinishReason? Reason { get; private set; }

        /// <summary>The last tick of the match.</summary>
        public int Tick { get; private set; }

        internal override bool Read(JsonNode answer)
        {
            var outcome = answer.EnumOrNull<MatchOutcome>("outcome");
            (Reason, Tick) = (answer.EnumOrNull<FinishReason>("reason"), answer.Whole("tick", 0, int.MaxValue));
            Outcome = outcome;
            return true;
        }
    }
}
