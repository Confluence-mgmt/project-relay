using System;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// A small sign and a colour for each stat, drawn by ourselves from circles and lines. The signs of the items are put together from them until
    /// there are real pictures.
    /// </summary>
    public static class StatSign
    {
        public const int Side = 64;

        private static readonly Color[] Colors =
        {
            new Color(0.47f, 0.80f, 0.43f), // health
            new Color(0.89f, 0.75f, 0.45f), // armor
            new Color(0.45f, 0.75f, 0.92f), // magic resist
            new Color(0.95f, 0.55f, 0.32f), // attack damage
            new Color(0.71f, 0.53f, 0.95f), // ability power
            new Color(0.96f, 0.85f, 0.36f), // attack speed
            new Color(0.66f, 0.82f, 0.86f), // haste
            new Color(0.96f, 0.42f, 0.34f), // crit
            new Color(0.88f, 0.32f, 0.45f), // lifesteal
            new Color(0.80f, 0.62f, 0.60f), // lethality
            new Color(0.80f, 0.62f, 0.60f), // armor penetration
            new Color(0.62f, 0.56f, 0.90f), // magic penetration
            new Color(0.38f, 0.80f, 0.72f), // move speed
            new Color(0.78f, 0.74f, 0.66f), // tenacity
            new Color(0.62f, 0.90f, 0.62f), // healing power
        };

        private static readonly Texture2D[] Signs = new Texture2D[Colors.Length];

        public static Color ColorOf(StatKind stat) => Colors[(int)stat];

        /// <summary>White on nothing. Made when it is needed first, and kept.</summary>
        public static Texture2D Of(StatKind stat)
        {
            ref Texture2D sign = ref Signs[(int)stat];
            if (sign == null) sign = Make(stat);
            return sign;
        }

        private static Texture2D Make(StatKind stat)
        {
            var pixels = new Color[Side * Side];
            for (int i = 0; i < pixels.Length; i++)
            {
                // From -1 to 1, up is up.
                float x = (i % Side + 0.5f) / Side * 2f - 1f, y = (i / Side + 0.5f) / Side * 2f - 1f;
                pixels[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - Distance(stat, x, y) * Side / 2f));
            }
            var sign = new Texture2D(Side, Side);
            sign.SetPixels(pixels);
            sign.Apply();
            return sign;
        }

        /// <summary>How far a point is from the edge of the sign, less than 0 inside.</summary>
        public static float Distance(StatKind stat, float x, float y) => stat switch
        {
            StatKind.Health => Heart(x, y),
            StatKind.Armor => Shield(x, y),
            StatKind.MagicResist => Mathf.Max(Rhombus(x, y, 0.85f), -Rhombus(x, y, 0.42f)),
            // A sword, its point to the upper right.
            StatKind.AttackDamage => Mathf.Min(Mathf.Min(Line(x, y, -0.38f, -0.38f, 0.72f, 0.72f, 0.11f), Line(x, y, -0.52f, 0f, 0f, -0.52f, 0.09f)), Line(x, y, -0.72f, -0.72f, -0.4f, -0.4f, 0.09f)),
            StatKind.AbilityPower => Star(x, y),
            StatKind.AttackSpeed => Mathf.Min(Chevron(x + 0.42f, y), Mathf.Min(Chevron(x, y), Chevron(x - 0.42f, y))),
            StatKind.Haste => Glass(x, y),
            StatKind.CritChance => Mathf.Min(Mathf.Abs(Length(x, y) - 0.62f) - 0.09f, Mathf.Min(Length(x, y) - 0.2f, Mathf.Min(Cross(x, y, 0.62f, 0.9f), 9f))),
            StatKind.Lifesteal => Drop(x, y),
            StatKind.Lethality => Mathf.Min(Line(x, y, 0f, -0.8f, 0f, 0.35f, 0.09f), Tip(x, y - 0.35f)),
            StatKind.ArmorPenetration => Mathf.Max(Shield(x, y), 0.12f - Mathf.Abs(x * 0.8f - y * 0.6f)),
            StatKind.MagicPenetration => Mathf.Max(Rhombus(x, y, 0.85f), 0.12f - Mathf.Abs(x * 0.8f - y * 0.6f)),
            // A boot.
            StatKind.MoveSpeed => Mathf.Min(Box(x + 0.2f, y - 0.15f, 0.27f, 0.6f), Box(x - 0.1f, y + 0.5f, 0.57f, 0.25f)),
            StatKind.Tenacity => Mathf.Min(Mathf.Abs(Length(x + 0.32f, y) - 0.36f) - 0.1f, Mathf.Abs(Length(x - 0.32f, y) - 0.36f) - 0.1f),
            StatKind.HealPower => Mathf.Min(Box(x, y, 0.22f, 0.75f), Box(x, y, 0.75f, 0.22f)),
            _ => 1f,
        };

        private static float Length(float x, float y) => (float)Math.Sqrt(x * x + y * y);

        private static float Box(float x, float y, float wide, float high) => Mathf.Max(Mathf.Abs(x) - wide, Mathf.Abs(y) - high);

        private static float Rhombus(float x, float y, float size) => (Mathf.Abs(x) + Mathf.Abs(y) - size) * 0.7071f;

        private static float Line(float x, float y, float fromX, float fromY, float toX, float toY, float thick)
        {
            float wayX = toX - fromX, wayY = toY - fromY, part = Mathf.Clamp01(((x - fromX) * wayX + (y - fromY) * wayY) / (wayX * wayX + wayY * wayY));
            return Length(x - fromX - wayX * part, y - fromY - wayY * part) - thick;
        }

        private static float Heart(float x, float y)
        {
            x = Mathf.Abs(x);
            float round = Length(x - 0.36f, y - 0.25f) - 0.42f, point = Mathf.Max((x + (-0.8f - y) * 0.95f) * 0.72f, y - 0.2f);
            return Mathf.Min(round, point);
        }

        private static float Shield(float x, float y)
        {
            // Two big circles make the point below, a line cuts them off above.
            float side = Length(Mathf.Abs(x) + 0.55f, y - 0.35f) - 1.22f;
            return Mathf.Max(Mathf.Max(side, y - 0.72f), Mathf.Abs(x) - 0.66f);
        }

        private static float Star(float x, float y)
        {
            // Four points: what is left outside of four circles in the corners.
            float hollow = 0.8f - Length(Mathf.Abs(x) - 0.92f, Mathf.Abs(y) - 0.92f);
            return Mathf.Max(hollow, Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - 0.92f);
        }

        private static float Chevron(float x, float y) => Mathf.Min(Line(x, y, -0.25f, 0.55f, 0.18f, 0f, 0.1f), Line(x, y, 0.18f, 0f, -0.25f, -0.55f, 0.1f));

        private static float Glass(float x, float y)
        {
            float bulbs = Mathf.Max(Mathf.Abs(x) - 0.12f - Mathf.Abs(y) * 0.62f, Mathf.Abs(y) - 0.62f) * 0.85f;
            return Mathf.Min(bulbs, Box(x, Mathf.Abs(y) - 0.74f, 0.62f, 0.09f));
        }

        private static float Cross(float x, float y, float from, float to)
        {
            float along = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)), beside = Mathf.Min(Mathf.Abs(x), Mathf.Abs(y));
            return Mathf.Max(beside - 0.08f, Mathf.Max(from - along, along - to));
        }

        private static float Drop(float x, float y)
        {
            float round = Length(x, y + 0.25f) - 0.52f, point = Mathf.Max((Mathf.Abs(x) + (y - 0.85f) * 0.52f) * 0.88f, -0.02f - y);
            return Mathf.Min(round, point);
        }

        private static float Tip(float x, float y) => Mathf.Max((Mathf.Abs(x) * 1.5f + y - 0.5f) * 0.55f, -y);
    }
}
