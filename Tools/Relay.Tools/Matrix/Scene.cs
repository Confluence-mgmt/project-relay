using System;
using System.Collections.Generic;
using System.Linq;

namespace Relay.Tools.Matrix
{
    public enum Walk { Stands, Closer, Away, Around }

    public enum Health
    {
        Full,

        /// <summary>35% left. A finishing blow counts here.</summary>
        Hurt,

        /// <summary>1 HP. Whoever is hit first is dead first.</summary>
        LastBlow,
    }

    /// <summary>Everything about a meeting besides the two buttons and the ticks between them.</summary>
    /// <param name="DistanceMm">Center to center when the first of the two presses.</param>
    /// <param name="TurnDegrees">Where on the compass the second one stands, to see that no direction is special.</param>
    /// <param name="AimOff">Degrees by which the first one's cursor is beside the foe.</param>
    public sealed record Scene(int DistanceMm, int TurnDegrees = 0, int AimOff = 0, int OtherAimOff = 0, Walk Walk = Walk.Stands, Walk OtherWalk = Walk.Stands,
        Health Health = Health.Full)
    {
        /// <summary>Beside the punches of Jinwoo (40), inside every guard (60).</summary>
        private const int BesideDegrees = 45;

        /// <summary>Not along an axis and not halfway between two.</summary>
        private const int CrookedDegrees = 37;

        /// <summary>
        /// The whole set for two buttons. Both stand and aim well at every distance that matters to either of them: touching, inside both
        /// basics, and the end of each reach. Everything else is tried once near and once at the end of the longer reach.
        /// </summary>
        public static IReadOnlyList<Scene> All(MatrixHero a, Press pressA, MatrixHero b, Press pressB)
        {
            int[] distances = Distances(a, pressA, b, pressB);
            int[] two = { distances[1], EndOf(distances) };
            var all = distances.Select(d => new Scene(d)).ToList();
            foreach (int d in two.Distinct())
            {
                all.Add(new Scene(d, TurnDegrees: CrookedDegrees));
                all.Add(new Scene(d, AimOff: BesideDegrees));
                all.Add(new Scene(d, OtherAimOff: BesideDegrees));
                foreach (var (walk, other) in new[] { (Walk.Closer, Walk.Closer), (Walk.Away, Walk.Closer), (Walk.Closer, Walk.Away), (Walk.Around, Walk.Stands), (Walk.Stands, Walk.Around) })
                    all.Add(new Scene(d, Walk: walk, OtherWalk: other));
                all.Add(new Scene(d, Health: Health.Hurt));
                all.Add(new Scene(d, Health: Health.LastBlow));
            }
            return all;
        }

        /// <summary>The small fixed part for the check: near, at the end of the longer reach, and with one HP.</summary>
        public static IReadOnlyList<Scene> Few(MatrixHero a, Press pressA, MatrixHero b, Press pressB)
        {
            int[] distances = Distances(a, pressA, b, pressB);
            return new[] { new Scene(distances[1]), new Scene(EndOf(distances), TurnDegrees: CrookedDegrees), new Scene(distances[1], Health: Health.LastBlow) };
        }

        /// <summary>A shot reaches so far that there is time to do anything. So the other scenes use half of it.</summary>
        private static int EndOf(int[] distances) => distances[^1] > FarMm ? distances[^2] : distances[^1];

        private const int FarMm = 7_000, SameMm = 150;

        private static int[] Distances(MatrixHero a, Press pressA, MatrixHero b, Press pressB)
        {
            int touching = a.Def.RadiusMm + b.Def.RadiusMm;
            int near = Math.Max(touching + SameMm, Math.Min(a.Def.Basic.RangeMm, b.Def.Basic.RangeMm) - 200);
            var all = new List<int> { touching, near };
            foreach (int reach in new[] { pressA.ReachMm(a.Def), pressB.ReachMm(b.Def) }.OrderBy(r => r))
            {
                if (reach > FarMm) Add(all, reach / 2);
                Add(all, reach);
            }
            return all.OrderBy(d => d).ToArray();
        }

        private static void Add(List<int> all, int distance)
        {
            if (distance > 0 && all.TrueForAll(d => Math.Abs(d - distance) >= SameMm)) all.Add(distance);
        }

        public override string ToString()
        {
            string text = $"{DistanceMm / 1000}.{DistanceMm % 1000 / 100} m";
            if (TurnDegrees != 0) text += $", placed at {TurnDegrees} degrees";
            if (AimOff != 0) text += $", the first aims {AimOff} degrees beside";
            if (OtherAimOff != 0) text += $", the second aims {OtherAimOff} degrees beside";
            if (Walk != Walk.Stands || OtherWalk != Walk.Stands) text += $", walking {Walk} / {OtherWalk}".ToLowerInvariant();
            if (Health == Health.Hurt) text += ", both at 35% HP";
            if (Health == Health.LastBlow) text += ", both at 1 HP";
            return text;
        }
    }
}
