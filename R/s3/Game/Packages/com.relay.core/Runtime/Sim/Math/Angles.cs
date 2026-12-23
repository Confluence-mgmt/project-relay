using System;

namespace Relay.Sim
{
    /// <summary>Angle tests in whole degrees, from a fixed table.</summary>
    public static class Angles
    {
        /// <summary>
        /// How far past the edge of a cone still counts, in millimetres. Points sit on whole millimetres, so one that
        /// belongs exactly on a 60 degree edge can be stored up to 0.71 mm outside it. Direction and table rounding add
        /// at most 0.25 mm across the map. One millimetre covers both, and is far less than a degree at any
        /// distance above about 0.1 m.
        /// </summary>
        private const long EdgeMm = 1;

        // Sine of 0 to 90 degrees, times Direction.Scale. Changing a value changes replays.
        private static readonly int[] SineTable =
        {
            0, 17452, 34899, 52336, 69756, 87156, 104528, 121869, 139173, 156434,
            173648, 190809, 207912, 224951, 241922, 258819, 275637, 292372, 309017, 325568,
            342020, 358368, 374607, 390731, 406737, 422618, 438371, 453990, 469472, 484810,
            500000, 515038, 529919, 544639, 559193, 573576, 587785, 601815, 615661, 629320,
            642788, 656059, 669131, 681998, 694658, 707107, 719340, 731354, 743145, 754710,
            766044, 777146, 788011, 798636, 809017, 819152, 829038, 838671, 848048, 857167,
            866025, 874620, 882948, 891007, 898794, 906308, 913545, 920505, 927184, 933580,
            939693, 945519, 951057, 956305, 961262, 965926, 970296, 974370, 978148, 981627,
            984808, 987688, 990268, 992546, 994522, 996195, 997564, 998630, 999391, 999848,
            1000000,
        };

        /// <summary>Sine times <see cref="Direction.Scale"/>, for 0 to 180 degrees.</summary>
        public static int Sin(int degrees)
        {
            if (degrees < 0 || degrees > 180) throw new ArgumentOutOfRangeException(nameof(degrees));
            return SineTable[degrees <= 90 ? degrees : 180 - degrees];
        }

        /// <summary>Cosine times <see cref="Direction.Scale"/>, for 0 to 180 degrees.</summary>
        public static int Cos(int degrees) => degrees <= 90 ? Sin(90 - degrees) : -Sin(degrees - 90);

        /// <summary>
        /// True when the target is at most <paramref name="degrees"/> to either side of the facing, edge included.
        /// This is the half angle: an 80 degree cone passes 40. Allowed values are 1 to 180.
        /// <paramref name="toTarget"/> is target minus source in millimetres. A target on the same spot counts as inside.
        /// To test against another direction (an incoming projectile), pass that direction's Offset(1000).
        /// </summary>
        public static bool WithinHalfAngle(Direction facing, Vec2 toTarget, int degrees)
        {
            if (facing == default) throw new ArgumentException("The facing points nowhere.", nameof(facing));
            if (degrees < 1 || degrees > 180) throw new ArgumentOutOfRangeException(nameof(degrees));

            // Turn the target so the facing is ahead, and fold both sides onto one.
            long ahead = (long)facing.X * toTarget.X + (long)facing.Y * toTarget.Y;
            long aside = Math.Abs((long)facing.X * toTarget.Y - (long)facing.Y * toTarget.X);

            // Distance past the edge line of the cone, and distance along it. Both are mm times Scale squared.
            long sin = Sin(degrees), cos = Cos(degrees);
            long past = aside * cos - ahead * sin;
            long along = ahead * cos + aside * sin;
            return past <= 0 || (past <= EdgeMm * Direction.Scale * Direction.Scale && along >= 0);
        }
    }
}
