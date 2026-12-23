using Relay.Protocol;

namespace Relay.Client
{
    /// <summary>The client's name for <see cref="GameVersion"/>, which is the only definition.</summary>
    public static class ClientVersion
    {
        public const uint Build = GameVersion.Build;
        public static readonly ulong RulesHash = GameVersion.RulesHash;
    }
}
