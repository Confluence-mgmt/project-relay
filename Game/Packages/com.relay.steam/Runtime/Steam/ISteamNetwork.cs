using System;

namespace Relay.Steam
{
    /// <summary>
    /// What we need of Steam's network, and no more. The real one is in Server/Relay.Steam, a pretended one in the tests. A connection is a number here, as in Steam.
    /// </summary>
    public interface ISteamNetwork
    {
        /// <summary>The Steam number that others reach this program by. 0 as long as it is not logged on.</summary>
        ulong Me { get; }

        /// <summary>Others may knock at this port. It is a number inside of Steam, nothing is opened on the machine.</summary>
        void Listen(int port);

        uint Connect(ulong steamId, int port);

        /// <summary>Lets somebody in who has knocked.</summary>
        bool Accept(uint line);

        /// <param name="line">Never used again after this.</param>
        /// <param name="isGentle">What was sent reliably still goes out, for as long as somebody calls <see cref="Pump"/>.</param>
        void Close(uint line, bool isGentle);

        /// <summary>Lets Steam work. Call it often.</summary>
        void Pump();

        /// <summary>What has happened to connections, the oldest first.</summary>
        bool TryNextChange(out SteamChange change);

        SteamSent Send(uint line, ReadOnlySpan<byte> message, bool isReliable);

        bool TryReceive(uint line, out SteamMessage message);

        /// <summary>Reliable bytes that the other side has not confirmed yet.</summary>
        int BytesWaiting(uint line);
    }

    public enum SteamSent { Accepted, Full, NoLine }

    public enum SteamLineState { Knocking, Open, ClosedByOther, Broken }

    public readonly struct SteamChange
    {
        public SteamChange(uint line, SteamLineState state, bool isIncoming, ulong other, bool isSafe) => (Line, State, IsIncoming, Other, IsSafe) = (line, state, isIncoming, other, isSafe);

        public uint Line { get; }
        public SteamLineState State { get; }
        public bool IsIncoming { get; }

        /// <summary>The Steam number of the other side, or 0 for one that has none.</summary>
        public ulong Other { get; }

        /// <summary>Encrypted, and Steam vouches for who the other side is.</summary>
        public bool IsSafe { get; }
    }

    public readonly struct SteamMessage
    {
        public SteamMessage(long number, bool isReliable, byte[] payload) => (Number, IsReliable, Payload) = (number, isReliable, payload);

        /// <summary>Counted by the sender, over both kinds.</summary>
        public long Number { get; }

        public bool IsReliable { get; }
        public byte[] Payload { get; }
    }

    /// <summary>What we need of the Steam program of a player.</summary>
    public interface ISteamUser
    {
        ulong Me { get; }

        /// <summary>What his friends see.</summary>
        string Name { get; }

        /// <summary>A ticket that says who he is. Good only after <see cref="TryNextTicket"/> has named it.</summary>
        /// <returns>Its number, to cancel it with.</returns>
        uint RequestTicket(out byte[] ticket);

        bool TryNextTicket(out uint number, out bool isGood);

        /// <summary>From now on it proves nothing any more.</summary>
        void CancelTicket(uint number);

        void Pump();
    }

    public static class SteamId
    {
        // Universe "public", kind "individual", instance "desktop": the upper half of the number of every player's account.
        private const ulong PlayerHalf = 0x01100001;

        /// <summary>The number of a player's account, and not of a server, a group or nonsense.</summary>
        public static bool IsPlayer(ulong id) => id >> 32 == PlayerHalf && (id & uint.MaxValue) != 0;
    }
}
