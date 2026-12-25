using System;
using System.Threading;
using System.Threading.Tasks;

namespace Relay.Service
{
    /// <summary>Someone whose proof was right.</summary>
    /// <param name="Subject">What the platform knows him by. It never leaves the service, not even into the log.</param>
    /// <param name="Name">What the others see.</param>
    /// <param name="Steam">His Steam number, for a match over Steam: only that account may use his token. 0 when he is not known by one. It goes to the match server and nowhere else.</param>
    public sealed record Identity(string Subject, string Name, ulong Steam = 0);

    /// <summary>Who somebody is. Steam comes later (SPEC section 39), and nothing else in the service changes with it.</summary>
    public interface IIdentityCheck
    {
        /// <param name="proof">From the client, so anything can be in it.</param>
        /// <returns>Null when it proves nothing.</returns>
        Task<Identity?> CheckAsync(string proof, CancellationToken stop);
    }

#if RELAY_DEV
    /// <summary>
    /// Believes everyone: the proof is a name. For this machine only. The class is not even in a release build, so there is nothing to switch on.
    /// </summary>
    internal sealed class StandInIdentity : IIdentityCheck
    {
        private const int MostLetters = 64;

        public Task<Identity?> CheckAsync(string proof, CancellationToken stop) =>
            Task.FromResult(string.IsNullOrWhiteSpace(proof) || proof.Length > MostLetters ? null : new Identity(proof, proof));
    }
#endif

    internal static class IdentityChecks
    {
        /// <summary>Throws when this build cannot tell who somebody is. Then the service must not start.</summary>
        public static IIdentityCheck Of(string? name) => name switch
        {
#if RELAY_DEV
            "stand-in" => new StandInIdentity(),
            _ => throw new ArgumentException("Say --identity stand-in. It believes everyone, so it is for this machine only."),
#else
            "stand-in" => throw new ArgumentException("This is a release build. It has no stand-in for who a player is, and never will."),
            _ => throw new ArgumentException("This release build cannot tell yet who a player is. Steam comes later."),
#endif
        };
    }
}
