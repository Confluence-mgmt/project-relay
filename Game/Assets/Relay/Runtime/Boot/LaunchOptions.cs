using System;
using System.Globalization;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>What scripts/play-duel.ps1 tells the game when it starts it. Anything missing or wrong is left at its default.</summary>
    public sealed class LaunchOptions
    {
        public const string SeatArgument = "-relay-seat", PortArgument = "-relay-port", MatchArgument = "-relay-match", PlaceArgument = "-relay-place", KitArgument = "-relay-kit", MapArgument = "-relay-map", NameArgument = "-relay-name", TestArgument = "-relay-test", ServiceArgument = "-relay-service";

        private LaunchOptions() { }

        /// <summary>0 to 5. Null: the player chooses blue or red in the game.</summary>
        public int? Seat { get; private set; }

        public int Port { get; private set; } = 47600;

        public ulong MatchId { get; private set; } = 1;

        /// <summary>Where on the screen the window goes: "left", "right" or "middle". Null leaves it alone.</summary>
        public string Place { get; private set; }

        /// <summary>
        /// The kit the server plays with: "practice" has Dragon Kick from the start, "real" from 01:30. As for the server, it is the
        /// real one unless something else is said.
        /// </summary>
        public bool IsPractice { get; private set; }

        /// <summary>The map the server plays on: "full" is a whole match with minions, gates and camps, anything else a duel.</summary>
        public bool IsMatch { get; private set; }

        /// <summary>What the others see. Null: the server finds a name.</summary>
        public string Name { get; private set; }

        /// <summary>Whether the window also shows what is only for us who build it.</summary>
        public bool IsTesting { get; private set; }

        /// <summary>Where the room service is. Null: no screens around the match, and the seat comes from the options or the keyboard.</summary>
        public Uri Service { get; private set; }

        public static LaunchOptions Read(string[] arguments)
        {
            var options = new LaunchOptions();
            if (int.TryParse(After(SeatArgument), NumberStyles.None, CultureInfo.InvariantCulture, out int seat) && seat < WorldState.SeatCount) options.Seat = seat;
            if (int.TryParse(After(PortArgument), NumberStyles.None, CultureInfo.InvariantCulture, out int port) && port >= 1 && port <= 65535) options.Port = port;
            if (ulong.TryParse(After(MatchArgument), NumberStyles.None, CultureInfo.InvariantCulture, out ulong match)) options.MatchId = match;
            string place = After(PlaceArgument);
            if (place == "left" || place == "right" || place == "middle") options.Place = place;
            if (Uri.TryCreate(After(ServiceArgument), UriKind.Absolute, out Uri service) && (service.Scheme == Uri.UriSchemeHttps || service.Scheme == Uri.UriSchemeHttp && service.IsLoopback)) options.Service = service;
            options.IsPractice = After(KitArgument) == "practice";
            options.IsMatch = After(MapArgument) == "full" || options.Service != null; // its matches are whole ones
            options.Name = After(NameArgument);
            options.IsTesting = Array.IndexOf(arguments, TestArgument) >= 0;
            return options;

            string After(string name)
            {
                int at = Array.IndexOf(arguments, name);
                return at >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : null;
            }
        }
    }
}
