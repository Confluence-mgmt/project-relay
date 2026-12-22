using System;
using Relay.Client;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// A player for the test duel. It sees and orders exactly what a person could, through the same client.
    /// Both sides walk to the middle. Blue attacks when the enemy is there, red stands and takes it.
    /// </summary>
    public sealed class DuelBot
    {
        private const int AttackerSpotMm = -3_000, DefenderSpotMm = 1_000;
        private const long NearMm = 6_000;

        private readonly MatchClient _client;
        private Verb? _last;

        public DuelBot(MatchClient client) => _client = client ?? throw new ArgumentNullException(nameof(client));

        /// <summary>Call it after every update of the client. It gives each order once.</summary>
        public void Think()
        {
            var view = _client.State.Newest;
            if (view == null || _client.Status != ClientStatus.Playing) return;
            var me = view.Heroes[_client.Seat];
            bool isAttacker = me.Team == Team.Blue;

            if (_last == null)
            {
                if (_client.Move(new Vec2(isAttacker ? AttackerSpotMm : DefenderSpotMm, 0))) _last = Verb.Move;
                return;
            }
            if (!isAttacker || _last == Verb.AttackTarget) return;
            foreach (var other in view.Heroes)
            {
                if (other.Team == me.Team || other.Hp == 0 || (other.Position - me.Position).LengthSquared > NearMm * NearMm) continue;
                if (_client.Attack(other.EntityId)) _last = Verb.AttackTarget;
                return;
            }
        }
    }
}
