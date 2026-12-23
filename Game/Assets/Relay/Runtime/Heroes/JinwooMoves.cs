using System;

namespace Relay.Game
{
    /// <summary>What Jinwoo can be seen doing besides standing and running.</summary>
    public enum Move
    {
        BasicRight,
        BasicLeft,
        Q,
        W,
        Block,
        E,
        R,
        Stun,
        Death,
        Victory,
    }

    /// <summary>His clips, and how each move is played: how long it blends in, and from which tick a step ends it (docs/animation/JINWOO-MOVES.md).</summary>
    public sealed class JinwooMoves
    {
        public const int BasicHit = 6, CrossHit = 48, DragonLeaves = 27;
        private const double Never = double.PositiveInfinity;

        /// <summary>Walking ahead, then every 45 degrees to his left.</summary>
        private static readonly string[] Ways = { "forward", "left45", "left90", "left135", "back", "right135", "right90", "right45" };

        private readonly HeroClip[] basicRight, basicLeft;
        private readonly HeroClip[] whole;

        public JinwooMoves(HeroMoves all, HeroBody body)
        {
            All = all;
            Idle = all.Clip("idle");
            Run = all.Clip("run");
            basicRight = new[] { all.Clip("basic_r"), all.Clip("basic_r_mid"), all.Clip("basic_r_far") };
            basicLeft = new[] { all.Clip("basic_l"), all.Clip("basic_l_mid"), all.Clip("basic_l_far") };
            whole = new HeroClip[Enum.GetValues(typeof(Move)).Length];
            whole[(int)Move.BasicRight] = basicRight[0];
            whole[(int)Move.BasicLeft] = basicLeft[0];
            whole[(int)Move.Q] = all.Clip("q");
            whole[(int)Move.W] = all.Clip("w");
            whole[(int)Move.Block] = all.Clip("w_block");
            whole[(int)Move.E] = all.Clip("e");
            whole[(int)Move.R] = all.Clip("r");
            whole[(int)Move.Stun] = all.Clip("stun");
            whole[(int)Move.Death] = all.Clip("death");
            whole[(int)Move.Victory] = all.Clip("victory");
            QWalking = Array.ConvertAll(Ways, way => all.Clip("q_" + way));

            UpperBody = body.From(body.Bone("spine_01"));
            LowerBody = Array.ConvertAll(UpperBody, isUpper => !isUpper);
            Heel = body.Bone("ball_r");
            Foot = body.Bone("foot_r");
            Head = body.Bone("Head");
            ToHand = new[] { body.To(body.Hands[0]), body.To(body.Hands[1]) };
            bool[] toHead = body.To(Head), toHeel = body.To(Heel);
            ToFootOrHead = new bool[toHead.Length];
            for (int i = 0; i < toHead.Length; i++) ToFootOrHead[i] = toHead[i] || toHeel[i];
        }

        public HeroMoves All { get; }
        public HeroClip Idle { get; }
        public HeroClip Run { get; }

        /// <summary>Q while he walks, by eighths of a turn to his left.</summary>
        public HeroClip[] QWalking { get; }

        public bool[] UpperBody { get; }
        public bool[] LowerBody { get; }

        /// <summary>The bones that lead to the left and the right hand.</summary>
        public bool[][] ToHand { get; }

        /// <summary>The ones that lead to his right heel and to his head.</summary>
        public bool[] ToFootOrHead { get; }

        public int Heel { get; }
        public int Foot { get; }
        public int Head { get; }

        public HeroClip Clip(Move move) => whole[(int)move];

        /// <summary>The punches of this fist at 2, 3 and 4 metres. One number mixes them.</summary>
        public HeroClip[] Punches(Move move) => move == Move.BasicRight ? basicRight : basicLeft;

        public static bool IsBasic(Move move) => move == Move.BasicRight || move == Move.BasicLeft;

        /// <summary>He holds the end of these, until something else comes.</summary>
        public static bool IsHeld(Move move) => move == Move.Death || move == Move.Victory || move == Move.Stun;

        /// <summary>For the upper body alone, when he walks.</summary>
        public static bool IsForArms(Move move) => move == Move.W || move == Move.Block;

        /// <summary>Over how many ticks it takes over from what he did before.</summary>
        public static double BlendIn(Move move)
        {
            switch (move)
            {
                case Move.W: return 0;
                case Move.Block:
                case Move.E: return 1;
                case Move.Stun:
                case Move.Death: return 2;
                default: return 3;
            }
        }

        /// <summary>From this tick on a step ends the move. Before it he cannot walk, or walks in it.</summary>
        public static double FreeFrom(Move move)
        {
            switch (move)
            {
                case Move.BasicRight:
                case Move.BasicLeft: return BasicHit + 1;
                case Move.E: return 8;
                default: return Never;
            }
        }
    }
}
