using System.Collections.Generic;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>
    /// The numbers one team knows the minions by. The real ones count all minions of the match, so a new one that is higher than it should be would
    /// tell of others that nobody has seen. These count only those the team has seen. Everyone else keeps his id, because it never changes.
    /// </summary>
    internal sealed class UnitNames
    {
        private readonly Dictionary<int, int> _nameOf = new Dictionary<int, int>();
        private readonly List<int> _idOf = new List<int>();

        /// <summary>What the team calls it. The first time gives it its number, so only ask about someone the team sees.</summary>
        public int NameOf(int id)
        {
            if (!EntityIds.IsMinion(id)) return id;
            if (_nameOf.TryGetValue(id, out int name)) return name;
            name = EntityIds.FirstMinion + _idOf.Count;
            _nameOf.Add(id, name);
            _idOf.Add(id);
            return name;
        }

        /// <summary>Who that is. <see cref="EntityIds.None"/> for a minion that the team has never seen.</summary>
        public int IdOf(int name)
        {
            if (!EntityIds.IsMinion(name)) return name;
            return name - EntityIds.FirstMinion < _idOf.Count ? _idOf[name - EntityIds.FirstMinion] : EntityIds.None;
        }
    }
}
