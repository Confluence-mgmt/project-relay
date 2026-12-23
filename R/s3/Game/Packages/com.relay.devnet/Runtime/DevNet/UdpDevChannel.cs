using System;
using System.Net;

namespace Relay.DevNet
{
    /// <summary>
    /// A channel between two programs on this machine, over a real UDP socket on 127.0.0.1.
    /// The client side comes from <see cref="Connect"/>, the server side from <see cref="UdpDevListener"/>.
    /// </summary>
    public sealed class UdpDevChannel : DevChannel
    {
        private readonly LoopbackSocket _socket;
        private readonly IPEndPoint _remote;
        private readonly UdpDevListener? _listener;

        internal UdpDevChannel(LoopbackSocket socket, IPEndPoint remote, uint id, UdpDevListener? listener) : base(id, listener == null)
        {
            _socket = socket;
            _remote = remote;
            _listener = listener;
        }

        internal IPEndPoint Remote => _remote;

        /// <summary>Starts connecting at the first Poll. Throws ArgumentException for anything but 127.0.0.1.</summary>
        public static UdpDevChannel Connect(IPEndPoint server)
        {
            LoopbackSocket.RequireLoopback(server, nameof(server));
            // Our own copy: the caller can still change its object, and even the IPAddress inside it, after the check.
            var remote = new IPEndPoint(IPAddress.Loopback, server.Port);
            // A fresh id, so datagrams left over from an earlier connection on the same port are ignored.
            var id = BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0);
            return new UdpDevChannel(new LoopbackSocket(new IPEndPoint(IPAddress.Loopback, 0)), remote, id, null);
        }

        private protected override void Transmit(byte[] datagram) => _socket.Send(datagram, _remote);

        private protected override void Pump()
        {
            if (_listener != null)
            {
                _listener.Pump();
                return;
            }
            while (_socket.TryReceive(out var from, out var datagram))
            {
                if (from.Equals(_remote)) OnDatagram(datagram);
            }
        }

        private protected override void Release()
        {
            if (_listener != null) _listener.Forget(this);
            else _socket.Dispose();
        }
    }
}
