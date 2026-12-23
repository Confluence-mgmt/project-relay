using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Net;

namespace Relay.DevNet
{
    /// <summary>
    /// The server side of the UDP channel: one socket on 127.0.0.1, one channel for each client.
    /// Call <see cref="TryAccept"/> every tick until it returns false, and poll every accepted channel.
    /// </summary>
    public sealed class UdpDevListener : IDisposable
    {
        /// <summary>
        /// Somebody can send faster than we read. So nothing here goes on until there is no more: what is left over waits for the next call, and new clients
        /// beyond these are not heard. They ask again.
        /// </summary>
        public const int MostNew = 64;

        private const int DatagramsPerCall = 64;

        private readonly LoopbackSocket _socket;
        private readonly Dictionary<IPEndPoint, UdpDevChannel> _channels = new Dictionary<IPEndPoint, UdpDevChannel>();
        private readonly Queue<UdpDevChannel> _new = new Queue<UdpDevChannel>();
        private int _taken; // by the caller, one after the other
        private bool _disposed;

        /// <summary>Port 0 lets the system pick one. Throws ArgumentException for anything but 127.0.0.1.</summary>
        public UdpDevListener(IPEndPoint local) => _socket = new LoopbackSocket(local);

        /// <summary>Where clients connect to, with the real port.</summary>
        public IPEndPoint LocalEndPoint => _socket.LocalEndPoint;

        /// <summary>Takes the next new client, and says false at the latest after <see cref="MostNew"/> of them. The caller owns the channel and must poll and dispose it.</summary>
        public bool TryAccept([NotNullWhen(true)] out UdpDevChannel? channel)
        {
            if (_new.Count == 0) Pump();
            if (_taken < MostNew && _new.TryDequeue(out channel))
            {
                _taken++;
                return true;
            }
            _taken = 0;
            channel = null;
            return false;
        }

        /// <summary>Drops every client and frees the port.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            foreach (var channel in _channels.Values.ToArray()) channel.Dispose();
            _new.Clear();
            _disposed = true;
            _socket.Dispose();
        }

        internal void Pump()
        {
            if (_disposed) return;
            for (int i = 0; i < DatagramsPerCall && _socket.TryReceive(out var from, out var datagram); i++)
            {
                if (!DevChannel.TryReadHeader(datagram, out var kind, out var id)) continue;

                if (_channels.TryGetValue(from, out var known) && known.Id == id)
                {
                    known.OnDatagram(datagram);
                }
                else if (kind == DevChannel.Kind.Hello)
                {
                    if (_new.Count >= MostNew) continue;
                    // The same port with a new id is a new program. The old one is gone.
                    known?.OnDatagram(DevChannel.BuildControl(DevChannel.Kind.Bye, known.Id));
                    var channel = new UdpDevChannel(_socket, from, id, this);
                    _channels[from] = channel;
                    _new.Enqueue(channel);
                    channel.OnDatagram(datagram);
                }
                else if (kind != DevChannel.Kind.Bye)
                {
                    // Tell a client this side no longer knows, so it does not wait for the timeout.
                    _socket.Send(DevChannel.BuildControl(DevChannel.Kind.Bye, id), from);
                }
            }
        }

        internal void Forget(UdpDevChannel channel)
        {
            if (_channels.TryGetValue(channel.Remote, out var current) && ReferenceEquals(current, channel)) _channels.Remove(channel.Remote);
        }
    }
}
