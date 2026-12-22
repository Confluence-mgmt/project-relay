using System.Text;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>What a client must have to join. The client's side is Relay.Client.ClientVersion.</summary>
    public static class HostVersion
    {
        /// <summary>Raise it together with ClientVersion.Build. A test compares the two.</summary>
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
