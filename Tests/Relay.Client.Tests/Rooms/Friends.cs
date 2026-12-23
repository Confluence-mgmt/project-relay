using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using Relay.Client.Rooms;
using Relay.DevNet;
using Relay.Service;

namespace Relay.Client.Tests.Rooms
{
    /// <summary>The real room service with real match servers, that can be started anew at the same address.</summary>
    internal sealed class Place : IAsyncDisposable
    {
        private readonly ServiceSettings _settings;
        private ServiceHost _host;

        private Place(ServiceSettings settings, ServiceHost host, ConcurrentQueue<string> log) => (_settings, _host, Log) = (settings, host, log);

        public ConcurrentQueue<string> Log { get; }
        public Uri Address => _host.Address;

        public static async Task<Place> OpenAsync(ServiceSettings? settings = null)
        {
            var log = new ConcurrentQueue<string>();
            settings ??= new ServiceSettings { TickLimit = 90, Bots = "beginner" };
            return new Place(settings, await ServiceHost.StartAsync(settings, new Believer(), log.Enqueue), log);
        }

        public async Task StopAsync() => await _host.DisposeAsync();

        public async Task StartAgainAsync() => _host = await ServiceHost.StartAsync(_settings, new Believer(), Log.Enqueue, _host.Address.Port);

        public Task EndAsync() => _host.EndAsync(default);

        public ValueTask DisposeAsync() => _host.DisposeAsync();

        private sealed class Believer : IIdentityCheck
        {
            public Task<Identity?> CheckAsync(string proof, CancellationToken stop) => Task.FromResult(proof.StartsWith("proof of ") ? new Identity(proof, proof["proof of ".Length..]) : null);
        }
    }

    /// <summary>Stands between a client and the service, and keeps all that went by.</summary>
    internal sealed class Wire : DelegatingHandler
    {
        public Wire() : base(new SocketsHttpHandler { UseProxy = false, UseCookies = false }) { }

        public ConcurrentQueue<string> Sent { get; } = new();
        public ConcurrentQueue<string> Received { get; } = new();
        public int Most { get; private set; }
        private int _open;

        /// <summary>Instead of the real way: gets the request, and how to send it on.</summary>
        public Func<HttpRequestMessage, Func<Task<HttpResponseMessage>>, Task<HttpResponseMessage>>? Fault { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            Sent.Enqueue($"{request.Method} {request.RequestUri!.AbsolutePath} {(request.Content == null ? "" : await request.Content.ReadAsStringAsync(stop))}");
            int open = Interlocked.Increment(ref _open);
            if (open > Most) Most = open;
            try
            {
                Func<Task<HttpResponseMessage>> real = () => base.SendAsync(request, stop);
                var answer = Fault is { } fault ? await fault(request, real) : await real();
                await answer.Content.LoadIntoBufferAsync(stop);
                Received.Enqueue(await answer.Content.ReadAsStringAsync(stop));
                return answer;
            }
            finally { Interlocked.Decrement(ref _open); }
        }
    }

    /// <summary>One player with his window. He sees what the client says and nothing else.</summary>
    internal sealed class Friend : IDisposable
    {
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        public Friend(Uri service, string name, string? proof = null)
        {
            Name = name;
            Client = new RoomClient(service, () => Task.FromResult(proof ?? $"proof of {name}"), Wire);
        }

        public string Name { get; }
        public Wire Wire { get; } = new();
        public RoomClient Client { get; }
        public MatchClient? Match { get; private set; }
        public UdpDevChannel? Channel { get; private set; }

        /// <summary>Added to the time of this window.</summary>
        public long Ahead { get; set; }

        public RoomView Room => Client.Room ?? throw new InvalidOperationException($"{Name} is in no room.");

        public void Enter(MatchSeat seat)
        {
            Channel = UdpDevChannel.Connect(new IPEndPoint(IPAddress.Parse(seat.Host), seat.Port));
            Match = new MatchClient(Channel, seat.MatchId, seat.Seat, seat.Token, null);
        }

        /// <summary>Everybody's window goes on until this is true.</summary>
        public static async Task UntilAsync(IReadOnlyList<Friend> friends, Func<bool> isSo, string what, int seconds = 60)
        {
            for (var end = DateTime.UtcNow.AddSeconds(seconds); ;)
            {
                foreach (var friend in friends)
                {
                    friend.Client.Update(Clock.ElapsedMilliseconds + friend.Ahead);
                    friend.Match?.Update(Clock.ElapsedMilliseconds);
                }
                if (isSo()) return;
                Assert.True(DateTime.UtcNow < end, $"Too long: {what}. {string.Join(", ", friends.Select(f => $"{f.Name} {f.Client.Status} {f.Client.Problem} {f.Client.LastFault} {f.Client.Room?.Phase} {f.Match?.Status}"))}");
                await Task.Delay(5);
            }
        }

        public Task UntilAsync(Func<bool> isSo, string what, int seconds = 60) => UntilAsync(new[] { this }, isSo, what, seconds);

        public async Task<T> DoneAsync<T>(T request) where T : RoomRequest
        {
            await UntilAsync(() => request.IsDone, "an answer", 100);
            return request;
        }

        public async Task<RoomOutcome?> DoAsync(RoomAction action, int seat = -1, string? hero = null, int guest = 0) => (await DoneAsync(Client.Do(action, seat, hero, guest))).Outcome;

        public void Dispose()
        {
            Client.Dispose();
            Channel?.Dispose();
        }
    }
}
