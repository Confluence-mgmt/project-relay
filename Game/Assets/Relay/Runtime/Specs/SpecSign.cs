using System;
using System.Collections.Generic;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>The idea of a spec or an upgrade in one sign of our own, put together from circles and lines, until there are painted ones.</summary>
    public static class SpecSign
    {
        public const int Side = 96;

        private const int UpgradesFrom = 100;
        private static readonly Dictionary<int, Texture2D> Signs = new Dictionary<int, Texture2D>();

        /// <summary>White on nothing. Of the upgrade if there is one, else of the spec. Made when it is needed first, and kept.</summary>
        public static Texture2D Of(HeroSpec what)
        {
            int key = what.Upgrade != UpgradeId.None ? UpgradesFrom + (int)what.Upgrade : (int)what.Spec;
            return Signs.TryGetValue(key, out Texture2D sign) && sign != null ? sign : Signs[key] = Make(what);
        }

        /// <summary>Of the spec, also when he has an upgrade by now.</summary>
        public static Texture2D OfSpec(HeroSpec what) => Signs.TryGetValue((int)what.Spec, out Texture2D sign) && sign != null ? sign : Of(new HeroSpec(what.Spec));

        private static Texture2D Make(HeroSpec what)
        {
            var pixels = new Color[Side * Side];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - Distance(what, (i % Side + 0.5f) / Side * 2f - 1f, (i / Side + 0.5f) / Side * 2f - 1f) * Side / 2f));
            var sign = new Texture2D(Side, Side) { name = $"Spec {what}" };
            sign.SetPixels(pixels);
            sign.Apply();
            return sign;
        }

        /// <summary>How far a point is from the edge of the sign, less than 0 inside. Both go from -1 to 1, and up is up.</summary>
        public static float Distance(HeroSpec what, float x, float y) => what.Upgrade != UpgradeId.None ? Distance(what.Upgrade, x, y) : Distance(what.Spec, x, y);

        private static float Distance(SpecId spec, float x, float y) => spec switch
        {
            // A breastplate of three layers.
            SpecId.IronBody => Mathf.Max(Shield(x, y, 1f), 0.055f - Mathf.Min(Mathf.Abs(y - 0.32f), Mathf.Abs(y + 0.12f))),
            // Four jabs, and then the one that counts.
            SpecId.KillingBlow => Mathf.Min(Burst(x - 0.26f, y - 0.2f, 0.72f), Mathf.Min(Mathf.Min(Dot(x, y, -0.84f, -0.02f, 0.11f), Dot(x, y, -0.68f, -0.42f, 0.12f)), Mathf.Min(Dot(x, y, -0.36f, -0.72f, 0.13f), Dot(x, y, 0.08f, -0.82f, 0.14f)))),
            // A sword, and two steps up beside it.
            SpecId.Warrior => Mathf.Min(Sword(x + 0.25f, y), Mathf.Min(Up(x - 0.58f, y - 0.3f), Up(x - 0.58f, y + 0.2f))),
            // A shield that shouts to both sides.
            SpecId.Vanguard => Mathf.Min(Shield(x, y, 0.62f), Mathf.Min(Waves(Mathf.Abs(x), y, 0.68f), Waves(Mathf.Abs(x), y, 0.92f))),
            // Three heads, as masks.
            SpecId.Hunter => Mathf.Min(Mask(x, y - 0.45f), Mathf.Min(Mask(x + 0.5f, y + 0.4f), Mask(x - 0.5f, y + 0.4f))),
            SpecId.Longbow => Mathf.Min(Bow(x, y), Arrow(x, y, -0.62f, 0f, 0.95f, 0f, 0.05f)),
            _ => 1f,
        };

        private static float Distance(UpgradeId upgrade, float x, float y) => upgrade switch
        {
            UpgradeId.Mountain => Mathf.Max(Mathf.Min(Peak(x + 0.2f, y, 0.62f), Peak(x - 0.42f, y, 0.12f)), -0.62f - y),
            // A hit comes and becomes a shield.
            UpgradeId.Reversal => Mathf.Min(Shield(x - 0.38f, y, 0.62f), Arrow(x, y, -0.92f, 0f, -0.2f, 0f, 0.08f)),
            // It goes as far as the end.
            UpgradeId.NoEscape => Mathf.Min(Arrow(x, y, -0.88f, 0f, 0.62f, 0f, 0.1f), Line(x, y, 0.8f, -0.6f, 0.8f, 0.6f, 0.08f)),
            UpgradeId.Next => Mathf.Min(Right(x + 0.45f, y), Mathf.Min(Right(x, y), Right(x - 0.45f, y))),
            UpgradeId.Shieldsplitter => Mathf.Min(Mathf.Max(Shield(x, y, 0.95f), 0.2f - Mathf.Abs(x * 0.8f - y * 0.6f)), Line(x, y, -0.55f, -0.73f, 0.55f, 0.73f, 0.06f)),
            // Around and around.
            UpgradeId.Relentless => Mathf.Min(Mathf.Max(Ring(x, y, 0.62f, 0.1f), Mathf.Min(x, y)), Triangle(x - 0.12f, y - 0.62f, 0.3f)),
            UpgradeId.WarCry => Mathf.Min(Dot(x, y, -0.7f, 0f, 0.2f), Mathf.Min(Waves(x + 0.7f, y, 0.5f), Mathf.Min(Waves(x + 0.7f, y, 0.9f), Waves(x + 0.7f, y, 1.3f)))),
            UpgradeId.Unbreakable => Mathf.Min(Ring(x, y, 0.84f, 0.07f), Shield(x, y + 0.02f, 0.62f)),
            UpgradeId.TwinArrow => Mathf.Min(Arrow(x, y, -0.85f, 0.32f, 0.88f, 0.32f, 0.07f), Arrow(x, y, -0.85f, -0.32f, 0.55f, -0.32f, 0.07f)),
            UpgradeId.BloodTrail => Mathf.Min(Drop(x + 0.68f, y + 0.5f, 0.5f), Mathf.Min(Drop(x + 0.12f, y + 0.12f, 0.7f), Drop(x - 0.5f, y - 0.22f, 0.95f))),
            // Down to the ground.
            UpgradeId.Nail => Mathf.Min(Arrow(x, y, 0f, 0.9f, 0f, -0.55f, 0.09f), Line(x, y, -0.6f, -0.72f, 0.6f, -0.72f, 0.07f)),
            UpgradeId.EagleEye => Mathf.Min(Mathf.Max(Lens(x, y, 0f), -Lens(x, y, 0.13f)), Length(x, y) - 0.24f),
            _ => 1f,
        };

        private static float Length(float x, float y) => (float)Math.Sqrt(x * x + y * y);
        private static float Dot(float x, float y, float atX, float atY, float size) => Length(x - atX, y - atY) - size;
        private static float Ring(float x, float y, float size, float thick) => Mathf.Abs(Length(x, y) - size) - thick;

        private static float Line(float x, float y, float fromX, float fromY, float toX, float toY, float thick)
        {
            float wayX = toX - fromX, wayY = toY - fromY, part = Mathf.Clamp01(((x - fromX) * wayX + (y - fromY) * wayY) / (wayX * wayX + wayY * wayY));
            return Length(x - fromX - wayX * part, y - fromY - wayY * part) - thick;
        }

        private static float Arrow(float x, float y, float fromX, float fromY, float toX, float toY, float thick)
        {
            float length = Length(toX - fromX, toY - fromY), wayX = (toX - fromX) / length, wayY = (toY - fromY) / length;
            float along = (x - toX) * wayX + (y - toY) * wayY, beside = Mathf.Abs((x - toX) * wayY - (y - toY) * wayX);
            float point = Mathf.Max((along + beside * 1.3f) * 0.61f, -0.34f - along);
            return Mathf.Min(Line(x, y, fromX, fromY, toX - 0.25f * wayX, toY - 0.25f * wayY, thick), point);
        }

        private static float Shield(float x, float y, float size)
        {
            // Two big circles make the point below, a line cuts them off above.
            (x, y) = (x / size, y / size);
            float side = Length(Mathf.Abs(x) + 0.55f, y - 0.35f) - 1.28f;
            return Mathf.Max(Mathf.Max(side, y - 0.76f), Mathf.Abs(x) - 0.7f) * size;
        }

        // A star of eight points, the straight ones longer.
        private static float Burst(float x, float y, float size) =>
            Mathf.Min(Mathf.Min(Spike(x, y, size), Spike((x + y) * 0.7071f, (x - y) * 0.7071f, size * 0.75f)), Length(x, y) - size * 0.4f);

        private static float Spike(float x, float y, float size)
        {
            (x, y) = (Mathf.Abs(x), Mathf.Abs(y));
            return (Mathf.Min(x + y * 3.5f, y + x * 3.5f) - size) * 0.275f;
        }

        private static float Sword(float x, float y) => Mathf.Min(Mathf.Min(
            Mathf.Max(Mathf.Max(Mathf.Abs(x) - 0.13f, (Mathf.Abs(x) * 1.6f + y - 0.95f) * 0.53f), -0.4f - y), Line(x, y, -0.34f, -0.4f, 0.34f, -0.4f, 0.075f)), Line(x, y, 0f, -0.4f, 0f, -0.82f, 0.075f));

        private static float Up(float x, float y) => Mathf.Min(Line(x, y, -0.26f, -0.16f, 0f, 0.12f, 0.08f), Line(x, y, 0f, 0.12f, 0.26f, -0.16f, 0.08f));
        private static float Right(float x, float y) => Mathf.Min(Line(x, y, -0.2f, 0.6f, 0.2f, 0f, 0.11f), Line(x, y, 0.2f, 0f, -0.2f, -0.6f, 0.11f));

        // A piece of a circle, open to the right.
        private static float Waves(float x, float y, float size) => Mathf.Max(Ring(x, y, size, 0.055f), Mathf.Abs(y) - x * 0.75f);

        private static float Mask(float x, float y)
        {
            float face = Mathf.Max(Length(x, y) - 0.42f, Length(x, y - 0.4f) - 0.74f), eyes = Length(Mathf.Abs(x) - 0.16f, y - 0.04f) - 0.095f;
            return Mathf.Max(face, -eyes);
        }

        // Tall, its string drawn back to the left.
        private static float Bow(float x, float y)
        {
            float wood = Mathf.Max(Ring(x + 0.62f, y, 1.05f, 0.075f), 0.02f - x), cord = Mathf.Min(Line(x, y, 0.06f, 0.8f, -0.55f, 0f, 0.03f), Line(x, y, 0.06f, -0.8f, -0.55f, 0f, 0.03f));
            return Mathf.Min(wood, cord);
        }

        private static float Peak(float x, float y, float top) => (Mathf.Abs(x) * 1.6f + y - top) * 0.53f;
        private static float Triangle(float x, float y, float size) => Mathf.Max((Mathf.Abs(y) * 1.3f + x - size) * 0.61f, -size * 0.7f - x);

        private static float Drop(float x, float y, float size)
        {
            (x, y) = (x / size, y / size);
            float round = Length(x, y + 0.25f) - 0.42f, point = Mathf.Max((Mathf.Abs(x) + (y - 0.7f) * 0.5f) * 0.894f, -0.06f - y);
            return Mathf.Min(round, point) * size;
        }

        private static float Lens(float x, float y, float inside) => Mathf.Max(Length(x, y - 0.62f), Length(x, y + 0.62f)) - 1.1f + inside;
    }
}
