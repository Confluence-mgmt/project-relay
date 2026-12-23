using System;
using System.Collections.Generic;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// The shop of the match that runs. What he owns, earned and spent is what the newest snapshot says, and the rules of the shop work out the rest from it.
    /// What he asks for goes to the server. Nothing is guessed: until the answer comes, nothing here changes.
    /// </summary>
    public sealed class MatchShop : IShop
    {
        private readonly Func<MatchClient> clientNow;
        private readonly Func<MatchMap> mapNow;
        private readonly List<EnemyLook> looks = new List<EnemyLook>();

        private MatchClient client;
        private HeroBag bag = new HeroBag();
        private BagSnapshot seen = BagSnapshot.Empty;
        private ScoresMessage scores;
        private ItemBuild build;
        private bool isSwapped, suggestsSwap;
        private int lastHp;

        /// <param name="clientNow">Null when there is no match.</param>
        /// <param name="mapNow">The one of the match, or null.</param>
        public MatchShop(Func<MatchClient> clientNow, Func<MatchMap> mapNow) => (this.clientNow, this.mapNow) = (clientNow, mapNow);

        /// <summary>Reads what the server said last. Call it once a frame.</summary>
        /// <returns>This, or null as long as there is nothing to buy: before and after a match, and in a duel.</returns>
        public IShop Read()
        {
            MatchClient now = clientNow();
            if (now != client) Forget(now);
            SnapshotMessage newest = client?.State.Newest;
            if (client?.Status != ClientStatus.Playing || newest?.Match == null || newest.Match.Phase.Status > MatchStatus.Overtime || !(mapNow()?.Field is MatchField field)) return null;
            if (!(client.State.Seat is int seat) || !(client.Heroes[seat].Stats is HeroStats stats) || !(newest.Find(client.HeroId) is HeroSnapshot own)) return null;

            if (Hero != stats)
            {
                (Hero, build) = (stats, ShopAdvice.BuildOf(stats));
                Version++;
            }
            if (Level != own.Level || !seen.Equals(newest.Match.Bag))
            {
                (Level, seen) = (own.Level, newest.Match.Bag);
                bag = new HeroBag(seen.Slots, seen.SpentGold);
                Version++;
            }
            if (Earned != newest.Match.Gold || adviceFor != Version)
            {
                Earned = newest.Match.Gold;
                Advise();
            }
            if (scores != client.State.Scores) LookAtThem(seat);
            // Without an item that gave him health he has less at once. That is no hit.
            if (own.Hp < Math.Min(lastHp, own.MaxHp)) LastHurtTick = newest.Tick;
            lastHp = own.Hp;
            IsOpen = HeroBag.IsOpen(own.Hp > 0, own.Position, field.Fountain(LineUp.TeamOf(seat)));
            IsWalking = own.Hp > 0 && newest.Own?.Order != OrderKind.None && newest.Own?.Order != OrderKind.Hold;
            return this;
        }

        public int Version { get; private set; }
        public HeroStats Hero { get; private set; }
        public int Level { get; private set; } = 1;
        public int Gold => bag.PocketGold(Earned);
        public IReadOnlyList<ItemId> Slots => bag.Slots;
        public bool IsOpen { get; private set; }
        public bool IsWalking { get; private set; }
        public int LastHurtTick { get; private set; }

        /// <summary>Nobody has one yet.</summary>
        public string Spec => null;

        public IReadOnlyList<ItemId> Goals { get; private set; }
        public NextPurchase? Next { get; private set; }
        public ItemId SwapItem => suggestsSwap && !isSwapped ? build.SwapItem : ItemId.None;
        public SwapWhen SwapWhy => build.SwapWhen;
        public int UndoCount => seen.UndoCount;

        private int Earned { get; set; }
        private int adviceFor = -1;

        public void AddOtherStats(List<StatStack> to) { }

        public int PriceNow(ItemId item) => bag.PriceNow(item);
        public ShopRefusal WhyNot(ItemId item) => bag.Clone().Buy(item, Earned, IsOpen);

        public void Buy(ItemId item) => client.Buy(item);
        public void BuyNext() => client.BuyNext(isSwapped);
        public void Sell(int slot) => client.Sell(slot);
        public void Undo() => client.UndoTrade();

        public void TakeSwap()
        {
            isSwapped = true;
            Version++;
            Advise();
        }

        private void Forget(MatchClient now)
        {
            (client, bag, seen, scores) = (now, new HeroBag(), BagSnapshot.Empty, null);
            (isSwapped, suggestsSwap, lastHp, Hero) = (false, false, 0, null);
        }

        private void Advise()
        {
            Goals = isSwapped ? build.Swapped() : build.Items;
            Next = ShopAdvice.NextFor(Hero, bag, Earned, isSwapped);
            adviceFor = Version;
        }

        // Their items as they were last seen: the server says no more than that.
        private void LookAtThem(int own)
        {
            scores = client.State.Scores;
            looks.Clear();
            for (int seat = 0; seat < scores?.Seats.Count; seat++)
                if (LineUp.TeamOf(seat) != LineUp.TeamOf(own) && client.Heroes[seat].Stats is HeroStats stats) looks.Add(new EnemyLook(stats, scores.Seats[seat].Items));
            bool suggests = ShopAdvice.SuggestsSwap(build, looks);
            if (suggests == suggestsSwap) return;
            suggestsSwap = suggests;
            Version++;
        }
    }
}
