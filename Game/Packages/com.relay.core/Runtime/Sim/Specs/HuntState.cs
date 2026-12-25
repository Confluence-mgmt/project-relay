using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Hunter's heads (docs/design/TREES.md, "The hunt, in full"). Each of the three enemies counts once in a hunt. All three finish it: that stays for
    /// the match, and a new hunt begins with three missing heads. After <see cref="SpecTable.HuntMost"/> of them it is over.
    /// <para>It never changes itself: put what <see cref="After"/> gives back in its place. Kills are public (ruling R115), so all of it is.</para>
    /// </summary>
    public readonly struct HuntState
    {
        // Two are the most she can hold, because the third finishes the hunt.
        private readonly int _firstHead, _lastHead;

        private HuntState(int finished, int firstHead, int lastHead) => (Finished, _firstHead, _lastHead) = (finished, firstHead, lastHead);

        /// <summary>For a client, which is told of it. In which order she got the heads it does not know, and needs not.</summary>
        /// <param name="heads">Of the running hunt, two at most.</param>
        public static HuntState Told(int finished, IReadOnlyList<int> heads)
        {
            if (finished < 0 || finished > SpecTable.HuntMost) throw new ArgumentOutOfRangeException(nameof(finished));
            if (heads == null || heads.Count > 2) throw new ArgumentException("Two heads at most.", nameof(heads));
            return new HuntState(finished, heads.Count > 0 ? heads[0] : EntityIds.None, heads.Count > 1 ? heads[1] : EntityIds.None);
        }

        /// <summary>0 to 3. They are never lost.</summary>
        public int Finished { get; }

        /// <summary>Heads of the running hunt, 0 to 2.</summary>
        public int Heads => (_firstHead != EntityIds.None ? 1 : 0) + (_lastHead != EntityIds.None ? 1 : 0);

        public bool IsOver => Finished >= SpecTable.HuntMost;

        public bool Has(int heroId) => heroId != EntityIds.None && (heroId == _firstHead || heroId == _lastHead);

        /// <summary>His head is the last one that is missing. He gets the small bow beside his portrait.</summary>
        public bool IsLastMissing(int heroId) => Heads == 2 && !Has(heroId);

        /// <summary>
        /// Once at the end of each tick on which a hero fell. All that fell are judged by the hunt as it was before, so nothing depends on who fell first:
        /// if two finish it together, neither is a head of the next one.
        /// </summary>
        /// <param name="fallen">The enemies who fell on this tick with her part in it (<see cref="HadPart"/>), in any order.</param>
        /// <param name="hasDied">She fell on this tick too. Then she gets none, and loses her last one.</param>
        public HuntState After(IReadOnlyList<int> fallen, bool hasDied)
        {
            if (fallen == null) throw new ArgumentNullException(nameof(fallen));
            if (IsOver) return this;
            if (hasDied) return _lastHead != EntityIds.None ? new HuntState(Finished, _firstHead, EntityIds.None) : new HuntState(Finished, EntityIds.None, EntityIds.None);

            // Lower number first. All three are of one team, so that favours nobody.
            var heads = new List<int>();
            for (int i = 0; i < fallen.Count; i++)
            {
                if (!EntityIds.IsHero(fallen[i])) throw new ArgumentOutOfRangeException(nameof(fallen));
                if (!Has(fallen[i]) && !heads.Contains(fallen[i])) heads.Add(fallen[i]);
            }
            heads.Sort();
            if (_lastHead != EntityIds.None) heads.Insert(0, _lastHead);
            if (_firstHead != EntityIds.None) heads.Insert(0, _firstHead);
            if (heads.Count >= WorldState.SeatCount / 2) return new HuntState(Finished + 1, EntityIds.None, EntityIds.None);
            return new HuntState(Finished, heads.Count > 0 ? heads[0] : EntityIds.None, heads.Count > 1 ? heads[1] : EntityIds.None);
        }

        /// <summary>Whether she killed him or helped: the rule by which the gold is shared (<see cref="TakedownRules"/>), damage or control in the last 8 s.</summary>
        /// <param name="contacts">With the dead hero, as the economy keeps them. Before it forgets them.</param>
        public static bool HadPart(int herId, int deathTick, int killerId, IReadOnlyList<HeroContact> contacts)
        {
            int taker = TakedownRules.TakerOf(deathTick, killerId, contacts);
            if (taker == herId) return true;
            foreach (var share in TakedownRules.Assists(deathTick, taker, contacts, 0)) if (share.HeroId == herId) return true;
            return false;
        }

        public void WriteTo(StateHasher hasher)
        {
            hasher.Add(Finished);
            hasher.Add(_firstHead);
            hasher.Add(_lastHead);
        }
    }
}
