using System;
using System.Collections.Generic;
using System.Linq;

namespace Relay.Steam
{
    /// <summary>
    /// All connections of this program over Steam. Steam tells of all of them in one place, so there is one of these for each <see cref="ISteamNetwork"/>.
    /// For a server: <see cref="Listen"/>, then <see cref="TryAccept"/> every tick until it says false, and poll every channel. For a client: <see cref="Connect"/>.
    /// Not safe to use from two threads at once.
    /// </summary>
    public sealed class SteamHub : IDisposable
    {
        /// <summary>Together: those who knock and those whom nobody has taken yet. More are turned away, and ask again.</summary>
        public const int MostWaiting = 64;

        /// <summary>From one player. More than one, because he comes back while his old connection is still thought to live.</summary>
        public const int MostOfOne = 3;

        private const int ChangesPerCall = 256;

        private readonly ISteamNetwork _network;
        private readonly Dictionary<uint, SteamChannel> _channels = new Dictionary<uint, SteamChannel>();
        private readonly Queue<SteamChannel> _new = new Queue<SteamChannel>();
        private bool _isListening, _isDisposed;

        public SteamHub(ISteamNetwork network) => _network = network ?? throw new ArgumentNullException(nameof(network));

        /// <summary>Who may connect, by his Steam number. Null: every player's account.</summary>
        public Func<ulong, bool>? MayCome { get; set; }

        internal ISteamNetwork Network => _network;

        public void Listen(int port)
        {
            _isListening = true;
            _network.Listen(port);
        }

        /// <summary>To a server, by its Steam number. Steam makes sure that it is that one, and no other gets the connection.</summary>
        public SteamChannel Connect(ulong steamId, int port)
        {
            if (steamId == 0) throw new ArgumentOutOfRangeException(nameof(steamId));
            var channel = new SteamChannel(this, _network.Connect(steamId, port), steamId, isIncoming: false);
            _channels.Add(channel.Line, channel);
            return channel;
        }

        /// <summary>The next one who has come in. The caller owns the channel and must poll and dispose it.</summary>
        public bool TryAccept([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out SteamChannel? channel)
        {
            if (_new.Count == 0) Pump();
            while (_new.Count > 0)
            {
                channel = _new.Dequeue();
                channel.IsTaken = true;
                // Gone again before anybody has looked: nothing to take.
                if (channel.State != Relay.Protocol.ChannelState.Closed) return true;
                channel.Dispose();
            }
            channel = null;
            return false;
        }

        /// <summary>Lets Steam work and hands on what has happened. Every channel does it in its Poll.</summary>
        public void Pump()
        {
            if (_isDisposed) return;
            _network.Pump();
            for (int i = 0; i < ChangesPerCall && _network.TryNextChange(out var change); i++)
            {
                if (_channels.TryGetValue(change.Line, out var channel)) channel.On(change);
                else if (change.State == SteamLineState.Knocking && change.IsIncoming) Knock(change);
            }
        }

        private void Knock(SteamChange change)
        {
            bool isWelcome = _isListening && SteamId.IsPlayer(change.Other) && MayCome?.Invoke(change.Other) != false && _channels.Values.Count(c => c.IsIncoming && !c.IsTaken) < MostWaiting
                && _channels.Values.Count(c => c.IsIncoming && c.Other == change.Other) < MostOfOne;
            if (!isWelcome || !_network.Accept(change.Line))
            {
                _network.Close(change.Line, isGentle: false);
                return;
            }
            _channels.Add(change.Line, new SteamChannel(this, change.Line, change.Other, isIncoming: true));
        }

        internal void IsOpen(SteamChannel channel)
        {
            if (channel.IsIncoming) _new.Enqueue(channel);
        }

        /// <summary>Steam has no such connection any more.</summary>
        internal void Forget(SteamChannel channel) => _channels.Remove(channel.Line);

        public void Dispose()
        {
            if (_isDisposed) return;
            foreach (var channel in _channels.Values.ToArray()) channel.Dispose();
            _isDisposed = true;
        }
    }
}
