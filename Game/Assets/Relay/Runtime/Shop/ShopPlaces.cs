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
    /// <para>Left: what is recommended, what he has, and the one key. Middle: all items by role, boots and parts. Then the one he looks at, and himself before
    /// and after: on the right, or below when the picture is as narrow as half a screen.</para>
    /// </summary>
    public sealed class ShopPlaces
    {
        public const int Roles = 6, Steps = 6, MostPieces = 12;

        private const int PartsInARow = 5;

        private const float Edge = Look.Room, Left = 272f, MiddleX = Left + 2f * Edge, FromTop = 56f;

        private static readonly ShopPlaces Beside = new ShopPlaces(isNarrow: false), Below = new ShopPlaces(isNarrow: true);

        private readonly Rect[] items; // by the number of the item
        private readonly float top, column, goalsY, goalStep, goalTall, slotsY, chipsX, chipStep, piecesX;

        public readonly float Width, Height;

        public readonly Rect Title, Search, Gold, Close, Where, Spec, SpecNote, Swap, Mine, Undo, Next, Boots, Parts, Details, Buy, Sheet;

        /// <summary>Of the text about an item, and where it begins in the place for the details. Without a top it follows the stats.</summary>
        public readonly float TextWidth, TextX;
        public readonly float? TextTop;

        /// <summary>How many lines the sheet has, and how far its columns are apart.</summary>
        public readonly int SheetRows;
        public readonly float SheetColumn;

        private ShopPlaces(bool isNarrow)
        {
            float right = isNarrow ? 0f : 360f, cell, gap, line;
            Width = isNarrow ? 1168f : 1524f;
            Height = isNarrow ? 1066f : 796f;
            float middle = Width - MiddleX - Edge - (isNarrow ? 0f : right + Edge), rightX = Width - right - Edge;
            column = middle / Roles;
            (top, cell, gap, line) = isNarrow ? (72f, 88f, 5f, 44f) : (76f, 92f, 6f, 46f);

            Title = new Rect(Edge, 12f, 120f, 48f);
            Search = new Rect(MiddleX, 18f, isNarrow ? 204f : 236f, 38f);
            (chipsX, chipStep) = isNarrow ? (Search.xMax + 10f, 42f) : (Search.xMax + 12f, 44f);
            Close = new Rect(Width - Edge - 38f, 18f, 38f, 38f);
            Gold = isNarrow ? new Rect(992f, 16f, 118f, 42f) : new Rect(rightX, 16f, 200f, 42f);
            Where = isNarrow ? new Rect(130f, 16f, 158f, 42f) : new Rect(rightX + 118f, 16f, 196f, 42f);

            Spec = new Rect(Edge, top, Left, 30f);
            SpecNote = new Rect(Edge, top + 28f, Left, 20f);
            (goalsY, goalStep, goalTall) = isNarrow ? (top + 52f, 54f, 50f) : (top + 54f, 62f, 56f);
            Swap = isNarrow ? new Rect(Edge, 450f, Left, 58f) : new Rect(Edge, 510f, Left, 58f);
            Mine = new Rect(Edge, isNarrow ? 514f : 580f, Left, 20f);
            slotsY = Mine.yMax + 2f;
            Undo = isNarrow ? new Rect(Edge, 584f, Left, 32f) : new Rect(Edge, 654f, Left, 34f);
            Next = isNarrow ? new Rect(Edge, 624f, Left, 70f) : new Rect(Edge, 700f, Left, 80f);

            float gridY = top + 28f, bootsY = gridY + 4f * (cell + gap) + 4f;
            Boots = new Rect(MiddleX, bootsY, 300f, 22f);
            Parts = new Rect(MiddleX, Boots.yMax + line + (isNarrow ? 0f : 10f), 300f, 22f);
            items = LayOut(middle, gridY, cell, gap, line, partLine: isNarrow ? 35f : 44f);

            if (isNarrow)
            {
                Details = new Rect(Edge, 706f, Width - 2f * Edge, 200f);
                Sheet = new Rect(Edge, 914f, Width - 2f * Edge, 140f);
                (TextX, TextWidth, TextTop, piecesX) = (352f, 392f, 14f, Details.x + 760f);
                Buy = new Rect(piecesX, Details.yMax - 60f, Details.width - 772f, 48f);
                (SheetRows, SheetColumn) = (4, 283f);
            }
            else
            {
                Details = new Rect(rightX, top, right, 446f);
                Sheet = new Rect(rightX, 534f, right, 246f);
                (TextX, TextWidth, TextTop, piecesX) = (12f, right - 24f, null, Details.x + 12f);
                Buy = new Rect(piecesX, 458f, right - 24f, 52f);
                (SheetRows, SheetColumn) = (8, 174f);
            }
        }

        /// <summary>The one in which the letters are larger.</summary>
        public static ShopPlaces For(Camera view) => Below.UnitOf(view) > Beside.UnitOf(view) ? Below : Beside;

        /// <summary>As large as the picture allows. What the player needs in a fight, below in the middle, stays free.</summary>
        public float UnitOf(Camera view)
        {
            Rect area = view.pixelRect;
            float scale = HudPen.ScaleOf(view);
            return Mathf.Min(Mathf.Max(1f, scale), Mathf.Min(area.width / (Width + 2f * Look.Gap), (area.height - FightConsole.Height * scale) / (Height + Look.Gap)));
        }

        /// <summary>The window in the picture.</summary>
        public Rect Of(Camera view)
        {
            Rect area = HudPen.Area(view);
            float unit = UnitOf(view), free = area.height - FightConsole.Height * HudPen.ScaleOf(view) - Height * unit;
            return new Rect(area.center.x - Width / 2f * unit, area.y + Mathf.Min(FromTop * unit, free / 2f), Width * unit, Height * unit);
        }

        public Rect Item(ItemId item) => items[(int)item];

        public Rect Role(int which) => new Rect(MiddleX + which * column, top, column - 6f, 24f);

        public Rect Goal(int step) => new Rect(Edge, goalsY + step * goalStep, Left, goalTall);

        public Rect Slot(int slot) => new Rect(Edge + slot * 44f + (slot == ItemTable.BootsSlot ? 0f : 4f), slotsY, 40f, 40f);

        public Rect Chip(int chip) => new Rect(chipsX + chip * chipStep, 18f, 38f, 38f);

        /// <summary>A small sign: a part of the item, or what it goes into.</summary>
        public Rect Piece(int piece, int count) => new Rect(piecesX + piece % 8 * 42f, PiecesTop(count) + piece / 8 * 42f, 38f, 38f);

        /// <summary>The line above them.</summary>
        public Rect PieceTitle(int count) => new Rect(piecesX, PiecesTop(count) - 24f, 300f, 20f);

        private float PiecesTop(int count) => Buy.y - 12f - (count > 8 ? 80f : 38f);

        /// <summary>What lies under this point.</summary>
        /// <param name="which">The number of the item, step, slot, chip or piece.</param>
        /// <param name="pieces">How many there are now.</param>
        public ShopSpot At(Vector2 point, int pieces, out int which)
        {
            which = 0;
            if (!new Rect(0f, 0f, Width, Height).Contains(point)) return ShopSpot.None;
            for (which = 0; which < items.Length; which++) if (items[which].Contains(point)) return ShopSpot.Item;
            for (which = 0; which < Steps; which++) if (Goal(which).Contains(point)) return ShopSpot.Goal;
            for (which = 0; which < ItemTable.SlotCount; which++) if (Slot(which).Contains(point)) return ShopSpot.Slot;
            for (which = 0; which < ShopText.Chips.Length; which++) if (Chip(which).Contains(point)) return ShopSpot.Chip;
            for (which = 0; which < pieces; which++) if (Piece(which, pieces).Contains(point)) return ShopSpot.Piece;
            which = 0;
            return Search.Contains(point) ? ShopSpot.Search : Close.Contains(point) ? ShopSpot.Close : Buy.Contains(point) ? ShopSpot.Buy : Next.Contains(point) ? ShopSpot.Next
                : Undo.Contains(point) ? ShopSpot.Undo : Swap.Contains(point) ? ShopSpot.Swap : ShopSpot.Window;
        }

        private Rect[] LayOut(float middle, float gridY, float cell, float gap, float line, float partLine)
        {
            float quarter = middle / 4f, fifth = middle / PartsInARow;
            int most = 0, boots = 0, parts = 0;
            foreach (ItemDef item in ItemTable.All) most = Math.Max(most, (int)item.Id);
            var places = new Rect[most + 1];
            var rows = new int[Roles + 1];
            foreach (ItemDef item in ItemTable.All)
            {
                ref Rect place = ref places[(int)item.Id];
                if (item.Kind == ItemKind.Full)
                {
                    int role = (int)item.Role - 1;
                    place = new Rect(MiddleX + role * column, gridY + rows[role]++ * (cell + gap), column - 6f, cell);
                }
                else if (item.Kind == ItemKind.Boots) place = new Rect(MiddleX + boots++ % 4 * quarter, Boots.yMax + 2f, quarter - 6f, line - 4f);
                else
                {
                    place = new Rect(MiddleX + parts % PartsInARow * fifth, Parts.yMax + parts / PartsInARow * partLine, fifth - 6f, partLine - 4f);
                    parts++;
                }
            }
            return places;
        }
    }
}
