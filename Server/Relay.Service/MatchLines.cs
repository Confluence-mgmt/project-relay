using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Relay.Service
{
    /// <summary>What a match server and the service say to each other, one line of JSON each, over the input and output of the process.</summary>
    internal enum MatchWord
    {
        /// <summary>The service, first of all: what to play.</summary>
        Play,

        /// <summary>The service: somebody may take this seat with a token that has this hash. Over Steam only from this account.</summary>
        Ticket,

        /// <summary>The match server: it knows of that ticket.</summary>
        Ticketed,

        /// <summary>The match server: players can connect to this port, on this machine or at this Steam number.</summary>
        Ready,

        /// <summary>The match server, every second.</summary>
        Beat,

        /// <summary>The match server: a player has taken his seat. Once for each connection, so also when he comes back while the one before still lives.</summary>
        Seated,

        /// <summary>The match server: nobody is in this seat any more.</summary>
        Unseated,

        /// <summary>The match server: everyone was there at the same moment, and the first tick is played.</summary>
        Started,

        /// <summary>The match server: the one result.</summary>
        Ended,

        /// <summary>The match server: a line for the log.</summary>
        Note,
    }

    /// <summary>Only what belongs to the <paramref name="Word"/> is set.</summary>
    internal sealed record MatchLine(MatchWord Word, MatchOrder? Order = null, int Seat = 0, string? Name = null, string? Hash = null, long LifeMs = 0, int Port = 0,
        string? Outcome = null, string? Reason = null, int Tick = 0, string? Text = null, ulong Steam = 0)
    {
        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
            Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        };

        public override string ToString() => JsonSerializer.Serialize(this, Json);

        /// <summary>Null for a line that is none.</summary>
        public static MatchLine? Read(string text)
        {
            try { return JsonSerializer.Deserialize<MatchLine>(text, Json); }
            catch (JsonException) { return null; }
        }
    }

    /// <param name="Heroes">One for each seat, by name.</param>
    /// <param name="People">The match begins when so many have taken their seats.</param>
    internal sealed record MatchOrder(ulong MatchId, ulong Seed, IReadOnlyList<string> Heroes, int People, string Bots, int? TickLimit);
}
