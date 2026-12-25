using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// One bot that plays a whole match. It is given what its team sees and answers with one order at most, like a player with a mouse.
    /// It does not know the match, so it can sit in the server or behind a network connection.
    /// <para>What it does, in this order: answer a blow it has noticed, then let its modes bid (<see cref="IBotMode"/>) and do what the
    /// highest one says.</para>
    /// </summary>
    public sealed class BotPlayer
    {
        private const int SameGoalMm = 700, ThereMm = 400, SlipMm = 1_200, RestlessTicks = 2 * Simulation.TicksPerSecond, VainWalks = 2, AlongMm = 3_000, HeldTicks = 24, AlongTicks = 18;

        private const int MostHurried = Simulation.TicksPerSecond, MostThinking = 7 * Simulation.TicksPerSecond;

        private readonly BotRole _role;
        private readonly IReadOnlyList<IBotMode> _modes;
        private readonly BotReflex _reflex = new BotReflex();
        private int _lastOrderTick = int.MinValue / 2;
        private readonly int _choosesAfter;
        private readonly bool _lets; // the clock choose
        private int _lastPrey, _waitsUntil, _vainWalks;
        private Vec2 _walkedFrom, _walkedTo, _lookedFrom;
        private int _heldSince, _alongUntil, _side = 1;
        private Vec2? _steppedFrom;

        /// <param name="player">Who it is, whatever the seat: its random numbers follow this name and the seed.</param>
        /// <param name="modes">Null for the usual ones.</param>
        /// <param name="plan">The build it goes for: this spec and this upgrade. Null for one of its own.</param>
        public BotPlayer(int seat, BotRole role, BotSkill skill, ulong seed, string player, IReadOnlyList<IBotMode>? modes = null, ChoiceNode? plan = null)
        {
            if (seat < 0 || seat >= WorldState.SeatCount) throw new ArgumentOutOfRangeException(nameof(seat));
            if (role < BotRole.UpperLane || role > BotRole.Jungle) throw new ArgumentOutOfRangeException(nameof(role));
            Seat = seat;
            _role = role;
            Skill = skill ?? throw new ArgumentNullException(nameof(skill));
            Memory = new BotMemory(new RandomStream(seed, "bot-" + player), new RandomStream(seed, "bot-sense-" + player), new RandomStream(seed, "bot-smith-" + player));
            _modes = modes ?? UsualModes();
            // Its own stream, so that nothing else it does depends on what it chooses.
            var chance = new RandomStream(seed, "bot-choice-" + player);
            ChoiceSide spec = Either(), upgrade = Either();
            Plan = plan ?? new ChoiceNode(spec, upgrade);
            _choosesAfter = MostHurried + chance.Next(MostThinking);
            _lets = plan == null && ReferenceEquals(skill, BotSkill.Beginner);

            ChoiceSide Either() => chance.Next(2) == 0 ? ChoiceSide.Left : ChoiceSide.Right;
        }

        public int Seat { get; }
        public BotSkill Skill { get; }
        public BotMemory Memory { get; }

        /// <summary>The build it goes for: the spec of 2:00 and the upgrade of 6:00. What the shop recommends for it is <see cref="SpecTable.BuildOf"/>.</summary>
        public ChoiceNode Plan { get; }

        /// <summary>
        /// Its choice, a few seconds after it can. Alive or dead. Null for none, or when it is made. Whoever takes over from a player goes on with the player's spec.
        /// A beginner looks at the cards until the time is up, and gets the left one.
        /// </summary>
        public ChoiceSide? Choose(int tick, ChoiceTier? offer) => _lets || !(offer is ChoiceTier tier) || tick < ChoiceClock.OpenTick(tier) + _choosesAfter ? (ChoiceSide?)null
            : tier == ChoiceTier.Branch ? Plan.Branch : Plan.Upgrade ?? ChoiceSide.Left;

        /// <summary>The mode that decided last, for tools. Null when it answered a blow or is dead.</summary>
        public IBotMode? Mode { get; private set; }

        public static IReadOnlyList<IBotMode> UsualModes() => new IBotMode[]
        {
            new RetreatMode(), new SmithMode(), new AssaultMode(), new RingMode(), new FightMode(), new SiegeMode(), new DefendMode(), new HelpMode(), new JungleMode(), new GroupMode(), new LaneMode(),
        };

        /// <summary>It looks at the match on this tick. On others it only finishes what it has already decided.</summary>
        public bool Looks(int tick) => tick % Skill.ThinkTicks == 0;

        /// <summary>Call it once per tick. Null for no order.</summary>
        /// <param name="view">Only read when <see cref="Looks"/>.</param>
        /// <param name="isAlive">Its own hero. Nobody has to look twice to know that.</param>
        /// <param name="isRecalling">It stands still to go home. Every order would end that, so it gives none and only watches.</param>
        public BotWish? Think(int tick, TeamView? view, bool isAlive = true, bool isRecalling = false)
        {
            if (!isAlive || isRecalling) _reflex.Forget();
            if (isRecalling)
            {
                Mode = null;
                if (Looks(tick)) Memory.See(view ?? throw new ArgumentNullException(nameof(view)), Skill);
                return null;
            }
            BotWish? wish = _reflex.Due(tick);
            if (!wish.HasValue && Looks(tick)) wish = Decide(view ?? throw new ArgumentNullException(nameof(view)));
            if (!wish.HasValue || tick - _lastOrderTick < Skill.CommandGapTicks) return null;
            _lastOrderTick = tick;
            return wish;
        }

        /// <summary>For a press that is no wish, such as the key of the shop. His hand needs its time for that too.</summary>
        internal bool TryPress(int tick)
        {
            if (tick - _lastOrderTick < Skill.CommandGapTicks) return false;
            _lastOrderTick = tick;
            return true;
        }

        private BotWish? Decide(TeamView view)
        {
            Memory.See(view, Skill);
            Mode = null;
            var own = view.Own[Seat % view.Own.Count];
            if (!own.IsAlive)
            {
                Memory.IsGoingHome = false;
                Memory.CampId = EntityIds.None;
                return null;
            }
            SeenHero me = default;
            foreach (var friend in view.Friends)
                if (friend.Id == Seat + EntityIds.FirstHero) me = friend;
            Memory.Look(own, me.Def, view.Tick, Skill);
            var scene = new BotScene(view, me, _role, Skill, Memory);

            if (_reflex.Answer(scene) is BotWish step) return step;
            bool isBlocking = BotKit.IsBlocking(me);
            if (isBlocking && BotReflex.KeepsArmsUp(scene)) return null;
            // Hands off, or the answer would come too late.
            if (_reflex.IsWaiting(view.Tick + Skill.CommandGapTicks) || _reflex.IsStepping(view.Tick)) return null;

            if (!own.IsWindingUp && !own.IsBusy && BotMystic.LeaveField(scene) is BotWish outward) return outward;
            if (!own.IsWindingUp && !own.IsBusy && BotMystic.Mend(scene) is BotWish mended) return mended;

            int most = 0;
            foreach (var mode in _modes)
            {
                int desire = mode.Desire(scene);
                if (desire <= most) continue;
                most = desire;
                Mode = mode;
            }
            if (Mode == null) return null;
            var wish = Mode.Act(scene);
            if (wish.Kind == BotWishKind.Attack && wish.TargetId != _lastPrey)
            {
                _lastPrey = wish.TargetId;
                Memory.LastHitErrorHp = Memory.Error(Skill.LastHitErrorHp);
            }
            // Hands: a step too early, and the blow is gone.
            if (own.IsWindingUp && most < Wants.Careful && wish.Kind != BotWishKind.Cast && Skill.FidgetPercent > 0 && Memory.Happens(Skill.FidgetPercent))
                return BotWish.Walk(me.Place + Beside());
            // A blow that has begun is only given up to get away.
            if (own.IsWindingUp && wish.Kind != BotWishKind.Cast && most < Wants.Careful) return null;
            if (isBlocking)
            {
                // An attack or another button takes the arms down by itself. To walk faster the same button does.
                if (wish.Kind == BotWishKind.Walk || wish.Kind == BotWishKind.Recall) return BotWish.Cast(new BotAttack(me.Cast!.Value.Slot, me.Cast.Value.Aim));
                return wish.Kind == BotWishKind.Stand ? (BotWish?)null : wish;
            }
            // It walks and does not move: Braum's wall has come up in its way. So it goes along it, and to the other side when there is no way on this one.
            bool isHeld = wish.Kind == BotWishKind.Walk && own.Order == OrderKind.Move && !own.IsBusy && !own.IsRooted && me.Place == _lookedFrom;
            if (!isHeld) _heldSince = view.Tick;
            _lookedFrom = me.Place;
            if (!isHeld && view.Tick < _alongUntil && wish.Kind == BotWishKind.Walk) return null; // still on its way along it
            if (view.Tick - _heldSince >= HeldTicks && Direction.TryFrom(wish.Place - me.Place, out var ahead))
            {
                if (_steppedFrom == me.Place) _side = -_side;
                (_steppedFrom, _heldSince, _alongUntil) = (me.Place, view.Tick, view.Tick + AlongTicks);
                return BotWish.Walk(me.Place + Direction.From(new Vec2(-ahead.Y * _side, ahead.X * _side)).Offset(AlongMm));
            }
            // It cannot get any nearer: the place is inside a wall or a gate, and every order to go there ends where it stands. That is waiting too.
            bool isStuck = wish.Kind == BotWishKind.Walk && own.Order == OrderKind.None && !own.IsBusy && !own.IsRooted
                && me.Place == _walkedFrom && Ranges.InRange(_walkedTo, wish.Place, SameGoalMm);
            _vainWalks = isStuck ? _vainWalks + 1 : 0;
            if (wish.Kind == BotWishKind.Walk) (_walkedFrom, _walkedTo) = (me.Place, wish.Place);
            if (_vainWalks >= VainWalks && Skill.FidgetPercent > 0 || !IsNews(own, me, wish))
            {
                // Nobody waits for a wave like a post. A person takes a step now and then.
                bool isWaiting = wish.Kind == BotWishKind.Walk && own.Order != OrderKind.Move && own.Order != OrderKind.Attack && Skill.FidgetPercent > 0;
                if (!isWaiting) _waitsUntil = view.Tick + Memory.Random.Next(RestlessTicks) + RestlessTicks / 2;
                else if (view.Tick >= _waitsUntil) return BotWish.Walk(wish.Place + Beside());
                return null;
            }
            if (_vainWalks == 0) _waitsUntil = view.Tick + RestlessTicks;
            // Hands: the click lands beside the target, and is a step.
            if (wish.Kind == BotWishKind.Attack && Skill.SlipPercent > 0 && Memory.Happens(Skill.SlipPercent) && PlaceOf(view, wish.TargetId) is Vec2 place)
                return BotWish.Walk(place + Beside());
            return wish;
        }

        /// <summary>About a metre, in any direction.</summary>
        private Vec2 Beside() => new Vec2(Memory.Error(SlipMm), Memory.Error(SlipMm));

        /// <summary>Of a hero, minion or camp. Nobody clicks beside a gate.</summary>
        private static Vec2? PlaceOf(TeamView view, int id)
        {
            foreach (var foe in view.Foes)
                if (foe.Id == id) return foe.Place;
            foreach (var minion in view.Minions)
                if (minion.Id == id) return minion.Place;
            foreach (var camp in view.Camps)
                if (camp.Id == id) return camp.Place;
            return null;
        }

        /// <summary>False when the hero is doing exactly that already.</summary>
        private static bool IsNews(OwnHero own, SeenHero me, BotWish wish)
        {
            switch (wish.Kind)
            {
                case BotWishKind.Stand: return false;
                case BotWishKind.Attack: return own.Order != OrderKind.Attack || own.OrderTargetId != wish.TargetId;
                case BotWishKind.Walk:
                    if (own.Order == OrderKind.Move && own.Goal is Vec2 goal) return !Ranges.InRange(goal, wish.Place, SameGoalMm);
                    return own.Order == OrderKind.Attack || !Ranges.InRange(me.Place, wish.Place, ThereMm);
                default: return true;
            }
        }
    }
}
