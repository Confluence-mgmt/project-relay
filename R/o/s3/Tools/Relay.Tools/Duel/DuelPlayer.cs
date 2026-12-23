using System;
using Relay.Client;
using Relay.Protocol;
using Relay.Server;

namespace Relay.Tools
{
    /// <summary>One bot with its connection. It takes everything the client was told, counts it and hands it to the bot.</summary>
    public sealed class DuelPlayer
    {
        private readonly DuelBot _bot;

        /// <param name="client">Fresh. Nobody else may take its events and refusals.</param>
        /// <param name="seed">The same seed, seat and messages always give the same orders.</param>
        public DuelPlayer(MatchClient client, ulong seed)
        {
            Client = client ?? throw new ArgumentNullException(nameof(client));
            _bot = new DuelBot(client, seed);
        }

        public MatchClient Client { get; }

        /// <summary>What this player heard of.</summary>
        public MatchTally Tally { get; } = new MatchTally();

        /// <summary>Each event once, in order.</summary>
        public event Action<CombatEventMessage>? Happened;

        /// <summary>Like <see cref="MatchClient.Update"/>, and then the bot plays.</summary>
        public void Update(long nowMs)
        {
            Client.Update(nowMs);
            while (Client.State.TryTakeEvent(out var happened))
            {
                Tally.Add(happened!);
                Happened?.Invoke(happened!);
                _bot.Hear(happened!);
            }
            while (Client.State.TryTakeRefusal(out var refused)) _bot.Hear(refused!);
            _bot.Think();
        }
    }
}
