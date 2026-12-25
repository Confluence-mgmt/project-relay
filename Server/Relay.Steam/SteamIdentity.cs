using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Relay.Service;

namespace Relay.Steam.Server
{
    /// <summary>What we need of Steam to check a ticket. Safe to use from any thread.</summary>
    public interface ISteamTickets
    {
        /// <summary>Logged on. Before that it cannot check anything.</summary>
        bool IsReady { get; }

        /// <summary>Looks at the ticket itself, and asks Steam. What Steam says comes with <see cref="TryNextVerdict"/>.</summary>
        SteamTicketStart Begin(byte[] ticket, ulong steamId);

        bool TryNextVerdict(out ulong steamId, out bool isGood);

        /// <summary>Has to follow every Begin that went well.</summary>
        void End(ulong steamId);

        void Pump();
    }

    public enum SteamTicketStart
    {
        Asked,

        /// <summary>Not real, not for this game, too old, or of somebody else.</summary>
        Bad,

        /// <summary>Another one of the same player is being checked.</summary>
        Busy,
    }

    /// <summary>
    /// Who somebody is, by his Steam ticket. Each ticket counts once. His Steam number becomes the subject and never leaves the service. The name is what he says of himself.
    /// </summary>
    public sealed class SteamIdentity : IIdentityCheck, IDisposable
    {
        /// <summary>Less than the client waits, so that he hears it.</summary>
        public static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

        private const int MostAtOnce = 256, MostRemembered = 100_000;
        private static readonly TimeSpan Beat = TimeSpan.FromMilliseconds(20), Rest = TimeSpan.FromSeconds(30);

        private sealed class Request
        {
            public required ulong SteamId;
            public required byte[] Ticket;
            public required string Name;
            public required long GiveUpAt;
            public readonly TaskCompletionSource<Identity?> Answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        private readonly ISteamTickets _tickets;
        private readonly TimeProvider _time;
        private readonly long _began;
        private readonly CancellationTokenSource _stop = new();
        private readonly ConcurrentQueue<Request> _incoming = new();
        private int _count;

        // From here on only for the one loop.
        private readonly List<Request> _waiting = new();
        private readonly Dictionary<ulong, Request> _asked = new();
        private readonly Dictionary<ulong, long> _resting = new();
        private readonly HashSet<string> _used = new();
        private readonly Queue<string> _oldest = new();

        public SteamIdentity(ISteamTickets tickets, TimeProvider? time = null)
        {
            (_tickets, _time) = (tickets, time ?? TimeProvider.System);
            _began = _time.GetTimestamp();
            _ = Task.Run(LoopAsync);
        }

        private long Now => (long)_time.GetElapsedTime(_began).TotalMilliseconds;

        /// <returns>Null for a ticket that proves nothing. Throws when Steam does not answer: then nobody knows, and he may try again.</returns>
        public async Task<Identity?> CheckAsync(string proof, CancellationToken stop)
        {
            if (!SteamProofText.TryRead(proof, out ulong steamId, out byte[] ticket, out string name)) return null;
            if (Interlocked.Increment(ref _count) > MostAtOnce)
            {
                Interlocked.Decrement(ref _count);
                throw new TimeoutException("Too many tickets wait for Steam.");
            }
            try
            {
                var request = new Request { SteamId = steamId, Ticket = ticket, Name = name, GiveUpAt = Now + (long)Patience.TotalMilliseconds };
                _incoming.Enqueue(request);
                // The loop may have ended just before, and then nobody looks in there any more.
                if (_stop.IsCancellationRequested) request.Answer.TrySetException(new ObjectDisposedException(nameof(SteamIdentity)));
                return await request.Answer.Task.WaitAsync(stop);
            }
            finally { Interlocked.Decrement(ref _count); }
        }

        public void Dispose() => _stop.Cancel();

        private async Task LoopAsync()
        {
            using var timer = new PeriodicTimer(Beat);
            try
            {
                while (await timer.WaitForNextTickAsync(_stop.Token))
                {
                    // One bad moment may not end it for everybody.
                    try { Step(); }
                    catch (Exception e) { GiveUp(() => new InvalidOperationException($"Steam failed: {e.GetType().Name}")); }
                }
            }
            catch (OperationCanceledException) { }
            GiveUp(() => new ObjectDisposedException(nameof(SteamIdentity)));
        }

        /// <summary>Nobody waits any longer, and nothing is left over for the next round.</summary>
        private void GiveUp(Func<Exception> why)
        {
            while (_incoming.TryDequeue(out var one)) _waiting.Add(one);
            foreach (ulong steamId in _asked.Keys)
            {
                _resting[steamId] = Now + (long)Rest.TotalMilliseconds;
                End(steamId);
            }
            foreach (var request in _waiting.Concat(_asked.Values)) request.Answer.TrySetException(why());
            _waiting.Clear();
            _asked.Clear();
        }

        private void Step()
        {
            long now = Now;
            _tickets.Pump();
            while (_incoming.TryDequeue(out var one)) _waiting.Add(one);
            while (_tickets.TryNextVerdict(out ulong steamId, out bool isGood))
            {
                // Steam also tells later that a ticket was cancelled. By then it has done its work.
                if (!_asked.Remove(steamId, out var request)) continue;
                End(steamId);
                request.Answer.TrySetResult(isGood ? new Identity($"steam:{steamId}", request.Name, steamId) : null);
            }
            foreach (var late in _asked.Values.Where(r => r.GiveUpAt <= now).ToArray())
            {
                _asked.Remove(late.SteamId);
                End(late.SteamId);
                // What Steam says names the player and not the ticket. So a late word about this one must not count for his next one.
                _resting[late.SteamId] = now + (long)Rest.TotalMilliseconds;
                late.Answer.TrySetException(new TimeoutException("Steam did not answer."));
            }
            foreach (ulong id in _resting.Where(r => r.Value <= now).Select(r => r.Key).ToArray()) _resting.Remove(id);
            foreach (var request in _waiting.ToArray())
            {
                if (request.GiveUpAt <= now) request.Answer.TrySetException(new TimeoutException("Steam did not answer."));
                else if (!_tickets.IsReady || _asked.ContainsKey(request.SteamId) || _resting.ContainsKey(request.SteamId) || !TryBegin(request)) continue;
                _waiting.Remove(request);
            }
        }

        /// <summary>By now it is clear what he is told. If Steam fails here, he and all the others still get their answers.</summary>
        private void End(ulong steamId)
        {
            try { _tickets.End(steamId); }
            catch (Exception) { }
        }

        /// <returns>False when it has to wait for its turn.</returns>
        private bool TryBegin(Request request)
        {
            string hash = Convert.ToHexString(SHA256.HashData(request.Ticket));
            var start = _used.Contains(hash) ? SteamTicketStart.Bad : _tickets.Begin(request.Ticket, request.SteamId);
            if (start == SteamTicketStart.Busy) return false;
            if (start == SteamTicketStart.Bad)
            {
                request.Answer.TrySetResult(null);
                return true;
            }
            _used.Add(hash);
            _oldest.Enqueue(hash);
            if (_oldest.Count > MostRemembered) _used.Remove(_oldest.Dequeue());
            _asked.Add(request.SteamId, request);
            return true;
        }
    }
}
