using System;
using System.Diagnostics.CodeAnalysis;
using Relay.Protocol;
#if RELAY_DEV
using System.Net;
using Relay.DevNet;
#endif

namespace Relay.Service
{
    /// <summary>How the players come to a match server. One for each match, and only for its one thread.</summary>
    public interface IMatchDoor : IDisposable
    {
        /// <summary>From now on somebody can come, and the two below are known.</summary>
        bool IsOpen { get; }

        int Port { get; }

        /// <summary>The number that Steam has given to this match server. 0 for a door on this machine.</summary>
        ulong Steam { get; }

        /// <summary>Which Steam accounts may come at all. Not asked by a door that cannot tell.</summary>
        Func<ulong, bool>? MayCome { set; }

        /// <summary>The next one who has come. Whoever takes him polls and disposes the channel.</summary>
        /// <param name="channel">Ready for his first message.</param>
        /// <param name="steam">Whose account it is, by the word of Steam. 0 when nobody vouches for it.</param>
        bool TryAccept([NotNullWhen(true)] out IChannel? channel, out ulong steam);
    }

#if RELAY_DEV
    /// <summary>For players on this machine, without Steam. Not in a release build (must-hold 5).</summary>
    internal sealed class LocalDoor : IMatchDoor
    {
        private readonly UdpDevListener _listener = new(new IPEndPoint(IPAddress.Loopback, 0));

        public bool IsOpen => true;
        public int Port => _listener.LocalEndPoint.Port;
        public ulong Steam => 0;
        public Func<ulong, bool>? MayCome { set { } }

        public bool TryAccept([NotNullWhen(true)] out IChannel? channel, out ulong steam)
        {
            steam = 0;
            bool isThere = _listener.TryAccept(out var found);
            channel = found;
            return isThere;
        }

        public void Dispose() => _listener.Dispose();
    }
#endif
}
