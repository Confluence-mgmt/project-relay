using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The bots of one match, up to six. Ask them before every step and give their orders to it, next to those of the people. They use
    /// nothing else: the same commands, the same intake, the same refusals.
    /// </summary>
    public sealed class MatchBots
    {
        private readonly MatchMap _map;
        private readonly BotPlayer[] _bots;
        private readonly List<StampedCommand> _orders = new List<StampedCommand>();

        /// <param name="map">The one the match is played on.</param>
        /// <param name="bots">Lowest seat first, each once.</param>
        public MatchBots(MatchMap map, IReadOnlyList<BotPlayer> bots)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            if (bots == null) throw new ArgumentNullException(nameof(bots));
            _bots = new BotPlayer[bots.Count];
            for (int i = 0; i < _bots.Length; i++)
            {
                _bots[i] = bots[i];
                if (i > 0 && bots[i].Seat <= bots[i - 1].Seat) throw new ArgumentException("Bots come lowest seat first, each once.", nameof(bots));
            }
        }

        public IReadOnlyList<BotPlayer> Bots => _bots;

        /// <summary>The usual role of a seat: solo above, carry below, and the jungle.</summary>
        public static BotRole RoleOf(int seat) => (seat % 3) switch
        {
            0 => BotRole.UpperLane,
            1 => BotRole.Jungle,
            _ => BotRole.LowerLane,
        };

        /// <summary>Their orders for the next step. The list is a new one every time.</summary>
        /// <param name="world">The match between two steps.</param>
        /// <param name="failed">Told of each bot that threw. It gives no order then, and the others go on. Null: it throws, as a tool or test wants it.</param>
        public IReadOnlyList<StampedCommand> Think(WorldState world, Action<BotPlayer, Exception>? failed = null)
        {
            _orders.Clear();
            if (world.IsOver) return Array.Empty<StampedCommand>();
            TeamView? blue = null, red = null;
            foreach (var bot in _bots)
            {
                try
                {
                    Think(world, bot, ref blue, ref red);
                }
                catch (Exception e) when (failed != null)
                {
                    failed(bot, e);
                }
            }
            return _orders.ToArray();
        }

        private void Think(WorldState world, BotPlayer bot, ref TeamView? blue, ref TeamView? red)
        {
            var hero = world.Heroes[bot.Seat];
            var team = hero.Team;
            bool looks = bot.Looks(world.Tick);
            // The one key of the shop comes first: he may be on his way out, and what else he wants he still wants at the next look.
            bool isBuying = looks && BotShopping.CanBuy(world, _map.Field, hero) && bot.TryPress(world.Tick);
            // A choice is a press too. What else it wanted comes with the next look.
            if (!isBuying && _map.Field != null && world.Choices.Offer(world.Tick, bot.Seat) is ChoiceTier tier && bot.Choose(world.Tick, tier) is ChoiceSide side)
            {
                int choice = (tier == ChoiceTier.Upgrade ? 2 : 0) + (int)side;
                _orders.Add(new StampedCommand(world.Tick, new Command(bot.Seat, world.Seats[bot.Seat].LastSequence + 1, world.Tick, Verb.Choose, choice, 0, 0)));
                return;
            }
            TeamView? view = null;
            if (looks)
                view = team == Team.Blue ? blue ??= TeamView.Of(world, _map, team) : red ??= TeamView.Of(world, _map, team);
            if (bot.Think(world.Tick, view, hero.IsAlive, hero.RecallStartTick.HasValue) is BotWish wish && OrderFor(wish, team, bot.Seat, world) is Command order)
                _orders.Add(new StampedCommand(world.Tick, order));
            else if (isBuying)
                _orders.Add(new StampedCommand(world.Tick, new Command(bot.Seat, world.Seats[bot.Seat].LastSequence + 1, world.Tick, Verb.BuyNext, 0, 0, 0)));
        }

        private static Command? OrderFor(BotWish wish, Team team, int seat, WorldState world)
        {
            int sequence = world.Seats[seat].LastSequence + 1;
            switch (wish.Kind)
            {
                case BotWishKind.Walk:
                    Vec2 place = Crossroads.OntoMap(TeamView.Turned(team, wish.Place));
                    return new Command(seat, sequence, world.Tick, Verb.Move, EntityIds.None, place.X, place.Y);
                case BotWishKind.Attack:
                    return new Command(seat, sequence, world.Tick, Verb.AttackTarget, wish.TargetId, 0, 0);
                case BotWishKind.Cast:
                    Vec2 aim = TeamView.Turned(team, wish.Aim);
                    return new Command(seat, sequence, world.Tick, Verb.CastQ + (int)wish.Slot, EntityIds.None, aim.X, aim.Y);
                case BotWishKind.Recall:
                    return new Command(seat, sequence, world.Tick, Verb.Recall, EntityIds.None, 0, 0);
                case BotWishKind.Claim:
                    return new Command(seat, sequence, world.Tick, Verb.Claim, EntityIds.None, 0, 0);
                case BotWishKind.Ping:
                    return new Command(seat, sequence, world.Tick, Verb.PingLane, wish.TargetId, 0, 0);
                default:
                    return null;
            }
        }
    }
}
