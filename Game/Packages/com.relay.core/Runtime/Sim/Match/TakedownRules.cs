using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>One time an enemy hero damaged or controlled the hero who is now dead. Damage to a shield counts too.</summary>
    public readonly struct HeroContact
    {
        /// <param name="heroId">The enemy hero who did it.</param>
        /// <param name="tick">When it landed.</param>
        /// <param name="isDamage">False for a slow, root, stun or push that did no damage.</param>
        public HeroContact(int heroId, int tick, bool isDamage)
        {
            if (heroId <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(heroId));
            HeroId = heroId;
            Tick = tick;
            IsDamage = isDamage;
        }

        public int HeroId { get; }
        public int Tick { get; }
        public bool IsDamage { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(HeroId);
            hasher.Add(Tick);
            hasher.Add(IsDamage);
        }
    }

    /// <summary>Gold for one hero.</summary>
    public readonly struct GoldShare
    {
        public GoldShare(int heroId, int gold)
        {
            HeroId = heroId;
            Gold = gold;
        }

        public int HeroId { get; }
        public int Gold { get; }
    }

    /// <summary>
    /// Who gets a dead hero (SPEC section 08). The contacts are those with the dead hero, in the order they landed.
    /// Only enemies belong in there. Old ones may stay in, they are left out here.
    /// </summary>
    public static class TakedownRules
    {
        /// <summary>8 s, half-open: what landed on tick 100 counts for a death on 339, not on 340.</summary>
        public const int CreditTicks = 8 * Simulation.TicksPerSecond;

        /// <summary>
        /// The hero who gets the takedown: the killer if a hero did it, else the one who damaged the dead hero last.
        /// On one tick that is the later contact in the list. <see cref="EntityIds.None"/> if there is nobody.
        /// </summary>
        /// <param name="killerId">
        /// The hero whose hit killed, or <see cref="EntityIds.None"/> for a minion, structure, camp, boss or fountain.
        /// </param>
        public static int TakerOf(int deathTick, int killerId, IReadOnlyList<HeroContact> contacts)
        {
            if (contacts == null) throw new ArgumentNullException(nameof(contacts));

            int taker = EntityIds.None, latest = 0;
            for (int i = 0; i < contacts.Count; i++)
            {
                var contact = contacts[i];
                if (!Counts(contact, deathTick) || !contact.IsDamage) continue;
                if (taker != EntityIds.None && contact.Tick < latest) continue;
                taker = contact.HeroId;
                latest = contact.Tick;
            }
            return killerId != EntityIds.None ? killerId : taker;
        }

        /// <summary>
        /// Splits <see cref="GoldRules.AssistTotal"/> between everyone else who helped, lowest id first.
        /// What does not divide goes to the lowest id. Without a takedown there is no assist either.
        /// </summary>
        /// <param name="takerId">What <see cref="TakerOf"/> said.</param>
        public static GoldShare[] Assists(int deathTick, int takerId, IReadOnlyList<HeroContact> contacts)
        {
            if (contacts == null) throw new ArgumentNullException(nameof(contacts));

            var helpers = new List<int>();
            for (int i = 0; i < contacts.Count; i++)
            {
                int id = contacts[i].HeroId;
                if (Counts(contacts[i], deathTick) && id != takerId && !helpers.Contains(id)) helpers.Add(id);
            }
            if (takerId == EntityIds.None || helpers.Count == 0) return Array.Empty<GoldShare>();

            helpers.Sort();
            var shares = new GoldShare[helpers.Count];
            for (int i = 0; i < shares.Length; i++)
            {
                int gold = GoldRules.AssistTotal / shares.Length;
                if (i == 0) gold += GoldRules.AssistTotal % shares.Length;
                shares[i] = new GoldShare(helpers[i], gold);
            }
            return shares;
        }

        private static bool Counts(HeroContact contact, int deathTick)
        {
            if (contact.Tick > deathTick) throw new ArgumentException("A contact is later than the death.", nameof(contact));
            return deathTick - contact.Tick < CreditTicks;
        }
    }
}
