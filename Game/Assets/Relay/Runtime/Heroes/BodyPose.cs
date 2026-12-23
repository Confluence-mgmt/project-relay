using System;
using System.Collections.Generic;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>How a body is held: the hips in metres from where the hero stands, and each bone's turn against the one it hangs on. Unity's axes.</summary>
    public sealed class BodyPose
    {
        public BodyPose(int bones) => Turns = new Quaternion[bones];

        public Vector3 Hips;
        public readonly Quaternion[] Turns;

        /// <summary>Goes this far toward the other pose, 0 to 1. With a list of bones only those go, and the hips go with the first bone.</summary>
        /// <param name="needed">The bones that anybody will ask for. Null: all of them. The others may hold anything.</param>
        public void Mix(BodyPose other, float share, bool[] only = null, bool[] needed = null)
        {
            if (share <= 0f) return;
            if (only == null || only[0]) Hips = Hips + (other.Hips - Hips) * share;
            for (int i = 0; i < Turns.Length; i++)
                if ((only == null || only[i]) && (needed == null || needed[i])) Turns[i] = Between(Turns[i], other.Turns[i], share);
        }

        /// <summary>From one turn toward another by the shorter way.</summary>
        public static Quaternion Between(in Quaternion a, in Quaternion b, float share)
        {
            float mine = 1f - share, other = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0f ? -share : share;
            float x = a.x * mine + b.x * other, y = a.y * mine + b.y * other, z = a.z * mine + b.z * other, w = a.w * mine + b.w * other;
            float scale = 1f / (float)Math.Sqrt(x * x + y * y + z * z + w * w);
            return new Quaternion(x * scale, y * scale, z * scale, w * scale);
        }
    }

    /// <summary>The same pose as places: where each bone is and how it is turned, seen from the hero.</summary>
    public sealed class BonePlaces
    {
        public BonePlaces(int bones)
        {
            Places = new Vector3[bones];
            Turns = new Quaternion[bones];
        }

        public readonly Vector3[] Places;
        public readonly Quaternion[] Turns;

        public void Read(HeroBody body, BodyPose pose, bool[] needed = null)
        {
            for (int i = 0; i < Turns.Length; i++)
            {
                if (needed != null && !needed[i]) continue;
                int parent = body.Parents[i];
                if (parent < 0)
                {
                    Places[i] = body.Joints[i];
                    Turns[i] = pose.Turns[i];
                    continue;
                }
                Turns[i] = Turns[parent] * pose.Turns[i];
                Places[i] = i == body.Pelvis ? pose.Hips : Places[parent] + Turns[parent] * (body.Joints[i] - body.Joints[parent]);
            }
        }

        /// <summary>The point of the fist, seen from the hero.</summary>
        public Vector3 Fist(HeroBody body, bool isRight)
        {
            int side = isRight ? 1 : 0, hand = body.Hands[side];
            return Places[hand] + Turns[hand] * body.Knuckles[side];
        }
    }

    /// <summary>One move: a pose for every sixtieth of a second.</summary>
    public sealed class HeroClip
    {
        private const float Whole = 32767f;
        private const int PerTick = 2;

        private readonly Vector3[] hips;
        private readonly short[] turns; // x, y, z and w of every bone, frame after frame
        private readonly int bones;

        internal HeroClip(string name, int ticks, int frames, bool isLoop, float speed, (float, bool)[] hits, ByteReader file, int bones)
        {
            Name = name;
            Ticks = ticks;
            IsLoop = isLoop;
            MetresPerTick = speed / 30f;
            Hits = hits;
            this.bones = bones;
            hips = file.Vectors(frames);
            turns = file.Shorts(frames * bones * 4);
        }

        public string Name { get; }
        public int Ticks { get; }
        public bool IsLoop { get; }

        /// <summary>How fast the ground passes under his feet in it. 0 when he stands.</summary>
        public float MetresPerTick { get; }

        /// <summary>The ticks on which a blow lands, and whether it is the right fist.</summary>
        public IReadOnlyList<(float Tick, bool IsRight)> Hits { get; }

        /// <summary>The pose at this tick. A loop goes on for ever, anything else stands still before its beginning and after its end.</summary>
        public void Read(double tick, BodyPose into, bool[] needed = null)
        {
            int last = hips.Length - 1;
            double frame = tick * PerTick;
            frame = IsLoop ? frame - Math.Floor(frame / last) * last : Math.Max(0, Math.Min(last, frame));
            int from = Math.Min((int)frame, last - 1);
            float share = (float)(frame - from);
            into.Hips = hips[from] + (hips[from + 1] - hips[from]) * share;
            int a = from * bones * 4, b = a + bones * 4;
            for (int i = 0; i < bones; i++, a += 4, b += 4)
            {
                if (needed != null && !needed[i]) continue;
                into.Turns[i] = BodyPose.Between(new Quaternion(turns[a] / Whole, turns[a + 1] / Whole, turns[a + 2] / Whole, turns[a + 3] / Whole),
                    new Quaternion(turns[b] / Whole, turns[b + 1] / Whole, turns[b + 2] / Whole, turns[b + 3] / Whole), share);
            }
        }
    }

    /// <summary>All moves of a hero, by name.</summary>
    public sealed class HeroMoves
    {
        private readonly Dictionary<string, HeroClip> clips = new Dictionary<string, HeroClip>();

        /// <param name="file">What Tools/unity/bake.py wrote.</param>
        /// <param name="body">The body they are for. Its bones must be the same in the same order.</param>
        public HeroMoves(byte[] file, HeroBody body)
        {
            var read = new ByteReader(file, "RMV1");
            int bones = read.Int(), count = read.Int();
            if (bones != body.Names.Length) throw new ArgumentException("The moves are for another body.");
            for (int i = 0; i < bones; i++)
                if (read.Text() != body.Names[i]) throw new ArgumentException($"The moves have another bone where the body has {body.Names[i]}.");
            for (int i = 0; i < count; i++)
            {
                string name = read.Text();
                int ticks = read.Int(), frames = read.Int();
                bool isLoop = read.Byte() != 0;
                float speed = read.Float();
                var hits = new (float, bool)[read.Byte()];
                for (int hit = 0; hit < hits.Length; hit++) hits[hit] = (read.Float(), read.Byte() != 0);
                clips.Add(name, new HeroClip(name, ticks, frames, isLoop, speed, hits, read, bones));
            }
            read.End();
        }

        public IReadOnlyCollection<HeroClip> All => clips.Values;

        public HeroClip Clip(string name) => clips.TryGetValue(name, out HeroClip clip) ? clip : throw new ArgumentException($"He has no move {name}.");
    }
}
