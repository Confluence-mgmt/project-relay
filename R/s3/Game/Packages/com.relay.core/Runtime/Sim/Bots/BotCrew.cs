using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// All test bots of a match (SPEC section 32). They are here to play whole matches in tests, not to play well.
    /// Nothing in it ever changes, so a plain copy is a save: every call gives back the next state.
    /// </summary>
    public readonly struct BotCrew
    {
        /// <summary>All of them think on ticks 0, 6, 12 and so on, and keep their wish in between.</summary>
        public const int PeriodTicks = 6;

        private readonly BotState[]? _bots;

        /// <param name="bots">Lowest seat first. Seats of people are simply missing.</param>
        public BotCrew(IReadOnlyList<(int Seat, BotRole Role)> bots)
        {
            if (bots == null) throw new ArgumentNullException(nameof(bots));
            _bots = new BotState[bots.Count];
            for (int i = 0; i < _bots.Length; i++)
            {
                var (seat, role) = bots[i];
                if (seat < 0 || role < BotRole.TrainingTarget || role > BotRole.Jungle) throw new ArgumentOutOfRangeException(nameof(bots));
                if (i > 0 && seat <= _bots[i - 1].Seat) throw new ArgumentException("Bots come lowest seat first, each once.", nameof(bots));
                _bots[i] = new BotState(seat, role);
            }
        }

        private BotCrew(BotState[] bots) => _bots = bots;

        /// <summary>Lowest seat first.</summary>
        public IReadOnlyList<BotState> Bots => _bots ?? Array.Empty<BotState>();

        /// <summary>
        /// The bots think on this tick. Give a wish to the match on such a tick only, or a cast happens more than once.
        /// </summary>
        public static bool IsThinking(int tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            return tick % PeriodTicks == 0;
        }

        /// <summary>Tells a training target to cast. It does so at its next thought. A newer order replaces an older one.</summary>
        public BotCrew Order(int seat, BotAttack attack)
        {
            var bots = Copy();
            for (int i = 0; i < bots.Length; i++)
            {
                if (bots[i].Seat != seat || bots[i].Role != BotRole.TrainingTarget) continue;
                bots[i] = bots[i].With(attack);
                return new BotCrew(bots);
            }
            throw new ArgumentException($"There is no training target in seat {seat}.", nameof(seat));
        }

        /// <param name="views">One for each bot, lowest seat first. Not read between thoughts, see <see cref="IsThinking"/>.</param>
        public BotCrew Think(int tick, IReadOnlyList<BotView> views)
        {
            if (!IsThinking(tick)) return this;
            if (views == null) throw new ArgumentNullException(nameof(views));
            var bots = Copy();
            if (views.Count != bots.Length) throw new ArgumentException("Every bot needs one view.", nameof(views));
            for (int i = 0; i < bots.Length; i++)
            {
                if (views[i].Seat != bots[i].Seat) throw new ArgumentException("Views come in the order of the bots.", nameof(views));
                bots[i] = bots[i].Think(tick, views[i]);
            }
            return new BotCrew(bots);
        }

        /// <summary>Field order is fixed.</summary>
        public void WriteTo(StateHasher hasher)
        {
            hasher.AddLength(Bots.Count);
            foreach (var bot in Bots) bot.WriteTo(hasher);
        }

        private BotState[] Copy() => _bots == null ? Array.Empty<BotState>() : (BotState[])_bots.Clone();
    }
}
