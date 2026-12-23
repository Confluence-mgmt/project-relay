using UnityEngine;

namespace Relay.Game
{
    /// <summary>A rectangle in a picture, from 0 to 1, from the left and from the bottom.</summary>
    public readonly struct Rect4
    {
        public readonly float Left, Bottom, Right, Top;

        public Rect4(float left, float bottom, float right, float top)
        {
            Left = left;
            Bottom = bottom;
            Right = right;
            Top = top;
        }
    }

    /// <summary>How a picture lies in the world. The words are those of Tools/effects/jinwoo.toml.</summary>
    public enum Plane
    {
        Ground,
        Flat,
        Aim,
        Cam,
        Up,
        Sparks,
    }

    /// <summary>What flies off a hit.</summary>
    public readonly struct SparkRule
    {
        public readonly int Count;
        public readonly float SpeedFrom, SpeedTo, Spread, LifeFrom, LifeTo, Long, Wide;

        public SparkRule(int count, float speedFrom, float speedTo, float spread, float lifeFrom, float lifeTo, float @long, float wide)
        {
            Count = count;
            SpeedFrom = speedFrom;
            SpeedTo = speedTo;
            Spread = spread;
            LifeFrom = lifeFrom;
            LifeTo = lifeTo;
            Long = @long;
            Wide = wide;
        }
    }

    /// <summary>One line of the timing table: which picture, on which tick, where, how large and for how long.</summary>
    public sealed class EffectRow
    {
        public readonly float At, Life, Width, Height, Grow0, Grow1, Fade0, Fade1, Rise, Beyond, Fps, Again;
        public readonly JinwooEffects.Sheet Sheet;
        public readonly Plane Plane;
        public readonly bool FromLeft, Bridge, Follow, Span, Flip, Held, Under;
        public readonly SparkRule Sparks;

        /// <summary>To his right, up and forward, in metres. Null: the usual one of its kind.</summary>
        public readonly Vector3? Place;

        public EffectRow(float at, JinwooEffects.Sheet sheet, float life, Plane plane, float width = 0f, float height = 0f, Vector3? place = null, float grow0 = 1f, float grow1 = 1f,
            float fade0 = 1f, float fade1 = 1f, float rise = 0f, float beyond = 0f, float fps = 0f, float again = 1f, bool fromLeft = false, bool bridge = false, bool follow = false, bool span = false, bool flip = false,
            bool held = false, bool under = false, SparkRule sparks = default)
        {
            At = at;
            Sheet = sheet;
            Life = life;
            Plane = plane;
            Width = width;
            Height = height;
            Place = place;
            Grow0 = grow0;
            Grow1 = grow1;
            Fade0 = fade0;
            Fade1 = fade1;
            Rise = rise;
            Beyond = beyond;
            Fps = fps;
            Again = again;
            FromLeft = fromLeft;
            Bridge = bridge;
            Follow = follow;
            Span = span;
            Flip = flip;
            Held = held;
            Under = under;
            Sparks = sparks;
        }
    }
}
