using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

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

    /// <summary>Where a button that raises a wall puts it.</summary>
    public enum WallSpot
    {
        /// <summary>Right under the foe.</summary>
        OnHim,

        Between,

        /// <summary>At his back, so that nothing can push him or let him walk away.</summary>
        Behind,

        /// <summary>With its end just beside him.</summary>
        Beside,
    }

    /// <summary>Everything about a meeting besides the two buttons and the ticks between them.</summary>
    /// <param name="DistanceMm">Center to center when the first of the two presses.</param>
    /// <param name="TurnDegrees">Where on the compass the second one stands, to see that no direction is special.</param>
    /// <param name="AimOff">Degrees by which the first one's cursor is beside the foe.</param>
    /// <param name="Wall">For whoever raises one. It means nothing for the other buttons.</param>
    /// <param name="Third">A friend of the first one stands halfway between the two and does nothing.</param>
    public sealed record Scene(int DistanceMm, int TurnDegrees = 0, int AimOff = 0, int OtherAimOff = 0, Walk Walk = Walk.Stands, Walk OtherWalk = Walk.Stands,
        Health Health = Health.Full, WallSpot Wall = WallSpot.OnHim, bool Third = false)
    {
        /// <summary>For a button without an angle of its own: a shot or a dash that goes past.</summary>
        private const int BesideDegrees = 45;

        /// <summary>Not along an axis and not halfway between two.</summary>
        private const int CrookedDegrees = 37;

        /// <summary>
        /// The whole set for two buttons. Both stand and aim well at every distance that matters to either of them: touching, inside both
        /// basics, and the end of each reach. Everything else is tried once near and once at the end of the longer reach: also each one's cursor beside the foe,
        /// on the very edge of every angle that his button has, and one degree past it.
        /// </summary>
        public static IReadOnlyList<Scene> All(MatrixHero a, Press pressA, MatrixHero b, Press pressB)
        {
            int[] distances = Distances(a, pressA, b, pressB);
            int[] two = { distances[1], EndOf(distances) };
            var all = distances.Select(d => new Scene(d)).ToList();
            foreach (int d in two.Distinct())
            {
                all.Add(new Scene(d, TurnDegrees: CrookedDegrees));
                foreach (int degrees in AimsBeside(a, pressA)) all.Add(new Scene(d, AimOff: degrees));
                foreach (int degrees in AimsBeside(b, pressB)) all.Add(new Scene(d, OtherAimOff: degrees));
                foreach (var (walk, other) in new[] { (Walk.Closer, Walk.Closer), (Walk.Away, Walk.Closer), (Walk.Closer, Walk.Away), (Walk.Around, Walk.Stands), (Walk.Stands, Walk.Around) })
                    all.Add(new Scene(d, Walk: walk, OtherWalk: other));
                if (pressA.AbilityOf(a.Def)?.Wall != null || pressB.AbilityOf(b.Def)?.Wall != null)
                {
                    foreach (var spot in new[] { WallSpot.Between, WallSpot.Behind, WallSpot.Beside }) all.Add(new Scene(d, Wall: spot));
                    all.Add(new Scene(d, Wall: WallSpot.Between, Third: true));
                    all.Add(new Scene(d, Wall: WallSpot.Between, OtherWalk: Walk.Closer));
                    all.Add(new Scene(d, Wall: WallSpot.Behind, OtherWalk: Walk.Away));
                }
                all.Add(new Scene(d, Health: Health.Hurt));
                all.Add(new Scene(d, Health: Health.LastBlow));
            }
            return all;
        }

        private static IEnumerable<int> AimsBeside(MatrixHero hero, Press press)
        {
            if (press.Slot == null) return Array.Empty<int>(); // a basic has a target and no aim
            var edges = press.HalfAngles(hero.Def).Where(d => d < 180).SelectMany(d => new[] { d, d + 1 }).Distinct().ToArray();
            return edges.Length > 0 ? edges : new[] { BesideDegrees };
        }

        /// <summary>For the fingerprint: a scene that follows from other numbers of a hero is another scene, even if it ends the same.</summary>
        public void WriteTo(StateHasher hasher)
        {
            foreach (int part in new[] { DistanceMm, TurnDegrees, AimOff, OtherAimOff, (int)Walk, (int)OtherWalk, (int)Health }) hasher.Add(part);
            if (Wall == WallSpot.OnHim && !Third) return; // so the scenes from before walls are what they were
            hasher.Add((int)Wall);
            hasher.Add(Third);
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
            if (Wall != WallSpot.OnHim) text += $", the wall {Wall}".ToLowerInvariant();
            if (Third) text += ", a friend in its place";
            return text;
        }
    }
}
