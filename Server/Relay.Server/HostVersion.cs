using Relay.Protocol;

namespace Relay.Server
{
    /// <summary>The server's name for <see cref="GameVersion"/>, which is the only definition.</summary>
    public static class HostVersion
    {
        public const uint Build = GameVersion.Build;
        public static readonly ulong RulesHash = GameVersion.RulesHash;
    }
}
