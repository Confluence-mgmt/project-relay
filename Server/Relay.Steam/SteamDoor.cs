using System;
using System.Diagnostics.CodeAnalysis;
using Relay.Protocol;
using Relay.Service;

namespace Relay.Steam.Server
{
    /// <summary>The players come to this match over Steam. It is open as soon as the match server has its own Steam number.</summary>
    internal sealed class SteamDoor : IMatchDoor
    {
        // Inside of Steam, and each match server has a number of its own. So it can be the same for all.
        private const int OurPort = 1;

        private readonly ISteamNetwork _network;
        private readonly SteamHub _hub;

        /// <param name="network">Disposed with this, when it can be.</param>
        public SteamDoor(ISteamNetwork network) => (_network, _hub) = (network, new SteamHub(network));

        public bool IsOpen
        {
            get
            {
                if (Steam != 0) return true;
                _hub.Pump();
                Steam = _network.Me;
                if (Steam == 0) return false;
                _hub.Listen(OurPort);
                return true;
            }
        }

        public int Port => OurPort;
        public ulong Steam { get; private set; }
        public Func<ulong, bool>? MayCome { set => _hub.MayCome = value; }

        public bool TryAccept([NotNullWhen(true)] out IChannel? channel, out ulong steam)
        {
            bool isThere = _hub.TryAccept(out var found);
            (channel, steam) = (found, found?.Other ?? 0);
            return isThere;
        }

        public void Dispose()
        {
            _hub.Dispose();
            (_network as IDisposable)?.Dispose();
        }
    }
}
