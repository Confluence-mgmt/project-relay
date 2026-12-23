using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Relay.Client;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Rooms;

namespace Relay.Service.Tests
{
    /// <summary>A service for one test, with everything that it wrote into its log.</summary>
    internal sealed class Place : IAsyncDisposable
    {
        public required ServiceHost Host { get; init; }
        public ConcurrentQueue<string> Log { get; init; } = new();
        public string AllLog => string.Join('\n', Log);

        /// <param name="servers">Null for real match servers in processes of their own.</param>
        public static async Task<Place> OpenAsync(ServiceSettings? settings = null, IMatchServers? servers = null, TimeProvider? time = null, IIdentityCheck? identity = null)
        {
            var log = new ConcurrentQueue<string>();
            return new Place { Log = log, Host = await ServiceHost.StartAsync(settings ?? new ServiceSettings(), identity ?? new StandInIdentity(), servers ?? new ProcessServers(), log.Enqueue, 0, time) };
        }

        public ValueTask DisposeAsync() => Host.DisposeAsync();

        /// <summary>These friends in one room, the first one leads.</summary>
        public async Task<Friend[]> RoomAsync(params string[] names)
        {
            var friends = names.Select(n => new Friend(this, n)).ToArray();
            foreach (var friend in friends) await friend.SignInAsync();
            string code = (await friends[0].OpenAsync()).Room!.Code;
            foreach (var friend in friends[1..]) Assert.Equal(RoomOutcome.Done, (await friend.JoinAsync(code)).Outcome);
            return friends;
        }
    }

    /// <summary>One player with his window: he talks to the service over HTTP only, and to the match over the network only.</summary>
    internal sealed class Friend : IDisposable
    {
        public static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew(); // one for all, because a connection's time may never go back
        private readonly HttpClient _http;
        private long _previews;

        public Friend(Place place, string name, string from = "127.0.0.1") : this(place.Host.Address, name, from) { }

        public Friend(Uri address, string name, string from = "127.0.0.1")
        {
            Name = name;
            _http = new HttpClient(new SocketsHttpHandler
            {
                ConnectCallback = async (context, stop) =>
                {
                    // The whole of 127.x.x.x is this machine, so a test can come from another address.
                    var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp) { NoDelay = true };
                    socket.Bind(new IPEndPoint(IPAddress.Parse(from), 0));
                    await socket.ConnectAsync(IPAddress.Loopback, context.DnsEndPoint.Port, stop);
                    return new System.Net.Sockets.NetworkStream(socket, ownsSocket: true);
                },
            }) { BaseAddress = address, Timeout = TimeSpan.FromSeconds(60) };
        }

        public string Name { get; }
        public string Session { get; private set; } = "";
        public MatchClient? Match { get; private set; }
        public List<string> Tokens { get; } = new();

        public static SignInRequest Hello(string proof) => new SignInRequest(proof, MessageCodec.ProtocolVersion, GameVersion.Build, ServiceHost.RulesText);

        public async Task SignInAsync()
        {
            var answer = await SendAsync(HttpMethod.Post, "/v1/sessions", Hello(Name));
            Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
            Use((await ReadAsync<SignInReply>(answer)).Session);
        }

        public void Use(string session) => _http.DefaultRequestHeaders.Authorization = new("Bearer", Session = session);

