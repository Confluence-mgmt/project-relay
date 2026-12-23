using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>What a <see cref="StatBonus"/> does with its number.</summary>
    public enum StatBonusKind
    {
        /// <summary>So much more, in the unit of the stat.</summary>
        Flat = 0,

        /// <summary>Bp more, or less below zero, of what comes from the level.</summary>
        OfLevel = 1,

        /// <summary>Bp more or less of what comes from items.</summary>
        OfItems = 2,

        /// <summary>Bp more or less of everything together.</summary>
        OfAll = 3,
    }

    /// <summary>One line of an item, a stack or a spec: "14 attack damage", "20% more armor from items".</summary>
    public readonly struct StatBonus
    {
        /// <param name="amount">At most <see cref="StatTable.Most"/>, up or down.</param>
        public StatBonus(StatKind stat, int amount, StatBonusKind kind = StatBonusKind.Flat)
        {
            if (stat < 0 || (int)stat >= StatTable.StatCount) throw new ArgumentOutOfRangeException(nameof(stat));
            if (kind < StatBonusKind.Flat || kind > StatBonusKind.OfAll) throw new ArgumentOutOfRangeException(nameof(kind));
            if (amount < -StatTable.Most || amount > StatTable.Most) throw new ArgumentOutOfRangeException(nameof(amount));
            Stat = stat;
            Amount = amount;
            Kind = kind;
        }

        public StatKind Stat { get; }
        public int Amount { get; }
        public StatBonusKind Kind { get; }
    }

    /// <summary>Something that changes a sheet: an item, a stack of a passive, a spec or an upgrade. Never changes, so heroes may share it.</summary>
    public sealed class StatSource
    {
        private readonly StatBonus[] _bonuses;

        /// <param name="isItem">Specs may scale what comes from items, and Braum's magic counts only health from items. Stacks are no items.</param>
        public StatSource(bool isItem, params StatBonus[] bonuses)
        {
            if (bonuses == null) throw new ArgumentNullException(nameof(bonuses));
            IsItem = isItem;
            _bonuses = (StatBonus[])bonuses.Clone();
        }

        public bool IsItem { get; }
        public IReadOnlyList<StatBonus> Bonuses => _bonuses;
    }

    /// <summary>A source and how often it counts: 1 for an item, the number of stacks for a passive.</summary>
    public readonly struct StatStack
    {
        /// <param name="count">At most <see cref="StatTable.Most"/>.</param>
        public StatStack(StatSource source, int count = 1)
        {
            if (count < 0 || count > StatTable.Most) throw new ArgumentOutOfRangeException(nameof(count));
            Source = source ?? throw new ArgumentNullException(nameof(source));
            Count = count;
        }

        public StatSource Source { get; }
        public int Count { get; }
    }
}
