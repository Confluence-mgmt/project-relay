using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>One unit of a wave at its spawn.</summary>
    public readonly struct WavePlace
    {
        internal WavePlace(UnitKind kind, Vec2 place)
        {
            Kind = kind;
            Place = place;
        }

        public UnitKind Kind { get; }
        public Vec2 Place { get; }
    }

    /// <summary>Where the units of a new wave stand (SPEC section 07).</summary>
    public static class WaveLineUp
    {
        private const int RearMm = 4_000, SpacingMm = 1_200;

        /// <summary>
        /// The foremost unit first: melee, ranged, rams. Give ids in this order, for both teams alike.
        /// </summary>
        /// <param name="road">The middle of the road, from the team's own core to the enemy's.</param>
        public static IReadOnlyList<WavePlace> Of(Wave wave, IReadOnlyList<Vec2> road)
        {
            if (wave.Melee < 0 || wave.Ranged < 0 || wave.Rams < 0) throw new ArgumentOutOfRangeException(nameof(wave));
            if (road == null) throw new ArgumentNullException(nameof(road));

            var places = new WavePlace[wave.Melee + wave.Ranged + wave.Rams];
            for (int i = 0; i < places.Length; i++)
            {
                var kind = i < wave.Melee ? UnitKind.MeleeMinion
                    : i < wave.Melee + wave.Ranged ? UnitKind.RangedMinion
                    : UnitKind.SiegeRam;
                places[i] = new WavePlace(kind, Along(road, RearMm + SpacingMm * (places.Length - 1 - i)));
            }
            return places;
        }

        private static Vec2 Along(IReadOnlyList<Vec2> road, int distance)
        {
            for (int i = 1; i < road.Count; i++)
            {
                var part = road[i] - road[i - 1];
                int length = (int)part.Length;
                if (distance <= length) return distance == 0 ? road[i - 1] : road[i - 1] + Direction.From(part).Offset(distance);
                distance -= length;
            }
            throw new ArgumentException("The road is shorter than the wave.", nameof(road));
        }
    }
}
