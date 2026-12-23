using Relay.Client;
using Relay.Sim;

namespace Relay.Tools.Tests
{
    /// <summary>
    /// Both sides walk to the middle. Blue attacks when the enemy is there, red stands and takes it. No buttons, so a test
    /// can say in advance how the fight goes.
    /// </summary>
    internal sealed class BasicsBot
    {
        private const int AttackerSpotMm = -3_000, DefenderSpotMm = 1_000;
        private const long NearMm = 6_000;

        private readonly MatchClient _client;
        private Verb? _last;

        public BasicsBot(MatchClient client) => _client = client;

        /// <summary>Call it after every update of the client. It gives each order once.</summary>
        public void Think()
        {
            var view = _client.State.Newest;
            if (view == null || _client.Status != ClientStatus.Playing) return;
            var me = view.Find(_client.HeroId)!.Value;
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
