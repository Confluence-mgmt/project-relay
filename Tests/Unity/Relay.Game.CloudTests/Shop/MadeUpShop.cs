using System;
using System.Collections.Generic;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game.Tests
{
    /// <summary>A shop on made-up gold with the real rules behind it, which does what is asked at once.</summary>
    internal sealed class MadeUpShop : IShop
    {
        private ItemBuild build = ItemTable.Builds[0];
        private bool isSwapped;

        public HeroBag Bag { get; private set; } = new HeroBag();
        public int Earned { get; set; }
        public List<string> Asked { get; } = new List<string>();

        public int Version { get; set; } = 1;
        public HeroStats Hero => build.Hero;
        public int Level { get; set; } = 1;
        public int Gold => Bag.PocketGold(Earned);
        public IReadOnlyList<ItemId> Slots => Bag.Slots;
        public bool IsOpen { get; set; } = true;
        public int LastHurtTick { get; set; }
        public bool IsWalking { get; set; }
        public string Spec { get; set; } = "Iron Body";

        // An order of its own, so that the tests do not have to change with every number that is weighed again.
        public IReadOnlyList<ItemId> Goals { get; private set; } = new[] { ItemId.Grudgebearer, ItemId.IronSoles, ItemId.NettleMail, ItemId.UnfallenSash, ItemId.Hushcloak, ItemId.Slowheart };

        public NextPurchase? Next
        {
            get
            {
                // The advice makes a list, so it is only asked for when something has changed.
                if (adviceFor == (Version, Earned)) return advice;
                adviceFor = (Version, Earned);
                return advice = ShopAdvice.BuildOf(build.Hero) == build ? ShopAdvice.NextFor(build.Hero, Bag, Earned, isSwapped) : ShopAdvice.Next(Bag, Earned, Goals);
            }
        }

        private (int, int) adviceFor;
        private NextPurchase? advice;

        public ItemId SwapItem => IsSwapSuggested && !isSwapped ? build.SwapItem : ItemId.None;
        public SwapWhen SwapWhy => build.SwapWhen;
        public bool IsSwapSuggested { get; set; }
        public int UndoCount => Bag.UndoCount;

        public void Play(ItemBuild which) => (build, Goals, Spec, Version) = (which, which.Items, which.Spec, Version + 1);

        public void AddOtherStats(List<StatStack> to)
        {
            if (Stack != null) to.Add(new StatStack(Stack));
        }

        /// <summary>What a spec or a passive gives him. Null for nothing.</summary>
        public StatSource Stack { get; set; }

        public int PriceNow(ItemId item) => Bag.PriceNow(item);
        public ShopRefusal WhyNot(ItemId item) => Bag.Clone().Buy(item, Earned, IsOpen);

        public void Buy(ItemId item) => Do($"buy {item}", () => Bag.Buy(item, Earned, IsOpen));
        public void BuyNext() => Buy(Next!.Value.Item);
        public void Sell(int slot) => Do($"sell {slot}", () => Bag.Sell(slot, IsOpen));
        public void Undo() => Do("undo", () => Bag.Undo(IsOpen));

        public void TakeSwap()
        {
            Asked.Add("swap");
            (Goals, isSwapped, Version) = (build.Swapped(), true, Version + 1);
        }

        /// <summary>The server is far away: nothing is done before <see cref="Answer"/>.</summary>
        public bool IsFar { get; set; }

        private readonly Queue<Func<ShopRefusal>> open = new Queue<Func<ShopRefusal>>();

        public void Answer()
        {
            while (open.Count > 0) if (open.Dequeue()() == ShopRefusal.None) Version++;
        }

        private void Do(string what, Func<ShopRefusal> how)
        {
            Asked.Add(what);
            open.Enqueue(how);
            if (!IsFar) Answer();
        }
    }

    /// <summary>The shop on the screen, with nothing else on it.</summary>
    internal sealed class ShopStage : MonoBehaviour
    {
        private readonly HudPen pen = new HudPen();

        public ShopScreen Screen { get; }
        public ShopWindow Window => Screen.Window;
        public MadeUpShop Shop { get; } = new MadeUpShop();
        public Camera View { get; set; }

        /// <summary>What is left for the fight.</summary>
        public DuelButtons Fight;

        /// <summary>A window over the shop. Null for none.</summary>
        public IGameWindow Above { get; set; }

        /// <summary>To measure what everything else costs.</summary>
        public bool IsOff { get; set; }

        public ShopStage() => Screen = new ShopScreen(() => Shop);

        private void Update()
        {
            if (IsOff) return;
            Screen.Update(View, Time.unscaledTime);
            Fight = DuelControls.Read(View);
            Above?.Filter(ref Fight, View);
            Screen.Filter(ref Fight, View);
        }

        private void OnGUI()
        {
            if (!IsOff && pen.Prepare(View)) Screen.Draw(pen, View);
        }
    }
}
