using System;

namespace Relay.Sim
{
    public enum BotRole
    {
        /// <summary>Stands still, and casts what it is told to. See <see cref="BotCrew.Order"/>.</summary>
        TrainingTarget = 1,

        UpperLane = 2,
        LowerLane = 3,
        Jungle = 4,
    }

    /// <summary>Where a jungle bot is on its round. The first three are the camps.</summary>
    public enum BotStep
    {
        Camp1 = 0,
        Camp2 = 1,
        Camp3 = 2,
        Lane = 3,
        Boss = 4,
    }

    /// <summary>What one bot keeps between two thoughts. Nothing in it ever changes, so a plain copy is a save.</summary>
    public readonly struct BotState
    {
        /// <summary>Below this much of its HP a bot goes home. Exactly this much is still enough.</summary>
        public const int RetreatPercent = 30;

        internal BotState(int seat, BotRole role, BotWish wish = default, BotAttack? order = null, bool isRetreating = false,
            BotStep step = BotStep.Camp1, int helpUntil = 0)
        {
            Seat = seat;
            Role = role;
            Wish = wish;
            Order = order;
            IsRetreating = isRetreating;
            Step = step;
            HelpUntil = helpUntil;
        }

        public int Seat { get; }
        public BotRole Role { get; }

        /// <summary>From its last thought.</summary>
        public BotWish Wish { get; }

        /// <summary>What a training target will cast at its next thought.</summary>
        public BotAttack? Order { get; }

        /// <summary>On its way home, until its HP are full or it dies.</summary>
        public bool IsRetreating { get; }

        public BotStep Step { get; }

        /// <summary>On this tick a jungle bot stops helping a lane. Zero outside of <see cref="BotStep.Lane"/>.</summary>
        public int HelpUntil { get; }

        internal BotState With(BotAttack order) => new BotState(Seat, Role, Wish, order, IsRetreating, Step, HelpUntil);

        internal BotState Think(int tick, BotView view)
        {
            // An order given to a dead target is lost.
            if (view.Hp == 0) return new BotState(Seat, Role, step: Step, helpUntil: HelpUntil);
            if (Role == BotRole.TrainingTarget)
                return new BotState(Seat, Role, Order is BotAttack attack ? BotWish.Cast(attack) : default);

            bool isRetreating = IsRetreating ? view.Hp < view.MaxHp : view.Hp * 100L < view.MaxHp * (long)RetreatPercent;
            if (isRetreating)
                return new BotState(Seat, Role, BotWish.Walk(view.Home), isRetreating: true, step: Step, helpUntil: HelpUntil);

            if (Role != BotRole.Jungle)
                return new BotState(Seat, Role, LaneBot.Think(view, Role == BotRole.UpperLane ? SmithLane.Upper : SmithLane.Lower));
            var step = Step;
            int helpUntil = HelpUntil;
            var wish = JungleBot.Think(tick, view, ref step, ref helpUntil);
            return new BotState(Seat, Role, wish, step: step, helpUntil: helpUntil);
        }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Seat);
            hasher.Add((int)Role);
            Wish.WriteTo(hasher);
            hasher.Add(Order.HasValue);
            if (Order is BotAttack order)
            {
                hasher.Add((int)order.Slot);
                hasher.Add(order.Aim.X);
                hasher.Add(order.Aim.Y);
            }
            hasher.Add(IsRetreating);
            hasher.Add((int)Step);
            hasher.Add(HelpUntil);
        }
    }
}
