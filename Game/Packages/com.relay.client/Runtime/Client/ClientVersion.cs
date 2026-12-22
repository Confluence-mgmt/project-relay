using System.Text;
using Relay.Sim;

namespace Relay.Client
{
    /// <summary>What this game tells the server about itself when it joins. The server compares it with Relay.Server.HostVersion.</summary>
    public static class ClientVersion
    {
        /// <summary>Raise it together with HostVersion.Build. A test compares the two.</summary>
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
