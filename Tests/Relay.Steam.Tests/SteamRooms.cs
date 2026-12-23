using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Relay.Client;
using Relay.Client.Rooms;
using Relay.Service;
using Relay.Steam.Server;

namespace Relay.Steam.Tests
{
    /// <summary>
    /// The real match server of the service, each on a thread in here and not in a process of its own: a pretended Steam lives in one process only. Everything else is as it will be, the lines that
    /// the two say to each other too.
    /// </summary>
    internal sealed class ThreadServers(Func<IMatchDoor> door) : IMatchServers
    {
        public ConcurrentQueue<string> Lines { get; } = new();

        public IMatchServer Start(MatchOrder order, Action<MatchLine> said, Action gone)
        {
            var server = new One(Lines);
            server.Tell(new MatchLine(MatchWord.Play, order));
            new Thread(() =>
            {
                try { MatchServer.Run(server.In, new Out(line => { Lines.Enqueue(line); said(MatchLine.Read(line)!); }), door, () => { }); }
                catch (Exception e) { Lines.Enqueue($"the match server fell over: {e}"); }
                gone();
            }) { IsBackground = true }.Start();
            return server;
        }

        private sealed class One(ConcurrentQueue<string> lines) : IMatchServer
        {
            private readonly BlockingCollection<string> _lines = new();
            public Pipe In => new(_lines);

            public void Tell(MatchLine line)
            {
                lines.Enqueue(line.ToString());
                try { _lines.Add(line.ToString()); }
                catch (InvalidOperationException) { }
            }

            public void Kill() => _lines.CompleteAdding();
        }

        internal sealed class Pipe(BlockingCollection<string> lines) : TextReader
        {
            public override string? ReadLine() => lines.TryTake(out string? line, Timeout.Infinite) ? line : null;
        }

        private sealed class Out(Action<string> said) : TextWriter
        {
            public override Encoding Encoding => Encoding.UTF8;
            public override void WriteLine(string? line) => said(line!);
            public override void WriteLine(object? line) => said(line!.ToString()!);
        }
    }

    /// <summary>A room service with a pretended Steam, whose match servers can only be reached over that Steam.</summary>
    internal sealed class SteamRooms : IAsyncDisposable
    {
        private readonly SteamIdentity _identity;
        private uint _servers;

        private SteamRooms(PretendSteam steam)
        {
            Steam = steam;
            _identity = new SteamIdentity(steam.Open(ServerId(0)));
            Servers = new ThreadServers(() => new SteamDoor(LastServer = steam.Open(ServerId(Interlocked.Increment(ref _servers)))));
        }

        public PretendSteam Steam { get; }
        public ThreadServers Servers { get; }
        public PretendSteam.Side? LastServer { get; private set; }
        public ConcurrentQueue<string> Log { get; } = new();
        public ServiceHost Host { get; private set; } = null!;

        public static ulong ServerId(uint number) => 0x0140000100000000UL + 9 + number;

        public static async Task<SteamRooms> OpenAsync(int ticks, IMatchServers? servers = null)
        {
            var rooms = new SteamRooms(new PretendSteam { Lost = 3, Late = 5 });
            rooms.Host = await ServiceHost.StartAsync(new ServiceSettings { TickLimit = ticks, Bots = "beginner" }, rooms._identity, servers ?? rooms.Servers, rooms.Log.Enqueue, 0, null);
            return rooms;
        }

        public async ValueTask DisposeAsync()
        {
            await Host.DisposeAsync();
            _identity.Dispose();
        }
    }

    /// <summary>One player at home: his Steam program and the game.</summary>
    internal sealed class SteamFriend : IDisposable
    {
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private readonly SteamProof _proof;
        private readonly SteamHub _hub;

        public SteamFriend(SteamRooms rooms, uint number, string name)
        {
            Steam = rooms.Steam.Open(PretendSteam.Player(number), name);
            (_proof, _hub) = (new SteamProof(Steam), new SteamHub(Steam));
            Client = new RoomClient(rooms.Host.Address, _proof.GetAsync);
        }

        public PretendSteam.Side Steam { get; }
        public RoomClient Client { get; }
        public MatchClient? Match { get; private set; }

        public void Enter(MatchSeat seat, Relay.Protocol.IChannel? channel = null) => Match = new MatchClient(channel ?? _hub.Connect(seat.SteamId, seat.Port), seat.MatchId, seat.Seat, seat.Token, null);

        public static async Task UntilAsync(IReadOnlyList<SteamFriend> friends, Func<bool> isSo, string what)
        {
            for (var end = DateTime.UtcNow.AddSeconds(60); ;)
            {
                foreach (var friend in friends)
                {
                    friend._proof.Update(Clock.ElapsedMilliseconds);
                    friend.Client.Update(Clock.ElapsedMilliseconds);
                    friend.Match?.Update(Clock.ElapsedMilliseconds);
                }
                if (isSo()) return;
                Assert.True(DateTime.UtcNow < end, $"Too long: {what}. {string.Join(", ", friends.Select(f => $"{f.Steam.Name} {f.Client.Status} {f.Client.LastFault} {f.Client.Room?.Phase} {f.Match?.Status} {f.Match?.State.JoinRefusal}"))}");
                await Task.Delay(5);
            }
        }

        public async Task<T> DoneAsync<T>(T request) where T : Relay.Client.Rooms.RoomRequest
        {
            await UntilAsync(new[] { this }, () => request.IsDone, "an answer");
            return request;
        }

        public async Task DoAsync(RoomAction action, string? hero = null) => Assert.Equal(RoomOutcome.Done, (await DoneAsync(Client.Do(action, hero: hero))).Outcome);

        public void Dispose()
        {
            Client.Dispose();
            _proof.Dispose();
            _hub.Dispose();
        }
    }
}
