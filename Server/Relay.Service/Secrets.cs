using System;
using System.Security.Cryptography;
using System.Text;
using Relay.Rooms;

namespace Relay.Service
{
    /// <summary>Everything that nobody may guess. The service only ever keeps the hash of a secret, so a look into its memory or a log shows none.</summary>
    internal static class Secrets
    {
        public const int Bytes = 32;

        public static string New() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(Bytes));

        public static string HashOf(string secret) => HashOf(Encoding.UTF8.GetBytes(secret));

        public static string HashOf(ReadOnlySpan<byte> secret) => Convert.ToHexStringLower(SHA256.HashData(secret));
    }

    internal sealed class RealChance : IRoomChance
    {
        public int Below(int limit) => RandomNumberGenerator.GetInt32(limit);

        public ulong NewMatchId()
        {
            ulong id;
            do id = BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(sizeof(ulong)));
            while (id == 0);
            return id;
        }
    }
}
