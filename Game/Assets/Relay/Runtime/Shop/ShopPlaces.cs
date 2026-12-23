using System;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>What the mouse can be on.</summary>
    public enum ShopSpot { None, Window, Item, Goal, Slot, Chip, Search, Close, Buy, Next, Undo, Swap, Piece }

    /// <summary>
    /// Where everything stands in the shop, for 1080 lines and counted from the upper left corner of the window. Nothing ever moves, whatever is
    /// searched for or bought, so that a hand learns the way.
    /// <para>Left: what is recommended, what he has, and the one key. Middle: all items by role, boots and parts. Right: the one he looks at, and himself
    /// before and after.</para>
    /// </summary>
    public static class ShopPlaces
    {
        public const float Width = 1524f, Height = 796f, FromTop = 56f;
        public const int Roles = 6, Steps = 6, MostPieces = 12;

        private const float Edge = Look.Room, Left = 272f, Right = 360f, Middle = Width - Left - Right - 4f * Edge, MiddleX = Left + 2f * Edge, RightX = Width - Right - Edge;
        private const float Top = 76f, Column = Middle / Roles, Cell = 92f, Line = 46f;

        private static readonly Rect[] Items = LayOut(); // by the number of the item

        public static readonly Rect Title = new Rect(Edge, 12f, Left, 48f), Search = new Rect(MiddleX, 18f, 236f, 38f), Gold = new Rect(RightX, 16f, 200f, 42f),
            Close = new Rect(Width - Edge - 38f, 18f, 38f, 38f), Where = new Rect(RightX + 118f, 16f, 196f, 42f);

        public static readonly Rect Spec = new Rect(Edge, Top, Left, 30f), SpecNote = new Rect(Edge, Top + 28f, Left, 20f), Swap = new Rect(Edge, 510f, Left, 58f),
            Mine = new Rect(Edge, 580f, Left, 20f), Undo = new Rect(Edge, 654f, Left, 34f), Next = new Rect(Edge, 700f, Left, 80f);

        public static readonly Rect Details = new Rect(RightX, Top, Right, 446f), Buy = new Rect(RightX + 12f, 458f, Right - 24f, 52f), Sheet = new Rect(RightX, 534f, Right, 246f);

        /// <summary>Of the text under the name of an item.</summary>
        public const float TextWidth = Right - 24f;

        /// <summary>A window that is too narrow or too low for it gets a smaller one.</summary>
        public static float UnitOf(Camera view)
        {
            Rect area = view.pixelRect;
            return Mathf.Min(HudPen.ScaleOf(view), Mathf.Min(area.width / (Width + 2f * Look.Gap), area.height / (Height + FromTop + 200f)));
        }

        /// <summary>The window in the picture.</summary>
        public static Rect Of(Rect area, float unit) => new Rect(area.center.x - Width / 2f * unit, area.y + FromTop * unit, Width * unit, Height * unit);

        public static Rect Item(ItemId item) => Items[(int)item];

        public static Rect Role(int column) => new Rect(MiddleX + column * Column, Top, Column - 6f, 24f);

        public static readonly Rect Boots = new Rect(MiddleX, Top + 28f + 4f * (Cell + 6f) + 4f, 300f, 22f), Parts = new Rect(MiddleX, Boots.yMax + Line + 10f, 300f, 22f);

        public static Rect Goal(int step) => new Rect(Edge, Top + 54f + step * 62f, Left, 56f);

        public static Rect Slot(int slot) => new Rect(Edge + slot * 44f + (slot == ItemTable.BootsSlot ? 0f : 4f), 602f, 40f, 40f);

        public static Rect Chip(int chip) => new Rect(Search.xMax + 12f + chip * 44f, 18f, 38f, 38f);

        /// <summary>What it is made of, or what it goes into. In the window's place for the details.</summary>
        /// <param name="top">Where they begin.</param>
        public static Rect Piece(int piece, float top) => new Rect(Details.x + 12f + piece % 8 * 42f, top + piece / 8 * 42f, 38f, 38f);

        /// <summary>What lies under this point.</summary>
        /// <param name="which">The number of the item, step, slot, chip or piece.</param>
        /// <param name="pieces">How many there are now.</param>
        public static ShopSpot At(Vector2 point, int pieces, float piecesTop, out int which)
        {
            which = 0;
            if (!new Rect(0f, 0f, Width, Height).Contains(point)) return ShopSpot.None;
            for (which = 0; which < Items.Length; which++) if (Items[which].Contains(point)) return ShopSpot.Item;
            for (which = 0; which < Steps; which++) if (Goal(which).Contains(point)) return ShopSpot.Goal;
            for (which = 0; which < ItemTable.SlotCount; which++) if (Slot(which).Contains(point)) return ShopSpot.Slot;
            for (which = 0; which < ShopText.Chips.Length; which++) if (Chip(which).Contains(point)) return ShopSpot.Chip;
            for (which = 0; which < pieces; which++) if (Piece(which, piecesTop).Contains(point)) return ShopSpot.Piece;
            which = 0;
            return Search.Contains(point) ? ShopSpot.Search : Close.Contains(point) ? ShopSpot.Close : Buy.Contains(point) ? ShopSpot.Buy : Next.Contains(point) ? ShopSpot.Next
                : Undo.Contains(point) ? ShopSpot.Undo : Swap.Contains(point) ? ShopSpot.Swap : ShopSpot.Window;
        }

        private static Rect[] LayOut()
        {
            int most = 0;
            foreach (ItemDef item in ItemTable.All) most = Math.Max(most, (int)item.Id);
            var places = new Rect[most + 1];
            var rows = new int[Roles + 1];
            float bootsY = Top + 28f + 4f * (Cell + 6f) + 4f + 24f, partsY = bootsY + Line + 32f, wide = Middle / 4f;
            int boots = 0, parts = 0;
            foreach (ItemDef item in ItemTable.All)
            {
                if (item.Kind == ItemKind.Full)
                {
                    int column = (int)item.Role - 1;
                    places[(int)item.Id] = new Rect(MiddleX + column * Column, Top + 28f + rows[column]++ * (Cell + 6f), Column - 6f, Cell);
                }
                else if (item.Kind == ItemKind.Boots) places[(int)item.Id] = new Rect(MiddleX + boots++ % 4 * wide, bootsY, wide - 6f, Line - 4f);
                else
                {
                    places[(int)item.Id] = new Rect(MiddleX + parts % 4 * wide, partsY + parts / 4 * Line, wide - 6f, Line - 4f);
                    parts++;
                }
            }
            return places;
        }
    }
}
