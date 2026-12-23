using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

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

        /// <summary>He holds it, and for so long that no claim will come of it any more: it must be pressed while the Smith kneels (ruling R27).</summary>
        public bool IsTooOld => IsHeld && Time.realtimeSinceStartupAsDouble > pressedAt + AnswerSeconds;

        private const double AnswerSeconds = 0.5; // there and back on a bad line
        private double pressedAt;

        public void Follow(MatchClient client, in DuelButtons pressed, SmithShow smith)
        {
            if (client.State.Newest?.Match == null) return;
            if (pressed.Claim)
            {
                IsHeld = client.Claim();
                pressedAt = Time.realtimeSinceStartupAsDouble;
            }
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
