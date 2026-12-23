using System;

namespace Relay.Sim
{
    /// <summary>Which of the two. Left is the first in the hero's list, and key 1.</summary>
    public enum ChoiceSide
    {
        Left = 1,
        Right = 2,
    }

    /// <summary>
    /// A place in the tree of any hero: a branch, or an upgrade together with the branch it belongs to. What it changes is
    /// not known here. The default value is no place at all.
    /// </summary>
    public readonly struct ChoiceNode : IEquatable<ChoiceNode>
    {
        /// <summary>Takes any numbers, because they may come from a player. <see cref="IsKnown"/> tells whether they are right.</summary>
        public ChoiceNode(ChoiceSide branch, ChoiceSide? upgrade = null)
        {
            Branch = branch;
            Upgrade = upgrade;
        }

        public ChoiceSide Branch { get; }

        /// <summary>Null for a branch without an upgrade.</summary>
        public ChoiceSide? Upgrade { get; }

        public ChoiceTier Tier => Upgrade.HasValue ? ChoiceTier.Upgrade : ChoiceTier.Branch;

        public bool IsKnown => IsSide(Branch) && (!Upgrade.HasValue || IsSide(Upgrade.Value));

        public static bool operator ==(ChoiceNode a, ChoiceNode b) => a.Equals(b);

        public static bool operator !=(ChoiceNode a, ChoiceNode b) => !a.Equals(b);

        public bool Equals(ChoiceNode other) => Branch == other.Branch && Upgrade == other.Upgrade;

        public override bool Equals(object? obj) => obj is ChoiceNode other && Equals(other);

        public override int GetHashCode() => (int)Branch * 4 + (int)(Upgrade ?? 0);

        public override string ToString() => Upgrade.HasValue ? $"{Branch}.{Upgrade}" : $"{Branch}";

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Branch);
            hasher.Add(Upgrade.HasValue);
            if (Upgrade.HasValue) hasher.Add((int)Upgrade.Value);
        }

        private static bool IsSide(ChoiceSide side) => side == ChoiceSide.Left || side == ChoiceSide.Right;
    }
}
