using System;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The dragon of one Dragon Kick at one moment: how its body lies. It always lies on the way that its head has flown. The numbers are those of
    /// Beast in Tools/animation/relay_anim/film.py and of Tools/effects/dragon.py.
    /// <para>It wakes with the kick and winds round him, which is only a picture. Out of the ground and along the aim it comes with the server's shot, and from
    /// three ticks later its head is where the match has the shot.</para>
    /// </summary>
    public sealed class DragonShape
    {
        public const int Slices = 64;

        /// <summary>From the nose to the neck of the grown one, in metres.</summary>
        public const float Head = 1.55f;

        // How many points of its way are worked out for each tick, and how many beyond the present, so that the way is smooth up to its end.
        private const int PerTick = 4, Beyond = 6, Reach = 6, MostTicks = 60;
        private const float Strike = 12f, CrackAhead = 0.9f, LongestWait = 6f, BurnsOut = 3f;

        // How much each neighbour counts: a bell over a little more than a tick.
        private static readonly float[] Bell = Bells();
        private static readonly Vector3 Sky = new Vector3(0f, 1f, 0f);

        private readonly Vector3[] raw = new Vector3[MostTicks * PerTick + Beyond + 2], way = new Vector3[MostTicks * PerTick + Beyond + 2];
        private readonly float[] far = new float[MostTicks * PerTick + Beyond + 2]; // how long the way is up to each point
        private readonly float length, size;
        private int count;

        /// <param name="length">Of the body that is made for it, in metres.</param>
        /// <param name="shotWide">What the rules let the shot hit, in metres. The dragon never promises more.</param>
        public DragonShape(float length, float shotWide = JinwooEffects.DragonWide)
        {
            this.length = length;
            size = shotWide / JinwooEffects.DragonWide;
        }

        /// <summary>For each slice of the body, from the neck to the end of the tail: its middle, and the ways to its right and up.</summary>
        public Vector4[] Middle { get; } = new Vector4[Slices];
        public Vector4[] Right { get; } = new Vector4[Slices];
        public Vector4[] Up { get; } = new Vector4[Slices];

        public Vector3 HeadPlace { get; private set; }
        public Vector3 HeadRight { get; private set; }
        public Vector3 HeadUp { get; private set; }

        /// <summary>1 is as it was made. Grown up it is as large as the shot of the rules wants it.</summary>
        public float Grown { get; private set; }

        /// <summary>1 while it lives, then it burns out.</summary>
        public float Strength { get; private set; }

        /// <summary>How much of it is drawn over a hero: little while it winds round him, more when it flies.</summary>
        public float Cover { get; private set; }

        /// <summary>Of the body, in metres.</summary>
        public float Length { get; private set; }

        public bool IsShown => Strength > 0f;

        /// <param name="move">What the table and the rules say about the kick.</param>
        /// <param name="actor">Who kicks. Null when he is out of sight.</param>
        /// <param name="kick">His move. Null when it is not known.</param>
        /// <param name="shot">Null as long as the server has not said that it is out.</param>
        /// <param name="now">The server's clock, for the shot.</param>
        public void Read(MoveClips move, HeroActor actor, Act kick, ShotShow shot, double now)
        {
            Strength = 0f;
            float q = kick == null ? Strike : (float)move.ToClip(actor.Time - kick.Start) * Strike / JinwooEffects.DragonFree;
            double age = shot == null ? -1 : now - shot.StartTick, flight = shot == null ? 0 : shot.EndTick - shot.StartTick;
            if (kick == null && shot == null || q < 0f) return;
            float left = 1f;
            if (shot != null) left = 1f - (float)Math.Max(0, age - flight) / JinwooEffects.DragonFade;
            else
            {
                // Cut short, or the server never lets it go: the coil burns out.
                double ends = Math.Min(kick.Cut, kick.Start + move.ToRule(JinwooEffects.DragonFree) + LongestWait);
                left = 1f - (float)Math.Max(0, actor.Time - ends) / BurnsOut;
            }
            if (left <= 0f) return;

            MapPoint aim = shot?.Facing ?? kick.Facing;
            Vector3 ahead = new Vector3(aim.X, 0f, aim.Y), right = new Vector3(aim.Y, 0f, -aim.X);
            count = 0;
            float free = (float)Math.Min(age, flight), coiled = Math.Min(q, Strike);
            if (kick != null)
            {
                int last = (int)(coiled * PerTick);
                for (int i = 0; i <= last; i++) Add(Coil(move, actor, kick, i / (float)PerTick, ahead, right, shot));
                if (last / (float)PerTick < coiled) Add(Coil(move, actor, kick, coiled, ahead, right, shot));
            }
            if (shot != null && free >= 0f)
            {
                int last = (int)(free * PerTick);
                for (int i = 0; i <= last; i++) Add(Out(shot, i / (float)PerTick, ahead));
                if (last / (float)PerTick < free) Add(Out(shot, free, ahead));
            }
            if (count == 0) return;
            int present = count - 1;
            for (int i = 1; i <= Beyond; i++)
            {
                float more = i / (float)PerTick;
                if (shot != null && free >= 0f) Add(Out(shot, free + more, ahead));
                else Add(Coil(move, actor, kick, Math.Min(Strike, coiled + more), ahead, right, shot));
            }
            Smooth(present + 1);

            Grown = size * (kick == null ? 1f : 0.35f + 0.65f * Ease(1.5f, 11f, q));
            Strength = left;
            Cover = JinwooEffects.DragonCover * (shot == null ? 1f / 3f : 1f / 3f + 2f / 3f * Ease(0f, 3f, (float)age)) * left;
            Lay((float)(now % 100_000));
        }

        // Round him, up with him, and on the last ticks down into the ground under his heel.
        private static Vector3 Coil(MoveClips move, HeroActor actor, Act kick, float q, Vector3 ahead, Vector3 right, ShotShow shot)
        {
            MapPoint his = actor.At(kick.Start + move.ToRule(q * JinwooEffects.DragonFree / Strike)).Place;
            Vector3 he = new Vector3(his.X, 0f, his.Y);
            float turn = 2f * (float)Math.PI * q / 8f + 0.75f * (float)Math.PI, wide = JinwooEffects.DragonCoil + 0.05f - 0.15f * Ease(5f, 9f, q);
            Vector3 coil = he + Sky * (0.35f + 2.3f * Ease(1f, 7.5f, q)) + (ahead * Mathf.Cos(turn) + right * Mathf.Sin(turn)) * wide;
            Vector3 crack = (shot == null ? he : new Vector3(shot.Origin.X, 0f, shot.Origin.Y)) + ahead * CrackAhead;
            Vector3 down = crack + Sky * (1.7f - 2.6f * Ease(8.8f, 11.5f, q) + 0.6f * Ease(11.5f, 12f, q));
            return coil + (down - coil) * Ease(7.6f, 10.2f, q);
        }

        // Out of the broken ground and onto the place of the shot.
        private static Vector3 Out(ShotShow shot, float ticks, Vector3 ahead)
        {
            Vector3 origin = new Vector3(shot.Origin.X, 0f, shot.Origin.Y), crack = origin + ahead * CrackAhead;
            MapPoint real = shot.PositionAt(shot.StartTick + ticks);
            Vector3 flies = new Vector3(real.X, 0f, real.Y) + ahead * JinwooEffects.DragonAhead;
            float high = -0.3f + 2f * Mathf.Sin(Math.Min(1f, ticks / 2.6f) * (float)Math.PI / 2f) - (1.7f - JinwooEffects.DragonHeight) * Ease(2f, 5f, ticks);
            return crack + (flies - crack) * Ease(0f, 3f, ticks) + Sky * high;
        }

        private void Add(Vector3 point)
        {
            if (count < raw.Length) raw[count++] = point;
        }

        private void Smooth(int known)
        {
            for (int i = 0; i < known; i++)
            {
                Vector3 sum = default;
                for (int by = -Reach; by <= Reach; by++) sum = sum + raw[Math.Max(0, Math.Min(count - 1, i + by))] * Bell[by + Reach];
                way[i] = sum;
                far[i] = i == 0 ? 0f : far[i - 1] + (way[i] - way[i - 1]).magnitude;
            }
            count = known;
        }

        private void Lay(float time)
        {
            float neck = far[count - 1] - Head * Grown;
            Length = Math.Max(0.05f, Math.Min(length * Grown, neck));
            int near = count - 1;
            for (int i = 0; i < Slices; i++)
            {
                float back = Length * i / (Slices - 1);
                Frame(neck - back, ref near, out Vector3 middle, out _, out Vector3 right, out Vector3 up);
                // A snake's wave that runs down the body and grows toward the tail.
                float wave = back * 1.75f - time * 0.42f, much = Math.Min(1f, back / 1.2f);
                middle = middle - right * (0.30f * much * Mathf.Sin(wave)) + up * (0.10f * much * Mathf.Cos(wave * 0.8f));
                Middle[i] = Four(middle);
                Right[i] = Four(right);
                Up[i] = Four(up);
            }
            near = count - 1;
            Frame(neck + 0.75f * Grown, ref near, out _, out Vector3 ahead, out Vector3 side, out Vector3 top);
            float nod = 0.10f * Mathf.Sin(time * 0.5f);
            HeadPlace = On(neck + 0.42f * Grown, ref near);
            HeadRight = side;
            HeadUp = top * Mathf.Cos(nod) - ahead * Mathf.Sin(nod);
        }

        // In a coil its back leans outward, as an animal's does.
        private void Frame(float at, ref int near, out Vector3 middle, out Vector3 ahead, out Vector3 right, out Vector3 up)
        {
            middle = On(at, ref near);
            ahead = Unit(On(at + 0.12f, ref near) - On(at - 0.12f, ref near), new Vector3(0f, 0f, 1f));
            Vector3 bend = On(at + 0.35f, ref near) + On(at - 0.35f, ref near) - middle * 2f;
            right = Unit(Vector3.Cross(Sky - bend * 1.6f, ahead), new Vector3(1f, 0f, 0f));
            up = Vector3.Cross(ahead, right);
        }

        /// <summary>So many metres along its way. The search goes on where the last one ended.</summary>
        private Vector3 On(float at, ref int near)
        {
            if (at <= 0f || count < 2) return way[0];
            if (at >= far[count - 1]) return way[count - 1];
            near = Math.Max(1, Math.Min(count - 1, near));
            while (near > 1 && far[near - 1] > at) near--;
            while (near < count - 1 && far[near] < at) near++;
            float gap = far[near] - far[near - 1];
            return way[near - 1] + (way[near] - way[near - 1]) * (gap < 1e-6f ? 1f : (at - far[near - 1]) / gap);
        }

        private static float Ease(float from, float to, float x)
        {
            x = Mathf.Clamp01((x - from) / (to - from));
            return x * x * (3f - 2f * x);
        }

        private static Vector3 Unit(Vector3 a, Vector3 otherwise)
        {
            float much = a.magnitude;
            return much > 1e-5f ? a * (1f / much) : otherwise;
        }

        private static Vector4 Four(Vector3 a) => new Vector4(a.x, a.y, a.z, 0f);

        private static float[] Bells()
        {
            var bell = new float[Reach * 2 + 1];
            float sum = 0f;
            for (int i = 0; i < bell.Length; i++) sum += bell[i] = (float)Math.Exp(-0.5 * Math.Pow((i - Reach) / 2.5, 2));
            for (int i = 0; i < bell.Length; i++) bell[i] /= sum;
            return bell;
        }
    }
}
