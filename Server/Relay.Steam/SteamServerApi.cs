using System;
using System.Collections.Generic;
using Steamworks;

namespace Relay.Steam.Server
{
    /// <summary>A server: it has a Steam number of its own and needs no account.</summary>
    internal sealed class SteamServerApi : SteamApi, ISteamTickets
    {
        private readonly Callback<SteamNetConnectionStatusChangedCallback_t> _onChange;
        private readonly Callback<ValidateAuthTicketResponse_t> _onVerdict;
        private readonly Queue<(ulong Id, bool IsGood)> _verdicts = new();

        public SteamServerApi(string version)
        {
            Start(() => (GameServer.InitEx(0, 0, 0xFFFF, EServerMode.eServerModeAuthentication, version, out string text), text));
            _onChange = Callback<SteamNetConnectionStatusChangedCallback_t>.CreateGameServer(OnChange);
            _onVerdict = Callback<ValidateAuthTicketResponse_t>.CreateGameServer(v => _verdicts.Enqueue((v.m_SteamID.m_SteamID, v.m_eAuthSessionResponse == EAuthSessionResponse.k_EAuthSessionResponseOK)));
            SteamGameServer.SetProduct("relay");
            SteamGameServer.SetGameDescription("Project Relay");
            SteamGameServer.SetDedicatedServer(true);
            SteamGameServer.LogOnAnonymous();
            SteamGameServerNetworkingUtils.InitRelayNetworkAccess();
        }

        public override ulong Me { get { lock (Lock) return SteamGameServer.BLoggedOn() ? SteamGameServer.GetSteamID().m_SteamID : 0; } }

        public bool IsReady { get { lock (Lock) return SteamGameServer.BLoggedOn(); } }

        public SteamTicketStart Begin(byte[] ticket, ulong steamId)
        {
            lock (Lock)
                return SteamGameServer.BeginAuthSession(ticket, ticket.Length, new CSteamID(steamId)) switch
                {
                    EBeginAuthSessionResult.k_EBeginAuthSessionResultOK => SteamTicketStart.Asked,
                    EBeginAuthSessionResult.k_EBeginAuthSessionResultDuplicateRequest => SteamTicketStart.Busy,
                    _ => SteamTicketStart.Bad,
                };
        }

        public bool TryNextVerdict(out ulong steamId, out bool isGood)
        {
            lock (Lock)
            {
                bool isThere = _verdicts.TryDequeue(out var verdict);
                (steamId, isGood) = verdict;
                return isThere;
            }
        }

        public void End(ulong steamId) { lock (Lock) SteamGameServer.EndAuthSession(new CSteamID(steamId)); }

        protected override void Run() => GameServer.RunCallbacks();
        protected override void DoListen(int port) => SteamGameServerNetworkingSockets.CreateListenSocketP2P(port, 0, null);
        protected override HSteamNetConnection DoConnect(ref SteamNetworkingIdentity to, int port) => SteamGameServerNetworkingSockets.ConnectP2P(ref to, port, 0, null);
        protected override EResult DoAccept(HSteamNetConnection line) => SteamGameServerNetworkingSockets.AcceptConnection(line);
        protected override void DoClose(HSteamNetConnection line, int why, bool isGentle) => SteamGameServerNetworkingSockets.CloseConnection(line, why, "", isGentle);
        protected override EResult DoSend(HSteamNetConnection line, IntPtr data, uint size, int how) => SteamGameServerNetworkingSockets.SendMessageToConnection(line, data, size, how, out _);
        protected override int DoReceive(HSteamNetConnection line, IntPtr[] messages) => SteamGameServerNetworkingSockets.ReceiveMessagesOnConnection(line, messages, messages.Length);

        protected override EResult DoAsk(HSteamNetConnection line, ref SteamNetConnectionRealTimeStatus_t status)
        {
            var none = new SteamNetConnectionRealTimeLaneStatus_t();
            return SteamGameServerNetworkingSockets.GetConnectionRealTimeStatus(line, ref status, 0, ref none);
        }

        public override void Dispose()
        {
            lock (Lock)
            {
                _onChange.Dispose();
                _onVerdict.Dispose();
                SteamGameServer.LogOff();
                GameServer.Shutdown();
            }
        }
    }
}
