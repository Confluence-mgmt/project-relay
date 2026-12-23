using UnityEngine;

namespace Relay.Game
{
    /// <summary>A sign for each hero, until there are portraits: a fist, a shield, and a target with an arrow. Only corners and lines, like all signs of ours.</summary>
    public static class HeroSign
    {
        /// <param name="where">The sign fills the largest square in the middle of it.</param>
        public static void Draw(HudPen pen, Rect where, string hero, Color ink, Color ground)
        {
            float side = Mathf.Min(where.width, where.height);
            var box = new Rect(where.center.x - side / 2f, where.center.y - side / 2f, side, side);
            switch (hero)
            {
                case "jinwoo":
                    for (int i = 0; i < 4; i++) Part(pen, box, 21 + i * 15, 24 + (i == 0 || i == 3 ? 3 : 0), 13, 34, ink, 6);
                    Part(pen, box, 21, 46, 58, 24, ink, 8);
                    Part(pen, box, 17, 44, 44, 15, ground, 7);
                    Part(pen, box, 14, 46, 43, 11, ink, 5);
                    Part(pen, box, 30, 73, 40, 7, ink, 2);
                    Part(pen, box, 30, 83, 40, 5, ink, 2);
                    break;
                case "braum":
                    Part(pen, box, 26, 8, 48, 84, ink, 12);
                    Part(pen, box, 31, 13, 38, 74, ground, 8);
                    Part(pen, box, 35, 17, 30, 66, ink, 5);
                    Part(pen, box, 48, 17, 4, 66, ground, 0);
                    Part(pen, box, 35, 48, 30, 4, ground, 0);
                    Part(pen, box, 38, 38, 24, 24, ground, 12);
                    Part(pen, box, 41, 41, 18, 18, ink, 9);
                    break;
                case "kite":
                    Part(pen, box, 34, 20, 60, 60, ink, 30);
                    Part(pen, box, 41, 27, 46, 46, ground, 23);
                    Part(pen, box, 48, 34, 32, 32, ink, 16);
                    Part(pen, box, 56, 42, 16, 16, ground, 8);
                    Part(pen, box, 6, 45, 60, 10, ground, 0);
                    Part(pen, box, 6, 48, 58, 4, ink, 1);
                    for (int i = 0; i < 3; i++) Part(pen, box, 8 + i * 6, 42, 3, 16, ink, 1);
                    break;
                default:
                    // Nobody knows who it is.
                    Part(pen, box, 34, 18, 32, 32, ink, 16);
                    Part(pen, box, 22, 54, 56, 34, ink, 14);
                    break;
            }
        }

        /// <summary>All in hundredths of the box.</summary>
        private static void Part(HudPen pen, Rect box, float x, float y, float wide, float high, Color color, float corner)
        {
            float one = box.width / 100f;
            pen.Round(new Rect(box.x + x * one, box.y + y * one, wide * one, high * one), color, corner * one / pen.Scale);
        }
    }
}
