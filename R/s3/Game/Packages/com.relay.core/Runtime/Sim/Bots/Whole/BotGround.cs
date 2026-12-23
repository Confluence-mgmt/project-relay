using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>The places of the map that never change, turned like <see cref="TeamView"/>: the own core is in the west.</summary>
    public sealed class BotGround
    {
        private readonly Vec2[][] _roads;

        private BotGround(Vec2[] upper, Vec2[] lower, Vec2 fountain, Vec2 core, Vec2 foeCore)
        {
            _roads = new[] { upper, lower };
            Fountain = fountain;
            Core = core;
            FoeCore = foeCore;
        }

        internal static BotGround Of(MatchField field, Team team)
        {
            var other = team == Team.Blue ? Team.Red : Team.Blue;
            return new BotGround(Turned(field.Road(team, SmithLane.Upper)), Turned(field.Road(team, SmithLane.Lower)),
                TeamView.Turned(team, field.Fountain(team)), TeamView.Turned(team, field.Core(team)), TeamView.Turned(team, field.Core(other)));

            Vec2[] Turned(IReadOnlyList<Vec2> road)
            {
                var turned = new Vec2[road.Count];
                for (int i = 0; i < turned.Length; i++) turned[i] = TeamView.Turned(team, road[i]);
                return turned;
            }
        }

        public Vec2 Fountain { get; }
        public Vec2 Core { get; }
        public Vec2 FoeCore { get; }

        /// <summary>From the own core to the other one.</summary>
        public IReadOnlyList<Vec2> Road(SmithLane lane) => _roads[(int)lane - 1];

        /// <summary>How far along a road the point of it is that is nearest to this place, from the own core.</summary>
        public int AlongMm(SmithLane lane, Vec2 place)
        {
            var road = Road(lane);
            long best = long.MaxValue;
            int walked = 0, answer = 0;
            for (int i = 0; i + 1 < road.Count; i++)
            {
                Vec2 way = road[i + 1] - road[i];
                int length = (int)way.Length;
                int along = (int)Math.Clamp(Vec2.Dot(place - road[i], way) / Math.Max(1, length), 0, length);
                long distance = (place - PointOn(road[i], way, length, along)).LengthSquared;
                if (distance < best)
                {
                    best = distance;
                    answer = walked + along;
                }
                walked += length;
            }
            return answer;
        }

        public Vec2 PointAt(SmithLane lane, int alongMm)
        {
            var road = Road(lane);
            for (int i = 0; i + 1 < road.Count; i++)
            {
                Vec2 way = road[i + 1] - road[i];
                int length = (int)way.Length;
                if (alongMm <= length || i + 2 == road.Count) return PointOn(road[i], way, length, Math.Clamp(alongMm, 0, length));
                alongMm -= length;
            }
            return road[0];
        }

        /// <summary>How far a place is from the middle of a road.</summary>
        public int AsideMm(SmithLane lane, Vec2 place) => (int)(place - PointAt(lane, AlongMm(lane, place))).Length;

        private static Vec2 PointOn(Vec2 from, Vec2 way, int length, int along) =>
            from + new Vec2((int)((long)way.X * along / length), (int)((long)way.Y * along / length));
    }
}
