using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Steamworks;

namespace Relay.Steam.Server
{
    /// <summary>
    /// The real network of Steam, for both kinds of program. Steamworks.NET has the same calls twice, for a player and for a server, and that is all the difference. Every call holds one lock,
    /// because the room service and the match can use it from two threads. Only the three files Steam...Api.cs know the wrapper. This one and that of the player are also meant for Unity, so they are written in C# 9.
    /// </summary>
    internal abstract class SteamApi : ISteamNetwork, IDisposable
    {
        // steamnetworkingtypes.h: sent at once and not collected, for a game with 30 small messages a second.
        private const int Unreliable = 1, Reliable = 9;
        private const int NotSure = 1, NotEncrypted = 2;

        // Our own reason for the end, in the range that is meant for games.
        private const int WeAreDone = 1000;

        protected readonly object Lock = new();
        private readonly Queue<SteamChange> _changes = new();
        private readonly IntPtr[] _one = new IntPtr[1];

        public abstract ulong Me { get; }

        protected abstract void Run();
        protected abstract void DoListen(int port);
        protected abstract HSteamNetConnection DoConnect(ref SteamNetworkingIdentity to, int port);
        protected abstract EResult DoAccept(HSteamNetConnection line);
        protected abstract void DoClose(HSteamNetConnection line, int why, bool isGentle);
        protected abstract EResult DoSend(HSteamNetConnection line, IntPtr data, uint size, int how);
        protected abstract int DoReceive(HSteamNetConnection line, IntPtr[] messages);
        protected abstract EResult DoAsk(HSteamNetConnection line, ref SteamNetConnectionRealTimeStatus_t status);
        public abstract void Dispose();

        public void Listen(int port) { lock (Lock) DoListen(port); }

        public uint Connect(ulong steamId, int port)
        {
            var to = new SteamNetworkingIdentity();
            to.SetSteamID64(steamId);
            lock (Lock) return DoConnect(ref to, port).m_HSteamNetConnection;
        }

        public bool Accept(uint line) { lock (Lock) return DoAccept(new HSteamNetConnection(line)) == EResult.k_EResultOK; }

        public void Close(uint line, bool isGentle) { lock (Lock) DoClose(new HSteamNetConnection(line), WeAreDone, isGentle); }

        public void Pump() { lock (Lock) Run(); }

        public bool TryNextChange(out SteamChange change) { lock (Lock) return _changes.TryDequeue(out change); }

        public unsafe SteamSent Send(uint line, ReadOnlySpan<byte> message, bool isReliable)
        {
            EResult result;
            lock (Lock)
                fixed (byte* data = message) result = DoSend(new HSteamNetConnection(line), (IntPtr)data, (uint)message.Length, isReliable ? Reliable : Unreliable);
            return result switch { EResult.k_EResultOK => SteamSent.Accepted, EResult.k_EResultLimitExceeded or EResult.k_EResultIgnored => SteamSent.Full, _ => SteamSent.NoLine };
        }

        public bool TryReceive(uint line, out SteamMessage message)
        {
            message = default;
            lock (Lock)
            {
                if (DoReceive(new HSteamNetConnection(line), _one) != 1) return false;
                var found = SteamNetworkingMessage_t.FromIntPtr(_one[0]);
                try
                {
                    var bytes = new byte[found.m_cbSize];
                    Marshal.Copy(found.m_pData, bytes, 0, bytes.Length);
                    message = new SteamMessage(found.m_nMessageNumber, (found.m_nFlags & 8) != 0, bytes);
                }
                finally { SteamNetworkingMessage_t.Release(_one[0]); }
                return true;
            }
        }

        public int BytesWaiting(uint line)
        {
            var status = new SteamNetConnectionRealTimeStatus_t();
            lock (Lock) return DoAsk(new HSteamNetConnection(line), ref status) == EResult.k_EResultOK ? status.m_cbPendingReliable + status.m_cbSentUnackedReliable : 0;
        }

        /// <summary>The time to the other side and back, for the trial.</summary>
        public int PingMs(uint line)
        {
            var status = new SteamNetConnectionRealTimeStatus_t();
            lock (Lock) return DoAsk(new HSteamNetConnection(line), ref status) == EResult.k_EResultOK ? status.m_nPing : -1;
        }

        protected void OnChange(SteamNetConnectionStatusChangedCallback_t change)
        {
            var info = change.m_info;
            SteamLineState? state = info.m_eState switch
            {
                ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting => SteamLineState.Knocking,
                ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected => SteamLineState.Open,
                ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer => SteamLineState.ClosedByOther,
                ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally => SteamLineState.Broken,
                _ => null,
            };
            if (state is SteamLineState known)
                _changes.Enqueue(new SteamChange(change.m_hConn.m_HSteamNetConnection, known, info.m_hListenSocket != HSteamListenSocket.Invalid, info.m_identityRemote.GetSteamID64(),
                    (info.m_nFlags & (NotSure | NotEncrypted)) == 0));
        }

        /// <summary>Runs a call that starts Steam, and turns a missing library into a sentence that helps.</summary>
        protected static void Start(Func<(ESteamAPIInitResult Result, string Text)> start)
        {
            (ESteamAPIInitResult Result, string Text) answer;
            try { answer = start(); }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
            {
                throw new SteamMissingException($"Steam's own library is not here or does not fit ({e.GetType().Name}). It comes from the SDK and is never in the repo: Server/Relay.Steam/try-on-pc.ps1 puts it beside the program.");
            }
            if (answer.Result != ESteamAPIInitResult.k_ESteamAPIInitResult_OK) throw new SteamMissingException($"Steam does not start: {answer.Result}, {answer.Text}");
        }
    }

    internal sealed class SteamMissingException : Exception
    {
        public SteamMissingException(string message) : base(message) { }
    }
}
