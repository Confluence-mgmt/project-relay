using System;
using System.Collections.Generic;
using Steamworks;

namespace Relay.Steam.Server
{
    /// <summary>A player: his Steam program has to run on this machine.</summary>
    internal sealed class SteamUserApi : SteamApi, ISteamUser
    {
        private readonly Callback<SteamNetConnectionStatusChangedCallback_t> _onChange;
        private readonly Callback<GetAuthSessionTicketResponse_t> _onTicket;
        private readonly Queue<(uint Number, bool IsGood)> _answers = new();

        public SteamUserApi()
        {
            Start(() => (SteamAPI.InitEx(out string text), text));
            _onChange = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnChange);
            _onTicket = Callback<GetAuthSessionTicketResponse_t>.Create(t => _answers.Enqueue((t.m_hAuthTicket.m_HAuthTicket, t.m_eResult == EResult.k_EResultOK)));
            SteamNetworkingUtils.InitRelayNetworkAccess();
        }

        public override ulong Me { get { lock (Lock) return SteamUser.GetSteamID().m_SteamID; } }

        public string Name { get { lock (Lock) return SteamFriends.GetPersonaName(); } }

        public uint RequestTicket(out byte[] ticket)
        {
            var buffer = new byte[SteamProofText.MostTicketBytes];
            var anybody = new SteamNetworkingIdentity(); // the server has a new number after each start, so the player cannot name it before he is signed in
            lock (Lock)
            {
                uint number = SteamUser.GetAuthSessionTicket(buffer, buffer.Length, out uint length, ref anybody).m_HAuthTicket;
                ticket = buffer.AsSpan(0, (int)length).ToArray();
                Array.Clear(buffer, 0, buffer.Length);
                return number;
            }
        }

        public bool TryNextTicket(out uint number, out bool isGood)
        {
            lock (Lock)
            {
                bool isThere = _answers.TryDequeue(out var answer);
                (number, isGood) = answer;
                return isThere;
            }
        }

        public void CancelTicket(uint number) { lock (Lock) SteamUser.CancelAuthTicket(new HAuthTicket(number)); }

        protected override void Run() => SteamAPI.RunCallbacks();
        protected override void DoListen(int port) => SteamNetworkingSockets.CreateListenSocketP2P(port, 0, null);
        protected override HSteamNetConnection DoConnect(ref SteamNetworkingIdentity to, int port) => SteamNetworkingSockets.ConnectP2P(ref to, port, 0, null);
        protected override EResult DoAccept(HSteamNetConnection line) => SteamNetworkingSockets.AcceptConnection(line);
        protected override void DoClose(HSteamNetConnection line, int why, bool isGentle) => SteamNetworkingSockets.CloseConnection(line, why, "", isGentle);
        protected override EResult DoSend(HSteamNetConnection line, IntPtr data, uint size, int how) => SteamNetworkingSockets.SendMessageToConnection(line, data, size, how, out _);
        protected override int DoReceive(HSteamNetConnection line, IntPtr[] messages) => SteamNetworkingSockets.ReceiveMessagesOnConnection(line, messages, messages.Length);

        protected override EResult DoAsk(HSteamNetConnection line, ref SteamNetConnectionRealTimeStatus_t status)
        {
            var none = new SteamNetConnectionRealTimeLaneStatus_t();
            return SteamNetworkingSockets.GetConnectionRealTimeStatus(line, ref status, 0, ref none);
        }

        public override void Dispose()
        {
            lock (Lock)
            {
                _onChange.Dispose();
                _onTicket.Dispose();
                SteamAPI.Shutdown();
            }
        }
    }
}
