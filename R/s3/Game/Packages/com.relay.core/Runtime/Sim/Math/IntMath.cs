using System;

namespace Relay.Sim
{
    /// <summary>Whole-number helpers. The results are exact, so every machine gets the same ones.</summary>
    public static class IntMath
    {
        /// <summary>The largest whole number whose square is not above <paramref name="value"/>.</summary>
        public static long Sqrt(long value)
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));

            // Digit by digit in base 4: one result bit per turn, only adds and shifts, nothing to converge.
            long rest = value, root = 0, bit = 1L << 62;
            while (bit > rest) bit >>= 2;
            for (; bit != 0; bit >>= 2)
            {
                long trial = root + bit;
                root >>= 1;
                if (rest < trial) continue;
                rest -= trial;
                root += bit;
            }
            return root;
        }

        /// <summary>
        /// Divides and rounds to the nearest whole number, ties away from zero.
        /// Negating the value negates the result, which keeps both sides of the map equal.
        /// </summary>
        public static long DivRound(long value, long divisor)
        {
            if (divisor <= 0) throw new ArgumentOutOfRangeException(nameof(divisor));
            long half = divisor / 2;
            return (value >= 0 ? value + half : value - half) / divisor;
        }
    }
}
