using System.Text;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>What a client and a server must have in common before they can play. The one definition, used by both.</summary>
    public static class GameVersion
    {
        /// <summary>
        /// Raise it for a release that must not play with the one before it. A change of the messages has
        /// <see cref="MessageCodec.ProtocolVersion"/>, and a change of the rules has <see cref="RulesVersion.Current"/>.
        /// </summary>
        public const uint Build = 1;

        /// <summary>The checksum of the bytes of <see cref="RulesVersion.Current"/>.</summary>
        public static readonly ulong RulesHash = Hash(RulesVersion.Current);

        private static ulong Hash(string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            var hasher = new StateHasher();
            hasher.AddLength(bytes.Length);
            foreach (byte b in bytes) hasher.Add((int)b);
            return hasher.Checksum;
        }
    }
}
