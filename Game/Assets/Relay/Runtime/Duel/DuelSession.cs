using System;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// The connection to the match, kept up for as long as the window is open. The server plays one match and ends, so this
    /// asks again and again until there is one that has room.
    /// </summary>
    public sealed class DuelSession : IDisposable
    {
        public const int RetryMs = 1_000;

        private readonly Func<IChannel> connect;
        private readonly ulong matchId;
        private readonly int seat;
        private readonly Func<MapPoint, bool> isOpen;
        private readonly OwnHeroRules rules;
        private readonly string playerName;
        private readonly ReadOnlyMemory<byte> token;
        private readonly bool isOnce;
        private IChannel channel;
        private long? retryAt;
        private bool isDisposed;

        /// <param name="connect">Makes a fresh channel to the server.</param>
        /// <param name="matchId">The match the server runs.</param>
        /// <param name="seat">0 to 2 is blue, 3 to 5 is red.</param>
        /// <param name="isOpen">See <see cref="CastBook"/>.</param>
        /// <param name="playerName">What the others see. Null: the server finds a name.</param>
        /// <param name="rules">What the server plays with, see <see cref="DuelRules"/>. Null: the own hero waits for the server.</param>
        /// <param name="token">What lets him in, where not everybody may. It is good for one connection, so then nothing is tried again here: see <see cref="IsLost"/>.</param>
        public DuelSession(Func<IChannel> connect, ulong matchId, int seat, Func<MapPoint, bool> isOpen, OwnHeroRules rules, string playerName = null, ReadOnlyMemory<byte> token = default)
        {
            this.connect = connect ?? throw new ArgumentNullException(nameof(connect));
            this.matchId = matchId;
            this.seat = seat;
            this.isOpen = isOpen;
            this.rules = rules;
            this.playerName = playerName;
            this.token = token;
            isOnce = !token.IsEmpty;
            Begin();
        }

        /// <summary>A new one for every connection, and so is everything below: nothing of a match is left in the next one.</summary>
        public MatchClient Client { get; private set; }

        public ServerClock Clock { get; private set; }

        /// <summary>The same time, for casts and what flies. It goes on when <see cref="Clock"/> has to stop.</summary>
        public PictureClock Picture { get; private set; }

        public CastBook Casts { get; private set; }
        public OwnPanel Own { get; private set; }
        public WaitingSkill Waiting { get; private set; }

        /// <summary>Who plays whom.</summary>
        public WhoIsWho Who { get; private set; }

        /// <summary>The last time the server put the own hero elsewhere. Null when it never did in this match.</summary>
        public OwnCorrection? LastCorrection { get; private set; }

        /// <summary>The skill that waits for its turn. Not one that runs already on this screen while the server still has to say so.</summary>
        public AbilitySlot? Next => Client.Own?.Cast?.Slot == Waiting.Slot ? null : Waiting.Slot;

        /// <summary>Why there is no match at the moment. Null when nothing went wrong since the last match.</summary>
        public string Problem { get; private set; }

        /// <summary>True when asking again cannot help, because game and server do not fit together.</summary>
        public bool IsHopeless { get; private set; }

        /// <summary>The connection is gone, and only a new token can bring a new one.</summary>
        public bool IsLost { get; private set; }

        /// <summary>Call it every frame.</summary>
        /// <param name="nowMs">From any starting point. May never go back.</param>
        public void Update(long nowMs)
        {
            if (isDisposed) return;
            Client.Update(nowMs);
            Who.Read(Client.State.LineUp, Client.HeroId);
            switch (Client.Status)
            {
                case ClientStatus.Playing:
                case ClientStatus.Finished:
                    Problem = null;
                    return;
                case ClientStatus.Refused:
                case ClientStatus.Disconnected:
                    break;
                default:
                    return;
            }

            if (IsHopeless) return;
            JoinRefusal? why = Client.State.JoinRefusal;
            Problem = Client.State.UnknownHero is int hero ? DuelText.UnknownHero(hero) : Client.Status == ClientStatus.Disconnected && Client.State.Seat != null ? "The connection was lost." : DuelText.Of(why);
            IsHopeless = Client.State.UnknownHero != null || why == JoinRefusal.WrongVersion || why == JoinRefusal.WrongRules || why == JoinRefusal.WrongMatch || why == JoinRefusal.BadToken && !isOnce;
            IsLost = isOnce;
            if (IsHopeless || isOnce) return;
            retryAt ??= nowMs + RetryMs;
            if (nowMs >= retryAt) Begin();
        }

        /// <summary>After a match: asks for a seat in the next one. Does nothing while a match is running.</summary>
        public bool PlayAgain()
        {
            if (isDisposed || isOnce || Client.Status != ClientStatus.Finished) return false;
            Begin();
            return true;
        }

        /// <summary>Leaves the match. The server is told, so the seat is free at once.</summary>
        public void Dispose()
        {
            if (isDisposed) return;
            isDisposed = true;
            channel.Dispose();
        }

        private void Begin()
        {
            channel?.Dispose();
            retryAt = null;
            channel = connect();
            Client = isOnce ? new MatchClient(channel, matchId, seat, token, rules) : new MatchClient(channel, matchId, seat, rules, playerName);
            LastCorrection = null;
            if (Client.Own != null) Client.Own.Corrected += correction => LastCorrection = correction;
            Clock = new ServerClock();
            Picture = new PictureClock();
            Who = new WhoIsWho();
            MatchClient client = Client;
            Casts = new CastBook(isOpen, id => HeroKit.Of(client, id));
            Own = new OwnPanel(() => HeroKit.Of(client, client.HeroId));
            Waiting = new WaitingSkill(() => HeroKit.Of(client, client.HeroId));
        }
    }
}
