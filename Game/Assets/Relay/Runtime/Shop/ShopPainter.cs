using System;
using System.Collections.Generic;
using System.Text;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// Draws the shop. All words and numbers are worked out when something changes, so that a frame in which nothing does makes nothing new.
    /// </summary>
    internal sealed class ShopPainter
    {
        private const float Dim = 0.28f;

        private readonly string[] about = new string[Highest() + 1], names = new string[Highest() + 1], prices = new string[Highest() + 1];
        private readonly ShopRefusal[] whyNot = new ShopRefusal[Highest() + 1];
        private readonly bool[] isLit = new bool[Highest() + 1], isDear = new bool[Highest() + 1]; // more than he has, wherever he is
        private readonly int[] step = new int[Highest() + 1]; // its place in the recommended build, 0 for none
        private readonly List<ItemId> pieces = new List<ItemId>();
        private readonly bool[] hasPiece = new bool[ShopPlaces.MostPieces];
        private readonly List<string> lines = new List<string>(), passive = new List<string>(), whenToBuy = new List<string>();
        private readonly string[] now = new string[ShopText.Stats.Length], then = new string[ShopText.Stats.Length];
        private readonly bool[] isBetter = new bool[ShopText.Stats.Length];
        private readonly List<StatStack> stacks = new List<StatStack>();
        private readonly List<ItemId> bag = new List<ItemId>();
        private readonly GUIContent measured = new GUIContent("");
        private GUIStyle ruler;

        private int version;
        private (int Gold, bool IsOpen, ItemId Shown, int Slot, string Search, bool IsTyping, StatKind? Chip, float Unit) seen;
        private bool hasSeen;
        private string gold, where, kind, buyText, nextText, nextPrice, swapText, pieceText, spec, specNote, sheetTitle;
        private bool canBuy;
        private ShopPlaces at;
        private float solid;

        /// <summary>How many small signs there are. The mouse can be on them.</summary>
        public int Pieces => pieces.Count;

        public ItemId Piece(int number) => number < pieces.Count ? pieces[number] : ItemId.None;

        private static int Highest()
        {
            int most = 0;
            foreach (ItemDef item in ItemTable.All) most = Math.Max(most, (int)item.Id);
            return most;
        }

        public ShopPainter()
        {
            foreach (ItemDef item in ItemTable.All) (about[(int)item.Id], names[(int)item.Id]) = ($" {ShopText.AllAbout(item)} ", $" {item.Name.ToLowerInvariant()}");
        }

        /// <summary>The first item that this search finds. One whose name begins like it goes first.</summary>
        public ItemId FirstFor(string search)
        {
            ItemId first = ItemId.None;
            foreach (ItemDef item in ItemTable.All)
            {
                if (!Fits(item.Id, search)) continue;
                if (item.Name.StartsWith(search.Trim(), StringComparison.OrdinalIgnoreCase)) return item.Id;
                if (first == ItemId.None) first = item.Id;
            }
            return first;
        }

        // Every word has to be one of its words, or the beginning of one when it is no whole word anywhere: "heal" does not find "health", but "hea" does.
        // One or two letters are the beginning of a name or a whole word: "ad" is attack damage and never "add".
        private bool Fits(ItemId item, string search)
        {
            foreach (string word in search.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (!about[(int)item].Contains(word.Length < 3 || IsWhole(word) ? $" {word} " : $" {word}") && !names[(int)item].Contains($" {word}")) return false;
            return true;
        }

        private bool IsWhole(string word)
        {
            foreach (string all in about) if (all != null && all.Contains($" {word} ")) return true;
            return false;
        }

        public void Draw(HudPen pen, Camera view, IShop shop, ShopWindow state)
        {
            Rect area = HudPen.Area(view);
            at = ShopPlaces.For(view);
            float before = pen.Scale, unit = at.UnitOf(view), console = area.yMax - FightConsole.Height * pen.Scale;
            pen.Resize(unit);
            Rect window = at.Of(view);
            solid = state.Solid;
            if (state.IsShown && !state.IsAside)
            {
                Read(shop, state, unit);
                Plate(pen, window, Look.Ink, 0.35f);
                DrawHead(pen, window, state);
                DrawLeft(pen, window, shop, state);
                DrawItems(pen, window, shop, state);
                DrawDetails(pen, window, shop, state);
                DrawSheet(pen, window);
            }
            if (state.Saying != null)
            {
                // Under the window, or where its lower edge would be, but never on what he needs in a fight.
                var line = new Rect(area.center.x - 260f * unit, Mathf.Min(window.yMax + 6f * unit, console - 44f * unit), 520f * unit, 40f * unit);
                pen.DrawPlate(line, Look.Plate);
                pen.Put(line, state.Saying, Look.Body, Look.Parchment);
            }
            pen.Resize(before);
        }

        // ---- the parts of the window -----------------------------------------------------------------------------------------------------

        private void DrawHead(HudPen pen, Rect window, ShopWindow state)
        {
            pen.Put(In(pen, window, at.Title), "Shop", Look.Heading, Look.Parchment, TextAnchor.MiddleLeft);
            Rect search = In(pen, window, at.Search);
            Plate(pen, search, Look.Hollow);
            pen.Round(search, state.IsTyping ? Look.Brass : Look.Lit, Look.Corner, Look.Line / 2f);
            bool isEmpty = state.Search.Length == 0;
            pen.Put(pen.Place(search, 10f, 0f, at.Search.width - 14f, 38f), isEmpty ? state.IsTyping ? "|" : "Name, stat, heal" : searchText, Look.Body, isEmpty ? Look.Quiet : Look.Parchment, TextAnchor.MiddleLeft);
            for (int i = 0; i < ShopText.Chips.Length; i++)
            {
                Rect chip = In(pen, window, at.Chip(i));
                StatKind stat = ShopText.Chips[i];
                bool isOn = state.Chip == stat;
                Plate(pen, chip, isOn || Is(state, ShopSpot.Chip, i) ? Look.Lit : Look.Plate);
                if (isOn) pen.Round(chip, Look.Brass, Look.Corner, Look.Line);
                pen.Picture(pen.Place(chip, 8f, 8f, 22f, 22f), StatSign.Of(stat), StatSign.ColorOf(stat));
            }
            pen.Put(In(pen, window, at.Gold), gold, Look.Number, Look.Brass, TextAnchor.MiddleLeft);
            pen.Put(In(pen, window, at.Where), where, Look.Small, isOpenHere ? Look.Parchment : Look.Quiet, TextAnchor.MiddleRight);
            Rect close = In(pen, window, at.Close);
            Plate(pen, close, state.Spot == ShopSpot.Close ? Look.Lit : Look.Plate);
            pen.Put(close, "×", Look.Number, Look.Parchment);
        }

        private void DrawLeft(HudPen pen, Rect window, IShop shop, ShopWindow state)
        {
            pen.Put(In(pen, window, at.Spec), spec, Look.Name, Look.Parchment, TextAnchor.MiddleLeft);
            pen.Put(In(pen, window, at.SpecNote), specNote, Look.Small, Look.Quiet, TextAnchor.MiddleLeft);
            ItemId goal = shop.Next?.Goal ?? ItemId.None;
            for (int i = 0; i < shop.Goals.Count && i < ShopPlaces.Steps; i++)
            {
                ItemDef item = ItemTable.Of(shop.Goals[i]);
                Rect row = In(pen, window, at.Goal(i));
                bool isNext = item.Id == goal, isMine = Has(shop, item.Id);
                Plate(pen, row, isNext || Is(state, ShopSpot.Goal, i) ? Look.Lit : Look.Plate);
                if (isNext) pen.Fill(new Rect(row.x, row.y, 4f * pen.Scale, row.height), Look.Brass);
                float tall = row.height / pen.Scale;
                DrawSign(pen, pen.Place(row, 12f, (tall - 40f) / 2f, 40f, 40f), item, isMine ? 0.45f : 1f);
                pen.Put(pen.Place(row, 62f, isNext ? tall / 2f - 21f : 0f, 154f, isNext ? 24f : tall), item.Name, Look.Body, isMine ? Look.Quiet : Look.Parchment, TextAnchor.MiddleLeft);
                if (isNext) pen.Put(pen.Place(row, 62f, tall / 2f + 2f, 150f, 18f), nextNote, Look.Small, Look.Brass, TextAnchor.MiddleLeft);
                pen.Put(pen.Place(row, 212f, 0f, 50f, tall), isMine ? "✓" : prices[(int)item.Id], Look.Small, isMine || !isDear[(int)item.Id] ? Look.Brass : Look.Ash, TextAnchor.MiddleRight);
            }

            if (swapText != null)
            {
                Rect swap = In(pen, window, at.Swap);
                Plate(pen, swap, state.Spot == ShopSpot.Swap ? Look.Lit : Look.Plate);
                pen.Round(swap, Look.Brass, Look.Corner, Look.Line / 2f);
                pen.Put(pen.Place(swap, 12f, 8f, 240f, 20f), swapWhy, Look.Small, Look.Parchment, TextAnchor.MiddleLeft);
                pen.Put(pen.Place(swap, 12f, 29f, 240f, 22f), swapText, Look.Body, Look.Brass, TextAnchor.MiddleLeft);
            }

            pen.Put(In(pen, window, at.Mine), "What you have  ·  right click sells", Look.Small, Look.Quiet, TextAnchor.MiddleLeft);
            for (int slot = 0; slot < shop.Slots.Count; slot++)
            {
                Rect place = In(pen, window, at.Slot(slot));
                ItemId item = shop.Slots[slot];
                Hollow(pen, place);
                if (item != ItemId.None) DrawSign(pen, place, ItemTable.Of(item), 1f);
                else if (slot == ItemTable.BootsSlot) pen.Picture(pen.Place(place, 9f, 9f, 22f, 22f), StatSign.Of(StatKind.MoveSpeed), Look.Lit);
                if (state.PickedSlot == slot || item != ItemId.None && Is(state, ShopSpot.Slot, slot)) pen.Round(place, Look.Brass, Look.Corner, Look.Line);
            }
            Rect undo = In(pen, window, at.Undo);
            bool canUndo = shop.IsOpen && shop.UndoCount > 0;
            Plate(pen, undo, canUndo && state.Spot == ShopSpot.Undo ? Look.Lit : Look.Plate);
            pen.Put(undo, "Take back   Z", Look.Body, canUndo ? Look.Parchment : Palette.Faint(Look.Quiet, 0.45f));

            // It fills like a glass while the gold comes in. Full and at home, it is the one thing to press.
            Rect next = In(pen, window, at.Next);
            Plate(pen, next, Look.Hollow);
            if (nextPart >= 1f && shop.IsOpen) pen.DrawPlate(next, state.Spot == ShopSpot.Next ? Look.Parchment : Look.Brass);
            else pen.Fill(new Rect(next.x, next.y, next.width * nextPart, next.height), Palette.Faint(Look.Lit, 0.4f + 0.6f * solid));
            Color ink = nextPart >= 1f && shop.IsOpen ? Look.Hollow : Look.Parchment;
            pen.Put(pen.Place(next, 14f, 0f, 36f, next.height / pen.Scale), "V", Look.Heading, ink);
            pen.Put(pen.Place(next, 62f, next.height / pen.Scale / 2f - 28f, 200f, 30f), nextText, Look.Name, ink, TextAnchor.MiddleLeft);
            pen.Put(pen.Place(next, 62f, next.height / pen.Scale / 2f + 4f, 200f, 22f), nextPrice, Look.Body, ink, TextAnchor.MiddleLeft);
        }

        private void DrawItems(HudPen pen, Rect window, IShop shop, ShopWindow state)
        {
            for (int i = 0; i < ShopPlaces.Roles; i++) pen.Put(In(pen, window, at.Role(i)), Roles[i], Look.Body, Look.Quiet);
            pen.Put(In(pen, window, at.Boots), "Boots", Look.Body, Look.Quiet, TextAnchor.MiddleLeft);
            pen.Put(In(pen, window, at.Parts), "Parts", Look.Body, Look.Quiet, TextAnchor.MiddleLeft);
            for (int i = 0; i < ItemTable.All.Count; i++)
            {
                ItemDef item = ItemTable.All[i];
                int id = (int)item.Id;
                Rect cell = In(pen, window, at.Item(item.Id));
                bool isMine = Has(shop, item.Id), isPicked = item.Id == seen.Shown && seen.Slot < 0, isPoor = isDear[id];
                float light = isLit[id] ? 1f : Dim;
                Plate(pen, cell, Palette.Faint(isPicked ? Look.Lit : Look.Plate, light));
                if (isPicked) pen.Round(cell, Look.Brass, Look.Corner, Look.Line);
                else if (isMine) pen.Round(cell, Palette.Faint(Look.Quiet, light), Look.Corner, Look.Line / 2f);
                Color name = Palette.Faint(Look.Parchment, light), price = Palette.Faint(isMine ? Look.Quiet : isPoor ? Look.Ash : Look.Brass, light);
                if (item.Kind == ItemKind.Full)
                {
                    float wide = cell.width / pen.Scale;
                    DrawSign(pen, pen.Place(cell, (wide - 40f) / 2f, 7f, 40f, 40f), item, light);
                    pen.Put(pen.Place(cell, 0f, 49f, wide, 20f), item.Name, Look.Small, name);
                    pen.Put(pen.Place(cell, 0f, 69f, wide, 18f), isMine ? "yours" : prices[id], Look.Small, price);
                    if (step[id] > 0)
                    {
                        Rect badge = pen.Place(cell, wide - 24f, 4f, 20f, 20f);
                        pen.Put(badge, Steps[step[id] - 1], Look.Small, Palette.Faint(Look.Brass, light));
                    }
                }
                else if (item.Kind != ItemKind.Boots)
                {
                    float tall = cell.height / pen.Scale, side = Mathf.Min(32f, tall - 4f);
                    DrawSign(pen, pen.Place(cell, 4f, (tall - side) / 2f, side, side), item, light);
                    pen.Put(pen.Place(cell, side + 10f, tall / 2f - 17f, 112f, 18f), item.Name, Look.Small, name, TextAnchor.MiddleLeft);
                    pen.Put(pen.Place(cell, side + 10f, tall / 2f - 1f, 112f, 17f), isMine && item.IsForFeet ? "yours" : prices[id], Look.Small, price, TextAnchor.MiddleLeft);
                }
                else
                {
                    DrawSign(pen, pen.Place(cell, 5f, 5f, 32f, 32f), item, light);
                    pen.Put(pen.Place(cell, 46f, 0f, 110f, 42f), item.Name, Look.Small, name, TextAnchor.MiddleLeft);
                    pen.Put(pen.Place(cell, cell.width / pen.Scale - 58f, 0f, 50f, 42f), isMine ? "yours" : prices[id], Look.Small, price, TextAnchor.MiddleRight);
                }
            }
        }

        private void DrawDetails(HudPen pen, Rect window, IShop shop, ShopWindow state)
        {
            Rect box = In(pen, window, at.Details);
            Plate(pen, box, Look.Plate);
            if (seen.Shown == ItemId.None) return;
            ItemDef item = ItemTable.Of(seen.Shown);
            DrawSign(pen, pen.Place(box, 12f, 12f, 60f, 60f), item, 1f);
            pen.Put(pen.Place(box, 84f, 14f, 260f, 32f), item.Name, Look.Name, Look.Parchment, TextAnchor.MiddleLeft);
            pen.Put(pen.Place(box, 84f, 46f, 260f, 22f), kind, Look.Small, Look.Quiet, TextAnchor.MiddleLeft);
            float y = 84f;
            for (int i = 0; i < lines.Count; i++, y += 24f)
            {
                StatKind stat = item.Stats.Bonuses[i].Stat;
                pen.Picture(pen.Place(box, 14f, y + 2f, 20f, 20f), StatSign.Of(stat), StatSign.ColorOf(stat));
                pen.Put(pen.Place(box, 44f, y, 300f, 24f), lines[i], Look.Body, Look.Parchment, TextAnchor.MiddleLeft);
            }
            y = at.TextTop ?? y + 8f;
            for (int i = 0; i < passive.Count; i++, y += 22f) pen.Put(pen.Place(box, at.TextX, y, at.TextWidth, 22f), passive[i], Look.Body, Look.Parchment, TextAnchor.MiddleLeft);
            if (passive.Count > 0) y += 8f;
            for (int i = 0; i < whenToBuy.Count; i++, y += 22f) pen.Put(pen.Place(box, at.TextX, y, at.TextWidth, 22f), whenToBuy[i], Look.Body, Look.Brass, TextAnchor.MiddleLeft);

            pen.Put(In(pen, window, at.PieceTitle(pieces.Count)), pieceText, Look.Small, Look.Quiet, TextAnchor.MiddleLeft);
            for (int i = 0; i < pieces.Count; i++)
            {
                Rect place = In(pen, window, at.Piece(i, pieces.Count));
                Hollow(pen, place);
                DrawSign(pen, place, ItemTable.Of(pieces[i]), 1f);
                if (hasPiece[i] || Is(state, ShopSpot.Piece, i)) pen.Round(place, Look.Brass, Look.Corner, Look.Line);
            }

            Rect buy = In(pen, window, at.Buy);
            if (canBuy) pen.DrawButton(buy, buyText, state.Spot == ShopSpot.Buy);
            else
            {
                Plate(pen, buy, Look.Hollow);
                pen.Put(buy, buyText, Look.Body, Look.Quiet);
            }
        }

        // Himself: every number as it is, and beside it what it would be with the item on the right.
        private void DrawSheet(HudPen pen, Rect window)
        {
            Rect box = In(pen, window, at.Sheet);
            Plate(pen, box, Look.Plate);
            pen.Put(pen.Place(box, 12f, 8f, 336f, 22f), sheetTitle, Look.Small, Look.Quiet, TextAnchor.MiddleLeft);
            for (int i = 0; i < ShopText.Stats.Length; i++)
            {
                float x = 10f + i / at.SheetRows * at.SheetColumn, y = 34f + i % at.SheetRows * 26f;
                StatKind stat = ShopText.Stats[i];
                bool isChanged = then[i] != null;
                pen.Picture(pen.Place(box, x, y + 4f, 16f, 16f), StatSign.Of(stat), isChanged ? StatSign.ColorOf(stat) : Palette.Faint(StatSign.ColorOf(stat), 0.55f));
                pen.Put(pen.Place(box, x + 22f, y, 86f, 24f), ShortNames[i], Look.Small, isChanged ? Look.Parchment : Look.Quiet, TextAnchor.MiddleLeft);
                pen.Put(pen.Place(box, x + at.SheetColumn - 110f, y, 102f, 24f), then[i] ?? now[i], Look.Small, !isChanged ? Look.Parchment : isBetter[i] ? Look.Brass : Look.Red, TextAnchor.MiddleRight);
            }
        }

        /// <summary>The first two stats of an item: a large sign and a small one, each in its colour. A letter tells apart what gives the same.</summary>
        private void DrawSign(HudPen pen, Rect where, ItemDef item, float light)
        {
            float side = where.width;
            Plate(pen, where, Palette.Faint(Look.Hollow, light));
            IReadOnlyList<StatBonus> stats = item.Stats.Bonuses;
            bool isPair = item.Kind != ItemKind.Part;
            // Boots all have the same first stat, so there the second one says which they are.
            StatKind first = stats[0].Stat, second = stats[stats.Count > 1 ? 1 : 0].Stat;
            pen.Picture(new Rect(where.x + side * (isPair ? 0.08f : 0.18f), where.y + side * (isPair ? 0.08f : 0.18f), side * 0.64f, side * 0.64f), StatSign.Of(first), Palette.Faint(StatSign.ColorOf(first), light));
            if (!isPair) return;
            if (stats.Count > 1) pen.Picture(new Rect(where.x + side * 0.54f, where.y + side * 0.54f, side * 0.4f, side * 0.4f), StatSign.Of(second), Palette.Faint(StatSign.ColorOf(second), light));
            if (item.Kind == ItemKind.Full) pen.Put(new Rect(where.x + side * 0.62f, where.y, side * 0.36f, side * 0.42f), Letters[(int)item.Id], Look.Small, Palette.Faint(Look.Parchment, light));
        }

        // While he walks the grounds are half see-through, and only they: what is written stays easy to read.
        private void Plate(HudPen pen, Rect where, Color ground, float thin = 0.30f)
        {
            ground.a *= thin + (1f - thin) * solid;
            pen.DrawPlate(where, ground);
        }

        // An empty place.
        private void Hollow(HudPen pen, Rect where)
        {
            Plate(pen, where, Look.Hollow);
            pen.Round(where, Look.Lit, Look.Corner, Look.Line / 2f);
        }

        private static Rect In(HudPen pen, Rect window, Rect place) => pen.Place(window, place.x, place.y, place.width, place.height);

        private static bool Is(ShopWindow state, ShopSpot spot, int number) => state.Spot == spot && state.SpotNumber == number;

        private static bool Has(IShop shop, ItemId item)
        {
            for (int i = 0; i < shop.Slots.Count; i++) if (shop.Slots[i] == item) return true;
            return false;
        }

        // ---- what is worked out only when something has changed --------------------------------------------------------------------------

        private static readonly string[] Roles = { "Fighter", "Tank", "Marksman", "Assassin", "Mage", "Support" }, Steps = { "1", "2", "3", "4", "5", "6" };
        private static readonly string[] ShortNames = Array.ConvertAll(ShopText.Stats, ShopText.ShortNameOf), Letters = FirstLetters();
        private string searchText, nextNote, swapWhy;
        private float nextPart;
        private bool isOpenHere;

        private static string[] FirstLetters()
        {
            var letters = new string[Highest() + 1];
            foreach (ItemDef item in ItemTable.All) letters[(int)item.Id] = item.Name.Substring(0, 1);
            return letters;
        }

        private void Read(IShop shop, ShopWindow state, float unit)
        {
            var key = (shop.Gold, shop.IsOpen, state.Shown(shop), state.ShownSlot(shop), state.Search, state.IsTyping, state.Chip, unit);
            if (hasSeen && version == shop.Version && key.Equals(seen)) return;
            (hasSeen, version, seen) = (true, shop.Version, key);

            gold = $"{shop.Gold} gold";
            isOpenHere = shop.IsOpen;
            where = shop.IsOpen ? "You can buy here" : "Only looking";
            searchText = state.IsTyping ? state.Search + "|" : state.Search;
            Array.Clear(step, 0, step.Length);
            for (int i = 0; i < shop.Goals.Count && i < Steps.Length; i++) step[(int)shop.Goals[i]] = i + 1;
            foreach (ItemDef item in ItemTable.All)
            {
                int id = (int)item.Id;
                int price = shop.PriceNow(item.Id);
                prices[id] = $"{price}";
                isDear[id] = price > shop.Gold;
                whyNot[id] = shop.WhyNot(item.Id);
                isLit[id] = (state.Chip == null || item.Of(state.Chip.Value) != 0) && Fits(item.Id, state.Search);
            }
            ReadLeft(shop);
            ReadDetails(shop);
            ReadSheet(shop);
        }

        private void ReadLeft(IShop shop)
        {
            spec = shop.Spec ?? shop.Hero.Name;
            specNote = shop.Spec == null ? "Good with either spec" : "What we recommend, in this order";
            swapText = swapWhy = null;
            if (shop.SwapItem != ItemId.None) (swapWhy, swapText) = (ShopText.Why(shop.SwapWhy), $"{ItemTable.Of(shop.SwapItem).Name} earlier?");

            if (shop.Next is NextPurchase next)
            {
                ItemDef item = ItemTable.Of(next.Item);
                nextText = item.Name;
                nextPart = Mathf.Clamp01(shop.Gold / (float)next.Price);
                nextPrice = shop.Gold < next.Price ? $"{next.Price - shop.Gold} more gold" : shop.IsOpen ? $"{next.Price} gold" : "Go home: B";
                nextNote = next.Item == next.Goal ? "next" : $"next: {item.Name}";
            }
            else (nextText, nextPrice, nextPart, nextNote) = ("You have it all", "", 0f, "");
        }

        private void ReadDetails(IShop shop)
        {
            lines.Clear();
            passive.Clear();
            whenToBuy.Clear();
            pieces.Clear();
            canBuy = false;
            buyText = pieceText = kind = "";
            if (seen.Shown == ItemId.None) return;
            ItemDef item = ItemTable.Of(seen.Shown);
            kind = item.Kind == ItemKind.Full ? $"{ShopText.NameOf(item.Role)}  ·  {item.Price} gold" : item.Kind == ItemKind.Boots ? $"Boots  ·  {item.Price} gold" : $"Part  ·  {item.Price} gold";
            foreach (StatBonus bonus in item.Stats.Bonuses) lines.Add(ShopText.Of(bonus));
            Wrap(ShopText.Of(item.Passive), Look.Body, at.TextWidth, passive);
            if (item.Kind != ItemKind.Part && item.Kind != ItemKind.Middle) Wrap($"Good when {ShopText.WhenToBuy(item.Id)}", Look.Body, at.TextWidth, whenToBuy);

            if (item.Parts.Count > 0)
            {
                pieceText = "Made of";
                foreach (ItemId part in item.Parts) pieces.Add(part);
                // Two of the same part are two pieces, and he may have one of them.
                bag.Clear();
                bag.AddRange(shop.Slots);
                for (int i = 0; i < pieces.Count; i++) hasPiece[i] = seen.Slot < 0 && bag.Remove(pieces[i]);
            }
            else
            {
                pieceText = "Goes into";
                foreach (ItemDef whole in ItemTable.All)
                {
                    if (!Contains(whole.Parts, item.Id) || pieces.Count == ShopPlaces.MostPieces) continue;
                    hasPiece[pieces.Count] = false;
                    pieces.Add(whole.Id);
                }
            }
            if (seen.Slot >= 0)
            {
                canBuy = shop.IsOpen;
                buyText = canBuy ? $"Sell for {HeroBag.SalePrice(item.Id)}" : ShopText.Of(ShopRefusal.NotAtHome, 0);
                return;
            }
            ShopRefusal why = whyNot[(int)item.Id];
            int price = shop.PriceNow(item.Id);
            canBuy = why == ShopRefusal.None;
            buyText = canBuy ? $"Buy for {price}" : ShopText.Of(why, price - shop.Gold);
        }

        private static bool Contains(IReadOnlyList<ItemId> parts, ItemId item)
        {
            for (int i = 0; i < parts.Count; i++) if (parts[i] == item) return true;
            return false;
        }

        private void ReadSheet(IShop shop)
        {
            bag.Clear();
            bag.AddRange(shop.Slots);
            StatSheet today = SheetOf(shop);
            string name = seen.Shown == ItemId.None ? "" : ItemTable.Of(seen.Shown).Name;
            bool isNew = false;
            if (seen.Slot >= 0)
            {
                bag[seen.Slot] = ItemId.None;
                isNew = true;
            }
            else if (seen.Shown != ItemId.None && !(Has(shop, seen.Shown) && (ItemTable.Of(seen.Shown).Kind == ItemKind.Full || ItemTable.Of(seen.Shown).Kind == ItemKind.Boots)))
            {
                ItemDef item = ItemTable.Of(seen.Shown);
                // Other boots would have to go first.
                if (item.IsForFeet && shop.Slots[ItemTable.BootsSlot] != ItemId.Sandals) bag[ItemTable.BootsSlot] = ItemId.None;
                // The shop's own rule takes out what goes into it, at any depth. When there is no slot, he sees it all the same.
                var tomorrows = new HeroBag(bag, 0);
                if (tomorrows.Buy(item.Id, item.Price, isOpen: true) == ShopRefusal.None)
                {
                    bag.Clear();
                    bag.AddRange(tomorrows.Slots);
                }
                else bag.Add(item.Id);
                isNew = true;
            }
            StatSheet tomorrow = isNew ? SheetOf(shop) : today;
            sheetTitle = !isNew ? "You now" : seen.Slot >= 0 ? $"You without {name}" : $"You with {name}";
            for (int i = 0; i < ShopText.Stats.Length; i++)
            {
                StatKind stat = ShopText.Stats[i];
                now[i] = ShopText.ValueOf(stat, today);
                then[i] = today[stat] == tomorrow[stat] ? null : $"{now[i]} → {ShopText.ValueOf(stat, tomorrow)}";
                isBetter[i] = tomorrow[stat] > today[stat];
            }
        }

        private StatSheet SheetOf(IShop shop)
        {
            stacks.Clear();
            shop.AddOtherStats(stacks);
            for (int i = 0; i < bag.Count; i++) if (bag[i] != ItemId.None) stacks.Add(new StatStack(ItemTable.Of(bag[i]).Stats));
            return new StatSheet(shop.Hero, shop.Level, stacks);
        }

        // Breaks a text into lines of this width, for 1080 lines.
        private void Wrap(string what, Lettering how, float wide, List<string> into)
        {
            if (what.Length == 0) return;
            ruler ??= new GUIStyle(GUI.skin.label);
            ruler.font = Look.FontOf(how.Face);
            ruler.fontSize = Mathf.Max(9, Mathf.RoundToInt(how.Size * seen.Unit));
            var line = new StringBuilder();
            foreach (string word in what.Split(' '))
            {
                int length = line.Length;
                if (length > 0) line.Append(' ');
                line.Append(word);
                measured.text = line.ToString();
                if (length == 0 || ruler.CalcSize(measured).x <= wide * seen.Unit) continue;
                line.Length = length;
                into.Add(line.ToString());
                line.Clear().Append(word);
            }
            into.Add(line.ToString());
        }
    }
}
