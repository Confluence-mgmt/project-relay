using System.Numerics;

namespace Relay.Sim.Tests
{
    public class SweepTests
    {
        private static readonly Vec2 Origin = default;

        private static ImpactTime Hit(Vec2 from, Vec2 to, Vec2 target, int reach)
        {
            Assert.True(Sweep.TryHit(from, to, target, reach, out ImpactTime time), $"{from} to {to} at {target}, reach {reach}");
            return time;
        }

        private static ImpactTime At(int numerator)
        {
            // From 0 to Denominator along x, a target with no size at x = n is met at exactly n / Denominator.
            return Hit(Origin, new Vec2(ImpactTime.Denominator, 0), new Vec2(numerator, 0), 0);
        }

        [Fact]
        public void Earlier_hit_sorts_first()
        {
            var to = new Vec2(667, 0);
            ImpactTime near = Hit(Origin, to, new Vec2(900, 0), 500);
            ImpactTime far = Hit(Origin, to, new Vec2(1150, 0), 500);
            ImpactTime grazing = Hit(Origin, to, new Vec2(900, 400), 500); // contact at x = 600
            Assert.True(near < grazing && grazing < far);
            var hits = new List<ImpactTime> { far, near, grazing };
            hits.Sort();
            Assert.Equal(new[] { near, grazing, far }, hits);

            // A glancing and a head-on contact, both at x = 600, are the same time.
            Assert.Equal(grazing, Hit(Origin, to, new Vec2(1100, 0), 500));
            // Same true time, different scale, mirror image and place: exactly equal, so ids can break the tie.
            Assert.Equal(near, Hit(Origin, new Vec2(-667, 0), new Vec2(-900, 0), 500));
            Assert.Equal(near, Hit(Origin, new Vec2(0, 1334), new Vec2(0, 1800), 1000));
            Assert.Equal(near, Hit(new Vec2(70_000, -39_000), new Vec2(70_667, -39_000), new Vec2(70_900, -39_000), 500));
        }

        [Fact]
        public void Order_never_disagrees_with_the_true_order()
        {
            var random = new Random(1);
            var hits = new List<(double True, ImpactTime Time)>();
            while (hits.Count < 3000)
            {
                var to = new Vec2(random.Next(-900, 901), random.Next(-900, 901));
                var target = new Vec2(random.Next(-2000, 2001), random.Next(-2000, 2001));
                int reach = random.Next(1, 1500);
                if (Sweep.TryHit(Origin, to, target, reach, out ImpactTime time) && time > default(ImpactTime))
                    hits.Add((TrueTime(to, target, reach), time));
            }
            hits.Sort((a, b) => a.True.CompareTo(b.True));
            for (int i = 1; i < hits.Count; i++)
            {
                Assert.True(hits[i - 1].Time <= hits[i].Time);
                if (hits[i].True - hits[i - 1].True > 1.01 / ImpactTime.Denominator)
                    Assert.True(hits[i - 1].Time < hits[i].Time);
            }
        }

        private static double TrueTime(Vec2 to, Vec2 target, int reach)
        {
            double a = to.LengthSquared, along = Vec2.Dot(to, target);
            return (along - Math.Sqrt(along * along - a * (target.LengthSquared - (double)reach * reach))) / a;
        }

        [Fact]
        public void Touching_counts_as_a_hit()
        {
            // Ends exactly touching.
            Assert.Equal(At(ImpactTime.Denominator), Hit(Origin, new Vec2(500, 0), new Vec2(1000, 0), 500));
            Assert.False(Sweep.TryHit(Origin, new Vec2(499, 0), new Vec2(1000, 0), 500, out _));
            // Passes by exactly touching.
            Assert.Equal(At(ImpactTime.Denominator / 2), Hit(Origin, new Vec2(2000, 0), new Vec2(1000, 500), 500));
            Assert.False(Sweep.TryHit(Origin, new Vec2(2000, 0), new Vec2(1000, 501), 500, out _));
            // Passes by exactly touching on a slant, where the touch falls between two steps of the fraction (18 / 25).
            Assert.Equal(At(ImpactTime.Denominator * 18 / 25), Hit(Origin, new Vec2(3000, 4000), new Vec2(2160 - 400, 2880 + 300), 500));
            Assert.False(Sweep.TryHit(Origin, new Vec2(3000, 4000), new Vec2(2160 - 400, 2880 + 301), 500, out _));
            // Starts touching, even while moving away or standing still.
            Assert.Equal(default, Hit(Origin, new Vec2(-100, 0), new Vec2(500, 0), 500));
            Assert.Equal(default, Hit(Origin, Origin, new Vec2(500, 0), 500));
            Assert.False(Sweep.TryHit(Origin, Origin, new Vec2(501, 0), 500, out _));
        }

        [Fact]
        public void Starting_inside_hits_at_once_and_moving_away_misses()
        {
            Assert.Equal(default, Hit(Origin, new Vec2(5000, 0), new Vec2(100, 0), 500));
            Assert.False(Sweep.TryHit(Origin, new Vec2(-5000, 0), new Vec2(501, 0), 500, out _));
            Assert.False(Sweep.TryHit(Origin, new Vec2(5000, 0), Origin, -1, out _));
        }

        [Fact]
        public void Fraction_is_the_true_time_rounded_down()
        {
            var random = new Random(2);
            int found = 0;
            for (int i = 0; i < 60_000; i++)
            {
                int span = i % 3 == 0 ? 72_000 : i % 3 == 1 ? 2_000 : 12;
                Vec2 Point() => new Vec2(random.Next(-span, span + 1), random.Next(-span, span + 1) * 5 / 9);
                Vec2 from = Point(), to = Point(), target = Point();
                int reach = random.Next(0, Math.Min(span / 2, 10_000) + 1);
                bool hit = Sweep.TryHit(from, to, target, reach, out ImpactTime time);

                // The same question in unlimited whole numbers. Gap(n) is distance squared minus reach squared at n / D.
                BigInteger d = ImpactTime.Denominator, r = reach;
                Vec2 move = to - from, start = from - target;
                BigInteger a = move.LengthSquared, b = Vec2.Dot(start, move), c = start.LengthSquared - r * r;
                BigInteger Gap(BigInteger n) => a * n * n + 2 * b * n * d + c * d * d;
                bool expected = c <= 0 || (b < 0 && b * b >= a * c && (-b <= a || Gap(d) <= 0));
                Assert.Equal(expected, hit);
                if (!hit || c <= 0) continue;
                found++;
                BigInteger at = time.Numerator, next = at + 1;
                Assert.True(at >= 0 && at <= d);
                Assert.True(Gap(at) >= 0 && at * a <= -b * d);         // the hit is not before this step
                Assert.True(Gap(next) < 0 || next * a > -b * d);       // and is before the next one
            }
            Assert.True(found > 5_000, $"only {found} hits tested");
        }

        [Fact]
        public void Corner_to_corner_sweep_does_not_overflow()
        {
            Vec2 a = new Vec2(-72_000, -40_000), b = new Vec2(72_000, 40_000);
            Assert.True(Hit(a, b, b, Sweep.MaxReachMm) > default(ImpactTime));
            Assert.True(Hit(a, b, Origin, Sweep.MaxReachMm) > default(ImpactTime));
            Assert.False(Sweep.TryHit(a, b, new Vec2(-72_000, 40_000), Sweep.MaxReachMm, out _));
            Assert.False(Sweep.TryHit(b, a, new Vec2(-72_000, 40_000), 0, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => Sweep.TryHit(a, b, Origin, Sweep.MaxReachMm + 1, out _));
        }
    }
}
