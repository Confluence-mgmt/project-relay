using System.Globalization;
using System.Text.Json;
using Relay.Rooms;

namespace Relay.Rooms.Tests
{
    /// <summary>A book of rooms with players a, b, c and so on, a clock by hand and chance that can be repeated.</summary>
    internal sealed class Table : IRoomChance
    {
        private readonly Random _random;
        private ulong _matches;
        private int _requests, _previews;

        public Table(RoomSettings? settings = null, int seed = 1)
        {
            _random = new Random(seed);
            Book = new RoomBook(settings ?? new RoomSettings(), this);
        }

        public RoomBook Book { get; }
        public long Now { get; private set; } = 1_000_000;

        public int Below(int limit) => _random.Next(limit);
        public ulong NewMatchId() => ++_matches;

        public Guid NewId() => new Guid(++_requests, 0, 0, new byte[8]);

        /// <summary>Everyone named here keeps asking meanwhile, as a client does.</summary>
        public Table Wait(long ms, string players = "")
        {
            for (long end = Now + ms; Now < end;)
            {
                Now = Math.Min(end, Now + 1_000);
                foreach (char player in players) Look(player);
            }
            Book.Advance(Now);
            return this;
        }

        public RoomAnswer Look(char player) => Book.Look(Id(player), Now);
        public RoomView See(char player) => Look(player).Room ?? throw new InvalidOperationException($"{player} is in no room.");
        public RoomAnswer Open(char player) => Book.Open(Id(player), NewId(), Now);
        public RoomAnswer Join(char player, string code) => Book.Join(Id(player), NewId(), code, Now);

        /// <summary>With what he sees at this moment.</summary>
        public RoomOutcome Do(char player, RoomAction action, int seat = -1, string? hero = null, int guest = 0) =>
            Send(player, new RoomRequest(NewId(), See(player).Revision, action, seat, hero, guest, ++_previews)).Outcome;
        public RoomAnswer Send(char player, RoomRequest request) => Book.Do(Id(player), request, Now);

        public void All(string players, RoomAction action)
        {
            foreach (char player in players) Assert.Equal((player, RoomOutcome.Done), (player, Do(player, action)));
        }

        public static PlayerId Id(char player) => new PlayerId($"player-{player}");
        public static string Text(object? view) => string.Create(CultureInfo.InvariantCulture, $"{JsonSerializer.Serialize(view)}");

        /// <summary>One room with these players, in the seats from 0 on.</summary>
        public static Table With(string players, RoomSettings? settings = null)
        {
            var table = new Table(settings);
            string code = table.Open(players[0]).Room!.Code;
            foreach (char player in players[1..]) Assert.Equal(RoomOutcome.Done, table.Join(player, code).Outcome);
            return table;
        }
    }
}
