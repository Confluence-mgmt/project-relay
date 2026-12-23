using System.Collections.Generic;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// All that the shop on screen knows, and all that it can ask for. Everything in here is what the server said, never a guess. The window decides
    /// nothing: whether something can be bought, what it costs and what comes next are answered here.
    /// <para>What it promises: slots, prices, <see cref="Next"/>, <see cref="WhyNot"/> and <see cref="UndoCount"/> are all of one and the same snapshot.
    /// Every purchase, sale and undo that was done changes <see cref="Slots"/>, and with them <see cref="Version"/>. Every one that was not done calls
    /// <see cref="ShopWindow.Refused"/> once. Until one of the two the window asks for nothing else, at most for a second. It is one object for a whole match,
    /// and none after the match. Most of it is read on every frame, so reading must make nothing new.</para>
    /// </summary>
    public interface IShop
    {
        /// <summary>Another number whenever anything in here has changed, gold and <see cref="IsOpen"/> aside. Then the window reads it all again.</summary>
        int Version { get; }

        HeroStats Hero { get; }
        int Level { get; }

        /// <summary>What he can spend.</summary>
        int Gold { get; }

        /// <summary>By slot, the first is for the feet (<see cref="ItemTable.BootsSlot"/>).</summary>
        IReadOnlyList<ItemId> Slots { get; }

        /// <summary>His spec and his stacks: everything that changes his sheet and is no item.</summary>
        void AddOtherStats(List<StatStack> to);

        /// <summary>Whether he can buy, sell and take back now: at home or dead (<see cref="HeroBag.IsOpen"/>). Looking is always possible.</summary>
        bool IsOpen { get; }

        /// <summary>Whether he is on his feet and moving. Then the player has to see where he goes.</summary>
        bool IsWalking { get; }

        /// <summary>When an enemy last hurt him. Any number that changes then will do.</summary>
        int LastHurtTick { get; }

        /// <summary>The name of his spec. Null as long as he has none.</summary>
        string Spec { get; }

        /// <summary>What is recommended, first to last.</summary>
        IReadOnlyList<ItemId> Goals { get; }

        /// <summary>What the one key buys. Null when nothing is left.</summary>
        NextPurchase? Next { get; }

        /// <summary>When what they have calls for another order (<see cref="ShopAdvice.SuggestsSwap"/>): what should come earlier. Else <see cref="ItemId.None"/>.</summary>
        ItemId SwapItem { get; }

        SwapWhen SwapWhy { get; }

        /// <summary>How many purchases and sales can be taken back.</summary>
        int UndoCount { get; }

        /// <summary>Without the parts that he has.</summary>
        int PriceNow(ItemId item);

        /// <summary><see cref="ShopRefusal.None"/> when it can be bought now.</summary>
        ShopRefusal WhyNot(ItemId item);

        // ---- What the player asks for. The answer is a new version, or a refusal for ShopWindow.Refused. ----

        void Buy(ItemId item);

        /// <summary>What <see cref="Next"/> is when the server reads it. So two quick presses buy two steps, and not the first one twice.</summary>
        void BuyNext();
        void Sell(int slot);
        void Undo();

        /// <summary>He takes the other order. It never happens by itself.</summary>
        void TakeSwap();
    }
}
