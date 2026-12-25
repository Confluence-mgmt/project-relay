using System;
using System.Linq;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>What a player may know of the choices of one of the six (<see cref="SpecChoice.KnownTo"/>), and of a hunt, which is public as all kills are.</summary>
    public readonly struct SpecSnapshot : IEquatable<SpecSnapshot>
    {
        private const int Enemies = WorldState.SeatCount / 2;

        private readonly byte _node, _hunt;

        /// <param name="node">What he has picked. Null when he has not, or when it is still a secret.</param>
        /// <param name="hunt">Of a Hunter.</param>
        public SpecSnapshot(int seat, ChoiceNode? node, HuntState hunt = default)
        {
            int heads = 0, first = EntityIds.FirstHero + (seat < Enemies ? Enemies : 0);
            for (int i = 0; i < Enemies; i++) if (hunt.Has(first + i)) heads |= 1 << i;
            (_node, _hunt) = (ToByte(node), (byte)(hunt.Finished << Enemies | heads));
        }

        private SpecSnapshot(byte node, byte hunt) => (_node, _hunt) = (node, hunt);

        /// <summary>Known to the own team at once, and to the enemy when it begins. What a hero plays with now is in <see cref="HeroSnapshot.Node"/>.</summary>
        public ChoiceNode? Node => ToNode(_node);

        /// <summary>0 to 3 whole hunts.</summary>
        public int HuntsFinished => _hunt >> Enemies;

        /// <summary>The head of this enemy is one she has in the running hunt.</summary>
        /// <param name="enemyIndex">0 solo, 1 jungle, 2 carry.</param>
        public bool HasHead(int enemyIndex) => enemyIndex >= 0 && enemyIndex < Enemies && (_hunt & 1 << enemyIndex) != 0;

        /// <summary>All of the hunt, for the rules of the client.</summary>
        /// <param name="seat">Whose it is.</param>
        public HuntState HuntOf(int seat)
        {
            var self = this;
            int first = EntityIds.FirstHero + (seat < Enemies ? Enemies : 0);
            return HuntState.Told(HuntsFinished, Enumerable.Range(0, Enemies).Where(self.HasHead).Select(i => first + i).ToArray());
        }

        public bool Equals(SpecSnapshot other) => _node == other._node && _hunt == other._hunt;

        public override bool Equals(object? obj) => obj is SpecSnapshot other && Equals(other);

        public override int GetHashCode() => _node << 8 | _hunt;

        /// <summary>0 for none, 1 and 2 for the specs, 3 to 6 for the upgrades of the left one and of the right one.</summary>
        internal static byte ToByte(ChoiceNode? node) => !(node is ChoiceNode n) ? (byte)0 : (byte)(n.Upgrade is ChoiceSide upgrade ? 2 * (int)n.Branch + (int)upgrade : (int)n.Branch);

        internal static ChoiceNode? ToNode(int number) =>
            number == 0 ? (ChoiceNode?)null : number <= 2 ? new ChoiceNode((ChoiceSide)number) : new ChoiceNode((ChoiceSide)((number - 1) / 2), (ChoiceSide)(2 - number % 2));

        internal const int MostNode = 6, NodeBits = 3, HuntBits = 5;

        internal MessageRefusal Check() =>
            _node > MostNode ? MessageRefusal.UnknownEnum : HuntsFinished > SpecTable.HuntMost || (_hunt & (1 << Enemies) - 1) == (1 << Enemies) - 1 ? MessageRefusal.OutOfRange : MessageRefusal.None;

        internal void Write(ref BitWriter bits, ref WireWriter writer)
        {
            bits.Write(ref writer, _node, NodeBits);
            bits.Write(ref writer, _hunt != 0);
            if (_hunt != 0) bits.Write(ref writer, _hunt, HuntBits);
        }

        internal static SpecSnapshot Read(ref BitReader bits, ref WireReader reader)
        {
            int node = bits.Read(ref reader, NodeBits);
            return new SpecSnapshot((byte)node, (byte)(bits.Read(ref reader) ? bits.Read(ref reader, HuntBits) : 0));
        }
    }
}
