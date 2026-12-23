using System;
using System.Collections.Generic;
using Relay.Sim;

namespace Relay.Game.Tests
{
    /// <summary>Stands in for the server until the rules are connected: the real rules for the choice, all six seats, seen by blue's first player.</summary>
    public sealed class MadeUpSpecs : ISpecs
    {
        private static readonly HeroStats[] Heroes = { StatTable.Jinwoo, StatTable.Braum, StatTable.Kite, StatTable.Jinwoo, StatTable.Braum, StatTable.Kite };

        private readonly int own;

        public MadeUpSpecs(int own = 0) => this.own = own;

        public ChoiceState Choices { get; private set; }
        public int Tick { get; set; }
        public bool IsFighting { get; set; }
        public bool IsDead { get; set; }
        public bool AreKeysTaken { get; set; }
        public bool IsOver { get; set; }
        public List<ChoiceSide> Asked { get; } = new List<ChoiceSide>();

        public SpecOffer? Offer
        {
            get
            {
                foreach (ChoiceTier tier in new[] { ChoiceTier.Branch, ChoiceTier.Upgrade })
                {
                    if (Tick < ChoiceClock.OpenTick(tier) || Tick >= ChoiceClock.DeadlineTick(tier)) continue;
                    ChoiceNode? picked = Choices.Of(own).Picked;
                    int left = ChoiceClock.DeadlineTick(tier) - Tick;
                    if (tier == ChoiceTier.Branch) return new SpecOffer(SpecOf(new ChoiceNode(ChoiceSide.Left)), SpecOf(new ChoiceNode(ChoiceSide.Right)), left, picked?.Branch);
                    ChoiceSide branch = picked?.Branch ?? ChoiceSide.Left;
                    return new SpecOffer(SpecOf(new ChoiceNode(branch, ChoiceSide.Left)), SpecOf(new ChoiceNode(branch, ChoiceSide.Right)), left, picked?.Upgrade);
                }
                return null;

                HeroSpec SpecOf(ChoiceNode node) => SpecChoice.Of(Heroes[own], node);
            }
        }

        public HeroSpec Of(int seat) => SpecChoice.Of(Heroes[seat], SpecChoice.KnownTo(Relay.Protocol.LineUp.TeamOf(own), Choices, Tick, seat));

        public void Pick(ChoiceSide side)
        {
            Asked.Add(side);
            PickFor(own, side);
        }

        public void PickFor(int seat, ChoiceSide side)
        {
            bool isUpgrade = Tick >= ChoiceClock.OpenTick(ChoiceTier.Upgrade);
            Choices = Choices.Pick(Tick, seat, isUpgrade ? new ChoiceNode(Choices.Of(seat).Picked.Value.Branch, side) : new ChoiceNode(side)).Next;
        }

        /// <summary>The clock goes on. Whoever has not chosen by the deadline gets the left one.</summary>
        public void GoTo(int tick)
        {
            Tick = tick;
            Choices = Choices.Advance(tick).Next;
        }
    }
}
