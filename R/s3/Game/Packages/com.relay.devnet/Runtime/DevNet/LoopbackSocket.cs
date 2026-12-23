using System;
using System.Net;
using System.Net.Sockets;

namespace Relay.DevNet
{
    /// <summary>A UDP socket that can only exist on 127.0.0.1 and only talk to 127.0.0.1.</summary>
    internal sealed class LoopbackSocket : IDisposable
    {
        private readonly Socket _socket;
        private bool _disposed;

        // One byte over the largest real datagram, so an oversized one is seen as too long instead of cut to fit.
        private readonly byte[] _buffer = new byte[DevChannel.MaxDatagramBytes + 1];

        public LoopbackSocket(IPEndPoint local)
        {
            RequireLoopback(local, nameof(local));
            _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            try
            {
                _socket.Blocking = false;
                _socket.ReceiveBufferSize = _socket.SendBufferSize = 1 << 20;
                _socket.Bind(local);
            }
            catch
            {
                _socket.Dispose();
                throw;
            }
        }

        public IPEndPoint LocalEndPoint => (IPEndPoint)_socket.LocalEndPoint;

        public static void RequireLoopback(IPEndPoint endpoint, string name)
        {
            if (endpoint == null) throw new ArgumentNullException(name);
            if (!endpoint.Address.Equals(IPAddress.Loopback))
                throw new ArgumentException($"The local-only network works on 127.0.0.1 and nowhere else, not {endpoint.Address}.", name);
        }

        public void Send(byte[] datagram, IPEndPoint to)
        {
            // A channel may outlive its listener.
            if (_disposed) return;

            // A datagram the system will not take is a lost datagram. The channel resends what matters.
            try { _socket.SendTo(datagram, to); }
            catch (SocketException) { }
        }

        /// <summary>Takes one waiting datagram. The span is only good until the next call.</summary>
        public bool TryReceive(out IPEndPoint from, out ReadOnlySpan<byte> datagram)
        {
            datagram = default;
            from = new IPEndPoint(IPAddress.Loopback, 0);
            while (_socket.Poll(0, SelectMode.SelectRead))
            {
                try
                {
                    EndPoint sender = from;
                    var length = _socket.ReceiveFrom(_buffer, ref sender);
                    from = (IPEndPoint)sender;
                    datagram = _buffer.AsSpan(0, length);
                    return true;
                }
                catch (SocketException e) when (e.SocketErrorCode == SocketError.WouldBlock)
                {
                    return false;
                }
                catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionReset || e.SocketErrorCode == SocketError.MessageSize)
                {
                    // Windows reports an earlier send to a closed port, or an oversized datagram, here. Read the next one.
                }
            }
            return false;
        }

        public void Dispose()
        {
            _disposed = true;
            _socket.Dispose();
        }
    }
}
