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
        private readonly LoopbackSocket _socket;
        private readonly Dictionary<IPEndPoint, UdpDevChannel> _channels = new Dictionary<IPEndPoint, UdpDevChannel>();
        private readonly Queue<UdpDevChannel> _new = new Queue<UdpDevChannel>();
        private bool _disposed;

        /// <summary>Port 0 lets the system pick one. Throws ArgumentException for anything but 127.0.0.1.</summary>
        public UdpDevListener(IPEndPoint local) => _socket = new LoopbackSocket(local);

        /// <summary>Where clients connect to, with the real port.</summary>
        public IPEndPoint LocalEndPoint => _socket.LocalEndPoint;

        /// <summary>Takes the next new client. The caller owns the channel and must poll and dispose it.</summary>
        public bool TryAccept([NotNullWhen(true)] out UdpDevChannel? channel)
        {
            Pump();
            return _new.TryDequeue(out channel);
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
            while (_socket.TryReceive(out var from, out var datagram))
            {
                if (!DevChannel.TryReadHeader(datagram, out var kind, out var id)) continue;

                if (_channels.TryGetValue(from, out var known) && known.Id == id)
                {
                    known.OnDatagram(datagram);
                }
                else if (kind == DevChannel.Kind.Hello)
                {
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
