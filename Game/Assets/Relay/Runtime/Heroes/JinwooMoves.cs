using System;
using System.Collections.Generic;

namespace Relay.Game
{
    /// <summary>A move of the table with its clips found.</summary>
    public sealed class MoveClips
    {
        internal MoveClips(MoveDef def, HeroMoves all, HeroBody body)
        {
            Def = def;
            Far = Array.ConvertAll(def.Clips, all.Clip);
            Ways = All(def.Ways);
            Walk = All(def.Walk);
            Hold = One(def.Hold);
            Shake = One(def.Shake);
            Lower = One(def.Lower);
            FeetBones = Array.ConvertAll(def.Feet, foot => body.Bone(foot.Bone));
            ToFeet = Array.ConvertAll(FeetBones, body.To);
            if (Ways != null && Ways.Length != Eighths || Walk != null && Walk.Length != 1 && Walk.Length != Eighths) throw new ArgumentException($"{def.Clips[0]}: there are eight ways to walk.");
            if (Hold != null && !Hold.IsLoop) throw new ArgumentException($"{def.Hold} is held, so it must be a loop.");

            HeroClip[] All(string[] names) => names == null ? null : Array.ConvertAll(names, all.Clip);
            HeroClip One(string name) => name == null ? null : all.Clip(name);
        }

        internal const int Eighths = 8;

        public MoveDef Def { get; }

        /// <summary>One, or one for each distance that he walks in it, beginning with none.</summary>
        public HeroClip[] Far { get; }

        /// <summary>While he walks, by eighths of a turn to his left. Null if there are none, as for the next ones.</summary>
        public HeroClip[] Ways { get; }

        /// <summary>One for all directions, or eight.</summary>
        public HeroClip[] Walk { get; }

        public HeroClip Hold { get; }
        public HeroClip Shake { get; }
        public HeroClip Lower { get; }
        public int[] FeetBones { get; }

        /// <summary>For each of them the bones that lead to it.</summary>
        public bool[][] ToFeet { get; }

        public int Ticks => Far[0].Ticks;
        public IReadOnlyList<(float Tick, bool IsRight)> Hits => Far[0].Hits;

        /// <summary>Whether this blow is the last of several, which hits harder.</summary>
        public bool IsLast(int blow) => Hits.Count > 1 && blow == Hits.Count - 1;
    }

    /// <summary>All that he can do, from the table and the clips. Nothing here knows a name or a tick of a clip.</summary>
    public sealed class JinwooMoves
    {
        private readonly MoveClips[] moves;

        /// <param name="table">By <see cref="Move"/>. Null: <see cref="JinwooEffects.Moves"/>.</param>
        public JinwooMoves(HeroMoves all, HeroBody body, MoveDef[] table = null)
        {
            moves = Array.ConvertAll(table ?? JinwooEffects.Moves, def => new MoveClips(def, all, body));
            if (moves.Length != Enum.GetValues(typeof(Move)).Length) throw new ArgumentException("The table has another number of moves.", nameof(table));
            Idle = all.Clip(JinwooEffects.Idle);
            Run = all.Clip(JinwooEffects.Run);
            UpperBody = body.From(body.Bone("spine_01"));
            LowerBody = Array.ConvertAll(UpperBody, isUpper => !isUpper);
            Head = body.Bone("Head");
            ToHead = body.To(Head);
            LeftBall = body.Bone("ball_l");
            RightBall = body.Bone("ball_r");
            ToLeftBall = body.To(LeftBall);
            ToRightBall = body.To(RightBall);
            ToHand = new[] { body.To(body.Hands[0]), body.To(body.Hands[1]) };
        }

        public HeroClip Idle { get; }
        public HeroClip Run { get; }
        public bool[] UpperBody { get; }
        public bool[] LowerBody { get; }
        public int Head { get; }

        public int LeftBall { get; }
        public int RightBall { get; }
        public bool[] ToLeftBall { get; }
        public bool[] ToRightBall { get; }

        /// <summary>The bones that lead to his head.</summary>
        public bool[] ToHead { get; }

        /// <summary>The ones that lead to the left and the right hand.</summary>
        public bool[][] ToHand { get; }

        public MoveClips Of(Move move) => moves[(int)move];

        public static bool IsBasic(Move move) => move == Move.BasicRight || move == Move.BasicLeft;
    }
}