        public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null, params (string Name, string Value)[] headers)
        {
            using var request = new HttpRequestMessage(method, path);
            if (body is string text) request.Content = new StringContent(text, System.Text.Encoding.UTF8, "application/json");
            else if (body != null) request.Content = JsonContent.Create(body, body.GetType(), options: ServiceHost.Json);
            foreach (var (name, value) in headers) request.Headers.TryAddWithoutValidation(name, value);
            return await _http.SendAsync(request);
        }

        public static async Task<T> ReadAsync<T>(HttpResponseMessage answer)
        {
            string text = await answer.Content.ReadAsStringAsync();
            Assert.True(answer.StatusCode == HttpStatusCode.OK, $"{answer.StatusCode} {text}");
            return JsonSerializer.Deserialize<T>(text, ServiceHost.Json)!;
        }

        public async Task<RoomReply> OpenAsync() => await ReadAsync<RoomReply>(await SendAsync(HttpMethod.Post, "/v1/rooms", new OpenRequest(Guid.NewGuid())));
        public async Task<RoomReply> JoinAsync(string code) => await ReadAsync<RoomReply>(await SendAsync(HttpMethod.Post, "/v1/rooms/join", new JoinRequest(Guid.NewGuid(), code)));
        public async Task<RoomReply> LookAsync() => await ReadAsync<RoomReply>(await SendAsync(HttpMethod.Get, "/v1/room"));
        public async Task<RoomView> SeeAsync() => (await LookAsync()).Room ?? throw new InvalidOperationException($"{Name} is in no room.");
        public async Task<ConnectReply> TokenAsync(ulong match) => await ReadAsync<ConnectReply>(await SendAsync(HttpMethod.Post, $"/v1/matches/{match}/connect"));
        public async Task<ResultReply> ResultAsync(ulong match) => await ReadAsync<ResultReply>(await SendAsync(HttpMethod.Get, $"/v1/matches/{match}/result"));

        /// <summary>With what he sees now.</summary>
        public async Task<RoomOutcome> DoAsync(RoomAction action, int seat = -1, string? hero = null, int guest = 0) =>
            (await ReadAsync<RoomReply>(await SendAsync(HttpMethod.Post, "/v1/room/action", new RoomRequest(Guid.NewGuid(), (await SeeAsync()).Revision, action, seat, hero, guest, ++_previews)))).Outcome;

        /// <summary>Watches as a window does, until the room is like this.</summary>
        public async Task<RoomView> UntilAsync(Func<RoomView, bool> isLikeThis, int seconds = 60)
        {
            string tag = "";
            for (var end = DateTime.UtcNow.AddSeconds(seconds); DateTime.UtcNow < end;)
            {
                using var answer = await SendAsync(HttpMethod.Get, "/v1/room", null, ("If-None-Match", tag), ("Prefer", "wait=2"));
                if (answer.StatusCode == HttpStatusCode.NotModified) continue;
                if (answer.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    await Task.Delay(200);
                    continue;
                }
                tag = answer.Headers.ETag!.ToString();
                if ((await ReadAsync<RoomReply>(answer)).Room is RoomView room && isLikeThis(room)) return room;
            }
            throw new TimeoutException($"{Name} waited in vain. He sees {await (await SendAsync(HttpMethod.Get, "/v1/room")).Content.ReadAsStringAsync()}");
        }

        public Task<RoomView> UntilAsync(RoomPhase phase, int seconds = 60) => UntilAsync(r => r.Phase == phase, seconds);

        /// <summary>Asks for a token until the match server is ready.</summary>
        public async Task<ConnectReply> WhenReadyAsync(ulong match)
        {
            for (int i = 0; i < 300; i++)
            {
                var reply = await TokenAsync(match);
                if (reply.Outcome != ConnectOutcome.Starting) return reply;
                await Task.Delay(200);
            }
            throw new TimeoutException("The match server never got ready.");
        }

        /// <summary>Connects to the match with this token.</summary>
        public void Enter(ConnectReply reply)
        {
            Tokens.Add(reply.Token!);
            Match = new MatchClient(new WithToken(UdpDevChannel.Connect(new IPEndPoint(IPAddress.Parse(reply.Host!), reply.Port)), reply.Token!), ulong.Parse(reply.MatchId!), reply.Seat);
        }

        /// <summary>Plays until this is true.</summary>
        public static async Task PlayAsync(IEnumerable<Friend> friends, Func<bool> until, int seconds = 60)
        {
            var end = DateTime.UtcNow.AddSeconds(seconds);
            while (!until())
            {
                foreach (var friend in friends) friend.Match?.Update(Clock.ElapsedMilliseconds);
                Assert.True(DateTime.UtcNow < end, $"Too long: {string.Join(", ", friends.Select(f => $"{f.Name} {f.Match?.Status} {f.Match?.State.JoinRefusal}"))}");
                await Task.Delay(5);
            }
        }

        public void Dispose() => _http.Dispose();

        /// <summary>The match client of today can only name a seat. This puts the token there, as the window will do.</summary>
        private sealed class WithToken : IChannel
        {
            private readonly IChannel _inner;
            private readonly byte[] _token, _buffer = new byte[MessageCodec.MaxMessageBytes];

            public WithToken(IChannel inner, string token) => (_inner, _token) = (inner, Convert.FromHexString(token));

            public ChannelState State => _inner.State;
            public ChannelCloseReason CloseReason => _inner.CloseReason;
            public void Poll(long nowMs) => _inner.Poll(nowMs);
            public bool TryReceive(out ChannelMessage message) => _inner.TryReceive(out message);
            public void Close() => _inner.Close();
            public void Dispose() => _inner.Dispose();

            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message)
            {
                if (MessageCodec.Decode(message, MessageSender.Client, out var decoded) != MessageRefusal.None || decoded is not JoinMessage join) return _inner.Send(lane, message);
                Assert.Equal(MessageRefusal.None, MessageCodec.Encode(new JoinMessage(join.Build, join.RulesHash, join.MatchId, _token, "I am the boss"), _buffer, out int length));
                return _inner.Send(lane, _buffer.AsSpan(0, length));
            }
        }
    }

    /// <summary>Match servers that a test plays by hand.</summary>
    internal sealed class HandServers : IMatchServers
    {
        public ConcurrentQueue<HandServer> All { get; } = new();
        public Func<MatchOrder, bool> Starts { get; set; } = _ => true;

        public IMatchServer Start(MatchOrder order, Action<MatchLine> said, Action gone)
        {
            if (!Starts(order)) throw new InvalidOperationException("no");
            var server = new HandServer(order, said, gone);
            All.Enqueue(server);
            return server;
        }

        public async Task<HandServer> NumberAsync(int number)
        {
            for (int i = 0; i < 500 && All.Count < number; i++) await Task.Delay(10);
            return All.ElementAt(number - 1);
        }
    }

    internal sealed class HandServer(MatchOrder order, Action<MatchLine> said, Action gone) : IMatchServer
    {
        public MatchOrder Order { get; } = order;
        public ConcurrentQueue<MatchLine> Heard { get; } = new();
        public bool IsKilled { get; private set; }
        public bool IsDeaf { get; set; }
        public void Say(MatchLine line) => said(line);
        private int _isGone;

        /// <summary>The service hears of it later, as of a real process.</summary>
        public void Kill()
        {
            IsKilled = true;
            if (Interlocked.Exchange(ref _isGone, 1) == 0) _ = Task.Run(gone);
        }

        public void Die()
        {
            if (Interlocked.Exchange(ref _isGone, 1) == 0) gone();
        }

        public void Tell(MatchLine line)
        {
            Heard.Enqueue(line);
            if (line.Word == MatchWord.Ticket && !IsDeaf) said(new MatchLine(MatchWord.Ticketed, Hash: line.Hash));
        }

        public void SeatAll()
        {
            for (int seat = 0; seat < 6; seat++) Say(new MatchLine(MatchWord.Seated, Seat: seat));
            Say(new MatchLine(MatchWord.Started));
        }

        public void End(MatchOutcome outcome, int tick = 100) => Say(new MatchLine(MatchWord.Ended, Outcome: outcome.ToString(), Reason: nameof(FinishReason.CoreDestroyed), Tick: tick));
    }

    /// <summary>A clock that a test moves.</summary>
    internal sealed class HandTime : TimeProvider
    {
        private long _ms = 1_000_000;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Interlocked.Read(ref _ms);
        public void Pass(double seconds) => Interlocked.Add(ref _ms, (long)(seconds * 1000));
    }
}
