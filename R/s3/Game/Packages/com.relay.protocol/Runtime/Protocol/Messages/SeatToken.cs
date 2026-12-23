using System;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// What <see cref="JoinMessage.Token"/> holds in Phases 1 to 3: the wanted seat in one byte. It proves nothing.
    /// The one-use tokens of SPEC section 22 replace it.
    /// </summary>
    public static class SeatToken
    {
        public static byte[] For(int seat)
        {
            if (seat < 0 || seat >= WorldState.SeatCount) throw new ArgumentOutOfRangeException(nameof(seat));
            return new[] { (byte)seat };
        }

        /// <summary>Reads untrusted bytes. False when they do not name a seat.</summary>
        public static bool TryRead(ReadOnlySpan<byte> token, out int seat)
        {
            bool isSeat = token.Length == 1 && token[0] < WorldState.SeatCount;
            seat = isSeat ? token[0] : -1;
            return isSeat;
        }
    }
}
