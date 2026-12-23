using Relay.Client;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// F at the Smith, from the finger to the client. Whatever happens to the key, to the window or to the focus: who no longer holds it lets go, or the
    /// hero would claim for ever.
    /// </summary>
    public sealed class ClaimKey
    {
        /// <summary>F is down, as far as this match knows.</summary>
        public bool IsHeld { get; private set; }

        public void Follow(MatchClient client, in DuelButtons pressed, SmithShow smith)
        {
            if (client.State.Newest?.Match == null) return;
            if (pressed.Claim) IsHeld = client.Claim();
            else if (IsHeld && !pressed.HoldsClaim)
            {
                client.LetGo();
                IsHeld = false;
            }
            // Only during a claim does a road count.
            if (pressed.Lane is SmithLane lane && smith.ClaimOf(client.HeroId).HasValue) client.PingLane(lane);
        }

        /// <summary>Another match, or a new connection: that one knows nothing of the key.</summary>
        public void Forget() => IsHeld = false;
    }
}
