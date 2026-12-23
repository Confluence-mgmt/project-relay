using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>
    /// The bots of a match. They sit in every seat that nobody has taken when it starts, and in that of a player who has been gone for a
    /// while, until he is back. All they do is give orders, like anybody else. What they know is <see cref="Relay.Sim.TeamView"/>.
    /// </summary>
    internal sealed class BotSeats
    {
        /// <summary>How long a player may be gone before a bot plays for him (SPEC section 22). Until then his hero goes on with his last order.</summary>
        public const int TakeOverTicks = 5 * Simulation.TicksPerSecond;

        private readonly MatchMap _map;
        private readonly BotSkill _skill;
        private readonly Action<string> _log;
        private readonly BotPlayer?[] _bots = new BotPlayer?[WorldState.SeatCount];
        private readonly bool[] _wasHeld = new bool[WorldState.SeatCount];
        private readonly int[] _goneTicks = new int[WorldState.SeatCount], _turns = new int[WorldState.SeatCount];
        private MatchBots _playing;
        private readonly bool[] _isFaultLogged = new bool[WorldState.SeatCount];
        private readonly Func<int, int, BotPlayer> _make;

        /// <param name="make">Only for tests: another bot than <see cref="NewBot"/>, for a seat and a turn.</param>
        public BotSeats(MatchMap map, BotSkill skill, ulong seed, Action<string> log, Func<int, int, BotPlayer>? make = null)
        {
            _map = map;
            _skill = skill;
            _log = log;
            _make = make ?? ((seat, turn) => NewBot(seat, skill, seed, turn));
            _playing = new MatchBots(map, Array.Empty<BotPlayer>());
        }

        /// <summary>By seat.</summary>
        public IReadOnlyList<bool> Taken => Array.ConvertAll(_bots, b => b != null);

        /// <summary>A bot that knows nothing of the match yet. Someone who takes over in the middle has not seen what was before either.</summary>
        /// <param name="turn">0 for the first bot in this seat, 1 for the next.</param>
        public static BotPlayer NewBot(int seat, BotSkill skill, ulong seed, int turn) =>
            new BotPlayer(seat, MatchBots.RoleOf(seat), skill, seed, $"seat-{seat}-{turn}");

        /// <summary>Call it once before every step of the match.</summary>
        /// <param name="isHeld">By seat: a player is there now.</param>
        /// <returns>Their orders for this step.</returns>
        public IReadOnlyList<StampedCommand> Think(WorldState world, IReadOnlyList<bool> isHeld)
        {
            bool isNew = false;
            for (int seat = 0; seat < _bots.Length; seat++)
            {
                bool hadBot = _bots[seat] != null;
                if (isHeld[seat])
                {
                    _wasHeld[seat] = true;
                    _goneTicks[seat] = 0;
                    _bots[seat] = null;
                }
                else if (!hadBot && (!_wasHeld[seat] || ++_goneTicks[seat] > TakeOverTicks))
                {
                    _bots[seat] = _make(seat, _turns[seat]++);
                }
                if (hadBot == (_bots[seat] != null)) continue;
                isNew = true;
                _log(hadBot ? $"The bot leaves seat {seat}" : $"A {_skill} bot plays {HeroPicks.NameOf(world.Heroes[seat].Def)} in seat {seat}");
            }
            if (isNew) _playing = new MatchBots(_map, _bots.OfType<BotPlayer>().ToArray());

            // A mistake in a bot is no reason to take the match from the players, or their orders from the other bots.
            return _playing.Think(world, (bot, e) =>
            {
                if (!_isFaultLogged[bot.Seat]) _log($"The bot in seat {bot.Seat} failed on tick {world.Tick}, and maybe later too: {e}");
                _isFaultLogged[bot.Seat] = true;
            });
        }
    }
}
