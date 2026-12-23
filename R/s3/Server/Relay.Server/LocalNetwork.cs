using System;
using Relay.Protocol;
#if RELAY_DEV
using System.Net;
using Relay.DevNet;
#endif

namespace Relay.Server
{
    /// <summary>
    /// The one place where a developer command gets the local-only network from. A release build has none, and says so.
    /// </summary>
    public static class LocalNetwork
    {
#if RELAY_DEV
        public static bool IsAvailable => true;

        /// <summary>A new connection to a server on this machine.</summary>
        public static IChannel Connect(int port) => UdpDevChannel.Connect(new IPEndPoint(IPAddress.Loopback, port));
#else
        public static bool IsAvailable => false;

        public static IChannel Connect(int port) => throw new NotSupportedException("A release build has no local network.");
#endif
    }
}
