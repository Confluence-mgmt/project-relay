using System;

namespace Relay.Sim
{
    /// <summary>
    /// What the economy stage remembers besides the units themselves, for the whole match. Only <see cref="EconomyStage"/> writes it.
    /// Every field must also go into <see cref="WriteTo"/>, and an array must be copied in <see cref="Clone"/>. A test fails if one is forgotten.
    /// </summary>
    public sealed class EconomyState
    {
        // All by seat.
        private int[] _gold = new int[WorldState.SeatCount];
        private int[] _returnTicks = new int[WorldState.SeatCount];
        private HeroBounty[] _bounties = new HeroBounty[WorldState.SeatCount];
        private HeroContact[][] _contacts = Array.ConvertAll(new int[WorldState.SeatCount], _ => Array.Empty<HeroContact>());

        /// <summary>Everything this hero earned in this match. It only grows, and nothing costs any.</summary>
        public int GoldOf(int seat) => _gold[seat];

        /// <summary>The tick on which this dead hero is back and obeys orders again. 0 while it lives.</summary>
        public int ReturnTickOf(int seat) => _returnTicks[seat];

        /// <summary>What this hero is worth to its enemies. Show nobody more of it than <see cref="HeroBounty.ShownGold"/>.</summary>
        public HeroBounty BountyOf(int seat) => _bounties[seat];

        /// <summary>Which enemies hurt or controlled this hero since it came back, in the order it landed. Those over 8 s old may be missing.</summary>
        internal HeroContact[] ContactsOf(int seat) => _contacts[seat];

        internal void AddGold(int seat, int gold) => _gold[seat] += gold;

        /// <summary>All of it as it is now, by seat.</summary>
        internal int[] CopyGold() => (int[])_gold.Clone();

        /// <summary>The same for the bounties.</summary>
        internal HeroBounty[] CopyBounties() => (HeroBounty[])_bounties.Clone();

        internal void SetBounty(int seat, HeroBounty bounty) => _bounties[seat] = bounty;

        internal void SetReturnTick(int seat, int tick) => _returnTicks[seat] = tick;

        /// <summary>Keeps the last one of each kind from each enemy, so there are never more than six.</summary>
        internal void AddContact(int victimSeat, HeroContact added)
        {
            // A new array each time: nobody else's copy of the old one changes.
            var kept = Array.FindAll(_contacts[victimSeat], c =>
                added.Tick - c.Tick < TakedownRules.CreditTicks && (c.HeroId != added.HeroId || c.IsDamage != added.IsDamage));
            Array.Resize(ref kept, kept.Length + 1);
            kept[kept.Length - 1] = added;
            _contacts[victimSeat] = kept;
        }

        /// <summary>A death is paid once. What led to it does not count for the next one.</summary>
        internal void ForgetContacts(int victimSeat) => _contacts[victimSeat] = Array.Empty<HeroContact>();

        internal EconomyState Clone()
        {
            var clone = (EconomyState)MemberwiseClone();
            clone._gold = (int[])_gold.Clone();
            clone._returnTicks = (int[])_returnTicks.Clone();
            clone._bounties = (HeroBounty[])_bounties.Clone();
            clone._contacts = Array.ConvertAll(_contacts, c => (HeroContact[])c.Clone());
            return clone;
        }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.AddLength(_gold.Length);
            foreach (int gold in _gold) hasher.Add(gold);
            hasher.AddLength(_returnTicks.Length);
            foreach (int tick in _returnTicks) hasher.Add(tick);
            hasher.AddLength(_bounties.Length);
            foreach (var bounty in _bounties) bounty.WriteTo(hasher);
            hasher.AddLength(_contacts.Length);
            foreach (var contacts in _contacts)
            {
                hasher.AddLength(contacts.Length);
                foreach (var contact in contacts) contact.WriteTo(hasher);
            }
        }
    }
}
