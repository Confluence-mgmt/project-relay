using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Bots
{
    /// <summary>
    /// Somebody simple and steady who plays a lane: hits the nearest minion, hits an enemy hero who is near and not healthier than himself, presses Q when it reaches,
    /// goes home at 35% HP, and hits a gate when his wave stands before it. He sees everything a third of a second late, gives two orders a second, never presses at
    /// the right moment on purpose, and knows no plan. Whoever loses to him clearly is a beginner. He shares nothing with the bots.
    /// </summary>
    internal sealed class SteadyPlayer
    {
        private const int LateTicks = 10, OrderEvery = 15;

        private readonly int _seat, _side;
        private readonly Queue<Command?> _orders = new();
        private bool _isGoingHome;
        private int _lastSequence;

        public SteadyPlayer(int seat) => (_seat, _side) = (seat, seat < 3 ? -1 : 1);

        /// <summary>What he decided a third of a second ago.</summary>
        public Command? Play(WorldState world)
        {
            // He chooses too, a third of a second late as with everything: the fists that go first into the wave get the tough spec, the arrows the long bow.
            if (world.Choices.Offer(world.Tick, _seat) is ChoiceTier tier && world.Tick == ChoiceClock.OpenTick(tier) + LateTicks)
            {
                int side = _seat % 3 == 2 ? 2 : 1;
                _lastSequence = Math.Max(_lastSequence, world.Seats[_seat].LastSequence) + 1;
                return new Command(_seat, _lastSequence, 0, Verb.Choose, (tier == ChoiceTier.Upgrade ? 2 : 0) + side, 0, 0);
            }
            _orders.Enqueue(world.Tick % OrderEvery == _seat ? Decide(world) : null);
            // The one key of the shop, between two orders. The others have it too.
            var hero = world.Heroes[_seat];
            int gold = world.EconomyMemory.GoldOf(_seat);
            if (world.Tick % OrderEvery == (_seat + 5) % OrderEvery && HeroBag.IsOpen(hero.IsAlive, hero.Position, new Vec2(_side * 68_000, 0))
                && ShopAdvice.NextFor(hero.Def.Stats!, hero.Bag, gold, spec: hero.Spec.Spec) is NextPurchase next && next.Price <= hero.Bag.PocketGold(gold))
            {
                if (_orders.Count > LateTicks) _orders.Dequeue();
                _lastSequence = Math.Max(_lastSequence, world.Seats[_seat].LastSequence) + 1;
                return new Command(_seat, _lastSequence, 0, Verb.BuyNext, 0, 0, 0);
            }
            if (_orders.Count <= LateTicks || !(_orders.Dequeue() is Command order) || !world.Heroes[_seat].IsAlive) return null;
            _lastSequence = Math.Max(_lastSequence, world.Seats[_seat].LastSequence) + 1;
            return new Command(_seat, _lastSequence, 0, order.Verb, order.TargetId, order.AimXMm, order.AimYMm);
        }

        private Command? Decide(WorldState world)
        {
            var me = world.Heroes[_seat];
            if (!me.IsAlive) return null;
            var home = new Vec2(_side * 68_000, 0);
            if (me.Hp * 100 < me.MaxHp * 35) _isGoingHome = true;
            if (me.Hp * 100 > me.MaxHp * 95) _isGoingHome = false;
            if (_isGoingHome) return Go(home);

            long To(Vec2 place) => (place - me.Position).LengthSquared;
            bool IsNear(Vec2 place, int mm) => Ranges.InRange(me.Position, place, mm);
            var gates = world.Structures.Where(s => s.Team != me.Team && s.IsAlive).ToArray();
            bool IsShotAt(Vec2 place) => gates.Any(g => Ranges.InRange(g.Place, place, 11_500) && !world.Minions.Any(m => m.Team == me.Team && m.IsAlive && Ranges.InRange(m.Place, g.Place, 9_000)));

            var foe = world.Heroes.Where(h => h.Team != me.Team && h.IsAlive && IsNear(h.Position, 7_000) && TeamSight.Sees(world, TestField.Map.Sight, me.Team, world.UnitAt(h.Seat)))
                .OrderBy(h => To(h.Position)).FirstOrDefault();
            if (foe != null && foe.Hp <= me.Hp * 11 / 10 && !IsShotAt(foe.Position))
            {
                bool isInReach = IsNear(foe.Position, me.Def.Q?.Strikes?.RangeMm - 300 ?? 0);
                if (isInReach && me.Abilities[0].Charges > 0 && !me.Cast.HasValue) return Aim(Verb.CastQ, foe.Position - me.Position);
                return On(foe.EntityId);
            }

            var minion = world.Minions.Where(m => m.Team != me.Team && m.IsAlive && IsNear(m.Place, 9_000) && !IsShotAt(m.Place)).OrderBy(m => To(m.Place)).Select(m => m.Id).FirstOrDefault();
            if (minion != 0) return On(minion);
            var gate = gates.Where(g => IsNear(g.Place, 14_000) && !IsShotAt(g.Place) && (g.Kind == UnitKind.Gate || gates.Length < 3)).OrderBy(g => To(g.Place)).Select(g => g.Id).FirstOrDefault();
            if (gate != 0) return On(gate);
            var lane = _seat % 3 == 2 ? SmithLane.Lower : SmithLane.Upper;
            var front = world.Minions.Where(m => m.Team == me.Team && m.Lane == lane && m.IsAlive).OrderBy(m => m.Place.X * _side).Select(m => (Vec2?)m.Place).FirstOrDefault();
            return Go(front is Vec2 first ? new Vec2(first.X + _side * 2_000, first.Y) : new Vec2(_side * 40_000, lane == SmithLane.Upper ? 26_000 : -26_000));

            Command On(int id) => new(_seat, 0, 0, Verb.AttackTarget, id, 0, 0);
            Command Go(Vec2 to) => new(_seat, 0, 0, Verb.Move, EntityIds.None, to.X, to.Y);
            Command Aim(Verb verb, Vec2 way) => new(_seat, 0, 0, verb, EntityIds.None, way.X, way.Y);
        }
    }
}
