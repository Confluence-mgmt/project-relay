using System;
using System.Collections.Generic;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The shop on screen. It holds what the player looks at and searches for, and nothing else: all that is true comes from <see cref="IShop"/>, and
    /// whatever he does is only asked for there.
    /// <para><see cref="ShopScreen"/> puts it on the screen.</para>
    /// </summary>
    public sealed class ShopWindow
    {
        private const float DoubleClickSeconds = 0.35f, SayingSeconds = 1.8f, FadeSeconds = 0.15f;

        /// <summary>
        /// So long nothing else is asked for when no answer comes. At 140 ms of ping it is there after 240 ms: the way there and back, a tick, and two until the
        /// next snapshot. An order that gets lost goes again after 200 ms and then after 400, so even two lost ones are in time.
        /// </summary>
        private const float AnswerSeconds = 1f;

        /// <summary>The search closed under his fingers because he was hurt. The letters that are on their way are no orders.</summary>
        private const float DeafSeconds = 0.5f;

        private const int LongestSearch = 18;

        private readonly ShopPainter painter = new ShopPainter();

        private bool wasOpenHere, hasSeen;
        private int hurtTick;
        private ItemId clicked;
        private float last, clickedAt = -10f, saidAt = -10f, waitsUntil = -10f, deafUntil = -10f;
        private readonly ItemId[] before = new ItemId[ItemTable.SlotCount]; // what he had when the last version was read
        private int seenVersion;

        public bool IsShown { get; private set; }

        /// <summary>
        /// Set it while the table of all six is held up. Both at once cannot be read, and who shops wants to know what the others wear: so the shop goes
        /// aside, takes no click, and is there again as it was when Tab comes up.
        /// </summary>
        public bool IsAside { get; set; }

        private bool wasShown; // when this frame began. A click that closes it was still its own

        /// <summary>Whether letters go into the search. Then no key means anything else.</summary>
        public bool IsTyping { get; private set; }

        /// <summary>The search has just closed under his fingers, and more letters may come.</summary>
        public bool IsDeaf => last < deafUntil;

        public string Search { get; private set; } = "";

        /// <summary>Only items with this stat are bright. Null for all.</summary>
        public StatKind? Chip { get; private set; }

        /// <summary>What was clicked last. It stays on the right while the mouse is on nothing else.</summary>
        public ItemId Picked { get; private set; }

        /// <summary>The slot that he clicked, to sell it. -1 for none.</summary>
        public int PickedSlot { get; private set; } = -1;

        /// <summary>What is to be heard of it, usually <see cref="SoundBook.Click"/>. Null, and it is silent.</summary>
        public Action<Sound> Heard { get; set; }

        /// <summary>1 while he stands. While he walks it goes to 0, and he is seen through the window.</summary>
        public float Solid { get; private set; } = 1f;

        /// <summary>What the mouse is on.</summary>
        public ShopSpot Spot { get; private set; }

        public int SpotNumber { get; private set; }

        /// <summary>The last thing that is to be told, such as why something was refused. Null when it is old.</summary>
        public string Saying { get; private set; }

        /// <summary>The item on the right: the one under the mouse, else the picked one, else what comes next.</summary>
        public ItemId Shown(IShop shop)
        {
            ItemId pointed = PointedAt(shop);
            return pointed != ItemId.None ? pointed : PickedSlot >= 0 ? shop.Slots[PickedSlot] : Picked != ItemId.None ? Picked : shop.Next?.Item ?? ItemId.None;
        }

        /// <summary>The slot whose item is on the right, -1 when it is one of the shop's.</summary>
        public int ShownSlot(IShop shop)
        {
            int slot = Spot == ShopSpot.Slot ? SpotNumber : PointedAt(shop) == ItemId.None ? PickedSlot : -1;
            return slot >= 0 && shop.Slots[slot] != ItemId.None ? slot : -1;
        }

        private ItemId PointedAt(IShop shop) => Spot switch
        {
            ShopSpot.Item => (ItemId)SpotNumber,
            ShopSpot.Goal => SpotNumber < shop.Goals.Count ? shop.Goals[SpotNumber] : ItemId.None,
            ShopSpot.Slot => shop.Slots[SpotNumber],
            ShopSpot.Piece => painter.Piece(SpotNumber),
            ShopSpot.Next => shop.Next?.Item ?? ItemId.None,
            ShopSpot.Swap => shop.SwapItem,
            _ => ItemId.None,
        };

        /// <summary>Another match. Nothing stays open.</summary>
        public void Forget()
        {
            Close();
            wasShown = hasSeen = false;
            waitsUntil = deafUntil = -10f;
            Saying = null;
        }

        /// <param name="view">What the game is seen with.</param>
        /// <param name="now">Seconds of any clock.</param>
        public void Update(IShop shop, in ShopButtons pressed, Camera view, float now)
        {
            if (Saying != null && now > saidAt + SayingSeconds) Saying = null;
            Hear(shop, now);
            wasShown = IsShown && !IsAside;
            if (IsShown && IsInTheWay(shop))
            {
                if (IsTyping) deafUntil = now + DeafSeconds;
                Close();
            }
            wasOpenHere = shop.IsOpen;
            hurtTick = shop.LastHurtTick;
            float passed = Mathf.Clamp01((now - last) / FadeSeconds);
            last = now;
            Solid = !IsShown ? shop.IsWalking ? 0f : 1f : Mathf.Clamp01(Solid + (shop.IsWalking ? -passed : passed));

            if (!IsTyping && now >= deafUntil)
            {
                if (pressed.Toggle)
                {
                    if (IsShown) Close();
                    else
                    {
                        IsShown = true;
                        Heard?.Invoke(Sound.WindowOpen);
                    }
                }
                if (pressed.BuyNext) BuyNext(shop, now);
            }
            if (!IsShown) return;
            if (IsAside)
            {
                // All keys are the game's again.
                IsTyping = false;
                Spot = ShopSpot.None;
                return;
            }

            Point(view, pressed.Mouse);
            if (IsTyping) Type(pressed);
            else
            {
                if (pressed.Undo) TakeBack(shop, now);
                if (pressed.Sell) Sell(shop, ShownSlot(shop), now);
                if (pressed.Enter) Buy(shop, Shown(shop), now);
            }
            if (pressed.Escape) Leave();
            if (pressed.Click) Click(shop, now);
            if (pressed.RightClick) RightClick(shop, now);
        }

        // It must never cover the way home or a fight: it closes when he leaves the place where he can buy, and when he is hurt, wherever that is.
        private bool IsInTheWay(IShop shop) => wasOpenHere && !shop.IsOpen || shop.LastHurtTick != hurtTick;

        /// <summary>Whether this point of the picture belongs to the shop, so that a click there is no order.</summary>
        public bool Covers(Camera view, Vector2 mouse) => (wasShown || IsShown && !IsAside) && At(view, mouse, out _) != ShopSpot.None;

        /// <summary>Takes away from the fight what was meant for the shop.</summary>
        public void Filter(ref DuelButtons pressed, Camera view)
        {
            if (IsDeaf) pressed = MouseOf(pressed);
            if (!wasShown && !IsShown || IsAside) return;
            // Enter buys here, and the numbers belong to nobody outside. Escape and the like are for one window only.
            pressed.Again = pressed.HasKeys = false;
            pressed.Seat = null;
            pressed.Choice = null;
            if (Covers(view, pressed.Mouse))
            {
                pressed.RightClick = pressed.LeftClick = false;
                pressed.WalkTo = null;
                DuelControls.DropMouse(ref pressed);
            }
            // While he types no key is left, also none that comes to the game later. The mouse beside the window goes on.
            if (IsTyping) pressed = MouseOf(pressed);
        }

        private static DuelButtons MouseOf(in DuelButtons all) =>
            new DuelButtons { RightClick = all.RightClick, LeftClick = all.LeftClick, WalkTo = all.WalkTo, HasCursor = all.HasCursor, Mouse = all.Mouse, Cursor = all.Cursor };

        public void Draw(HudPen pen, Camera view, IShop shop)
        {
            if (IsShown && !IsAside || Saying != null) painter.Draw(pen, view, shop, this);
        }

        /// <summary>The server did not do it.</summary>
        public void Refused(IShop shop, ShopRefusal why, float now)
        {
            waitsUntil = -10f;
            Refuse(ShopText.Of(why, 0), now);
        }

        // ---- what he does ----------------------------------------------------------------------------------------------------------------

        private void Close()
        {
            if (IsShown) Heard?.Invoke(Sound.WindowClose);
            IsShown = IsTyping = false;
            Search = "";
            Chip = null;
            Picked = ItemId.None;
            PickedSlot = -1;
            Spot = ShopSpot.None;
        }

        // Escape goes back one step at a time.
        private void Leave()
        {
            if (IsTyping || Search.Length > 0 || Chip != null)
            {
                IsTyping = false;
                Search = "";
                Chip = null;
            }
            else Close();
        }

        private void Point(Camera view, Vector2 mouse)
        {
            Spot = At(view, mouse, out int which);
            SpotNumber = which;
        }

        private ShopSpot At(Camera view, Vector2 mouse, out int which)
        {
            ShopPlaces places = ShopPlaces.For(view);
            float unit = places.UnitOf(view);
            Rect window = places.Of(view);
            return places.At(new Vector2((mouse.x - window.x) / unit, (Screen.height - mouse.y - window.y) / unit), painter.Pieces, out which);
        }

        private void Type(in ShopButtons pressed)
        {
            if (pressed.Backspace && Search.Length > 0) Search = Search.Substring(0, Search.Length - 1);
            if (pressed.Typed != null) Search = (Search + pressed.Typed).TrimStart();
            if (Search.Length > LongestSearch) Search = Search.Substring(0, LongestSearch);
            if (!pressed.Enter) return;
            // The first one that fits is picked. Enter once more buys it.
            IsTyping = false;
            if (Search.Length > 0) Pick(painter.FirstFor(Search));
        }

        private void Click(IShop shop, float now)
        {
            IsTyping = Spot == ShopSpot.Search;
            switch (Spot)
            {
                case ShopSpot.Close: Close(); break;
                case ShopSpot.Buy when ShownSlot(shop) >= 0: Sell(shop, ShownSlot(shop), now); break;
                case ShopSpot.Buy: Buy(shop, Shown(shop), now); break;
                case ShopSpot.Next: BuyNext(shop, now); break;
                case ShopSpot.Undo: TakeBack(shop, now); break;
                case ShopSpot.Swap when shop.SwapItem != ItemId.None: shop.TakeSwap(); break;
                case ShopSpot.Chip: Chip = Chip == ShopText.Chips[SpotNumber] ? (StatKind?)null : ShopText.Chips[SpotNumber]; break;
                case ShopSpot.Slot:
                    Pick(ItemId.None);
                    if (shop.Slots[SpotNumber] != ItemId.None) PickedSlot = SpotNumber;
                    break;
                case ShopSpot.Item:
                case ShopSpot.Goal:
                case ShopSpot.Piece:
                    ItemId item = PointedAt(shop);
                    if (item == ItemId.None) break;
                    bool isSecond = item == clicked && now < clickedAt + DoubleClickSeconds;
                    (clicked, clickedAt) = (isSecond ? ItemId.None : item, now);
                    Pick(item);
                    if (isSecond) Buy(shop, item, now);
                    break;
            }
        }

        private void RightClick(IShop shop, float now)
        {
            if (Spot == ShopSpot.Slot) Sell(shop, ShownSlot(shop), now);
            else if (Spot == ShopSpot.Item || Spot == ShopSpot.Goal || Spot == ShopSpot.Piece) Buy(shop, PointedAt(shop), now);
        }

        private void Pick(ItemId item)
        {
            Picked = item;
            PickedSlot = -1;
        }

        private void BuyNext(IShop shop, float now)
        {
            if (IsWaiting(now)) return;
            if (!(shop.Next is NextPurchase next)) Refuse("You have everything", now);
            else if (shop.WhyNot(next.Item) == ShopRefusal.None)
            {
                waitsUntil = now + AnswerSeconds;
                shop.BuyNext();
            }
            else Buy(shop, next.Item, now); // and that says why not
        }

        // One thing at a time. Until the answer is here the prices, the next step and the slots are the old ones: V twice would buy one part twice, and a slot
        // may hold something else by the time it is sold.
        private bool IsWaiting(float now) => now < waitsUntil;

        private void Buy(IShop shop, ItemId item, float now)
        {
            if (item == ItemId.None || IsWaiting(now)) return;
            ShopRefusal why = shop.WhyNot(item);
            if (why == ShopRefusal.None)
            {
                waitsUntil = now + AnswerSeconds;
                shop.Buy(item);
            }
            else Refuse($"{ItemTable.Of(item).Name}: {ShopText.Of(why, shop.PriceNow(item) - shop.Gold)}", now);
        }

        private void Sell(IShop shop, int slot, float now)
        {
            if (slot < 0 || IsWaiting(now)) return;
            if (!shop.IsOpen) Refuse(ShopText.Of(ShopRefusal.NotAtHome, 0), now);
            else
            {
                waitsUntil = now + AnswerSeconds;
                shop.Sell(slot);
            }
        }

        private void TakeBack(IShop shop, float now)
        {
            if (IsWaiting(now)) return;
            if (!shop.IsOpen) Refuse(ShopText.Of(ShopRefusal.NotAtHome, 0), now);
            else if (shop.UndoCount == 0) Refuse(ShopText.Of(ShopRefusal.NothingToUndo, 0), now);
            else
            {
                waitsUntil = now + AnswerSeconds;
                shop.Undo();
            }
        }

        // Said only when it is true, not when it is asked for.
        private void Hear(IShop shop, float now)
        {
            if (hasSeen && shop.Version == seenVersion) return;
            IReadOnlyList<ItemId> slots = shop.Slots;
            bool isMore = false, isLess = false;
            for (int slot = 0; slot < slots.Count; slot++)
            {
                if (hasSeen && slots[slot] != before[slot] && slots[slot] != ItemId.None) Say($"{ItemTable.Of(slots[slot]).Name} is yours", now);
                if (hasSeen && slots[slot] != before[slot]) (isMore, isLess) = (isMore || slots[slot] != ItemId.None, isLess || slots[slot] == ItemId.None);
                // The answer. Another version alone is none: he may only have a new level.
                if (slots[slot] != before[slot]) waitsUntil = -10f;
                before[slot] = slots[slot];
            }
            // An item takes its parts with it, and that is a purchase all the same.
            if (isMore || isLess) Heard?.Invoke(isMore ? Sound.Buy : Sound.Sell);
            if (PickedSlot >= 0 && slots[PickedSlot] == ItemId.None) PickedSlot = -1;
            seenVersion = shop.Version;
            hasSeen = true;
        }

        private void Refuse(string why, float now)
        {
            Say(why, now);
            Heard?.Invoke(Sound.Refused);
        }

        private void Say(string what, float now)
        {
            Saying = what;
            saidAt = now;
        }
    }
}
