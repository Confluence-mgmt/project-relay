using UnityEngine;

namespace Relay.Game
{
    /// <summary>The parts that every window of the interface is built from. Places are in pixels, as <see cref="HudPen.Place"/> gives them.</summary>
    public static class Panels
    {
        /// <summary>Darkens the game behind a window that wants all the attention.</summary>
        public static void DrawVeil(this HudPen pen, Rect area) => pen.Fill(area, Look.Veil);

        /// <summary>A window or a part of one.</summary>
        public static void DrawPlate(this HudPen pen, Rect where, Color ground) => pen.Round(where, ground, Look.Corner);

        /// <summary>An empty place for something: an item, a point in a skill tree.</summary>
        public static void DrawHollow(this HudPen pen, Rect where)
        {
            pen.Round(where, Look.Hollow, Look.Corner);
            pen.Round(where, Look.Lit, Look.Corner, Look.Line / 2f);
        }

        /// <summary>The one thing to press.</summary>
        public static void DrawButton(this HudPen pen, Rect where, string what, bool isPointedAt)
        {
            pen.Round(where, isPointedAt ? Look.Parchment : Look.Brass, Look.Corner);
            pen.Put(where, what, Look.Name, Look.Hollow);
        }
    }
}
