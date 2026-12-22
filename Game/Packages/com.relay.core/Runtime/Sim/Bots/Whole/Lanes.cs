using System;

namespace Relay.Sim
{
    /// <summary>How a bot plays on a road, for every mode that is on one.</summary>
    internal static class Lanes
    {
        private const int LookMm = 6_500, SoonTicks = 36, ForgetTicks = 6 * Simulation.TicksPerSecond, GateMarginMm = 1_500;
        private const int SiegeHpPercent = 40, DiveHpPercent = 55, SiegeLookMm = 14_000;

        /// <summary>How far the first own minion of this road is, 0 without one.</summary>
        public static int OwnFront(TeamView view, SmithLane lane)
        {
            int front = 0;
            foreach (var minion in view.Minions)
                if (minion.IsOwn && minion.Lane == lane) front = Math.Max(front, view.Ground.AlongMm(lane, minion.Place));
            return front;
        }

        /// <summary>The same of the other team, from the own core. Very far without one.</summary>
        public static int FoeFront(TeamView view, SmithLane lane)
        {
            int front = int.MaxValue;
            foreach (var minion in view.Minions)
                if (!minion.IsOwn && minion.Lane == lane) front = Math.Min(front, view.Ground.AlongMm(lane, minion.Place));
            return front;
        }

        public static int HalfWay(BotGround ground, SmithLane lane) => ground.AlongMm(lane, new Vec2(0, ground.Road(lane)[1].Y));

        public static SeenMinion? NearestMinion(BotScene scene, int withinMm) => NearestMinion(scene, withinMm, scene.Me.Place, int.MaxValue / 2);

        /// <summary>Of those that are also this near to some place.</summary>
        public static SeenMinion? NearestMinion(BotScene scene, int withinMm, Vec2 around, int aroundMm)
        {
            SeenMinion? best = null;
            long nearest = (long)withinMm * withinMm + 1;
            foreach (var minion in scene.View.Minions)
            {
                long distance = (minion.Place - scene.Me.Place).LengthSquared;
                if (minion.IsOwn || distance >= nearest || !Ranges.InRange(around, minion.Place, aroundMm)) continue;
                best = minion;
                nearest = distance;
            }
            return best;
        }

        /// <summary>A strike into the wave, if it hits enough of them.</summary>
        public static BotWish? Strike(BotScene scene, SeenMinion minion, int least) =>
            BotKit.AgainstUnits(scene, minion.Place, (place, range) => scene.CountMinions(false, place, range), least);

        /// <summary>Where to go when a fight looks bad: back along the road, or home when it is on none.</summary>
        public static Vec2 Shelter(BotScene scene)
        {
            foreach (var lane in new[] { SmithLane.Upper, SmithLane.Lower })
                if (scene.Ground.AsideMm(lane, scene.Me.Place) < 6_000)
                    return scene.Ground.PointAt(lane, Math.Max(0, scene.Ground.AlongMm(lane, scene.Me.Place) - 9_000));
            return scene.Ground.Fountain;
        }

        public static BotWish Play(BotScene scene, SmithLane lane, bool isTogether)
        {
            // 1. A last hit now, or one that is about to come.
            if (LastHit(scene, out bool isSoon) is SeenMinion prey)
            {
                if (!isSoon) return BotWish.Attack(prey.Id);
                return BotWish.Walk(Near(scene, prey.Place, scene.Me.Def.Basic.RangeMm - 300));
            }

            // 2. The wave, when it pushes.
            if (IsPushing(scene, lane, isTogether) && NearestMinion(scene, LookMm) is SeenMinion minion && IsSafe(scene, minion.Place))
            {
                bool isAlone = !scene.NearestFoe(BotScene.FightMm).HasValue;
                return (isAlone ? Strike(scene, minion, 3) : null) ?? BotWish.Attack(minion.Id);
            }

            // 3. The gate or core behind it, while an own wave takes the shots.
            if (Siege(scene, lane) is SeenStructure structure) return BotWish.Attack(structure.Id);

            return BotWish.Walk(Post(scene, lane));
        }

        private static SeenMinion? LastHit(BotScene scene, out bool isSoon)
        {
            isSoon = false;
            SeenMinion? now = null, soon = null;
            long nearNow = long.MaxValue, nearSoon = long.MaxValue;
            var basic = scene.Me.Def.Basic;
            int damage = BotKit.LastHitDamage(scene.Me) + scene.Memory.LastHitErrorHp;
            foreach (var minion in scene.View.Minions)
            {
                if (minion.IsOwn || !Ranges.InRange(scene.Me.Place, minion.Place, LookMm + (scene.IsRanged ? basic.RangeMm - 2_000 : 0))) continue;
                int distance = scene.DistanceTo(minion.Place);
                int flight = basic.ProjectileSpeedMmPerSec == 0 ? 0 : (int)((long)distance * Simulation.TicksPerSecond / basic.ProjectileSpeedMmPerSec);
                int walk = Math.Max(0, distance - basic.RangeMm) * Simulation.TicksPerSecond / scene.Me.Def.SpeedMmPerSec;
                int ticks = Math.Max(walk, scene.Own.AttackReadyTick - scene.Tick) + basic.WindupTicks + flight;
                int perSecond = DamagePerSecond(scene, minion);
                if (!IsSafe(scene, minion.Place)) continue;
                if (minion.Hp - perSecond * ticks / Simulation.TicksPerSecond <= damage)
                {
                    if (distance >= nearNow) continue;
                    nearNow = distance;
                    now = minion;
                }
                else if (scene.Skill.Plans && minion.Hp - perSecond * (ticks + SoonTicks) / Simulation.TicksPerSecond <= damage && distance < nearSoon)
                {
                    nearSoon = distance;
                    soon = minion;
                }
            }
            if (now.HasValue) return now;
            isSoon = soon.HasValue;
            return soon;
        }

        /// <summary>What its own side is doing to this minion: everyone who has it as the nearest target.</summary>
        private static int DamagePerSecond(BotScene scene, SeenMinion minion)
        {
            int sum = 0;
            foreach (var own in scene.View.Minions)
            {
                if (!own.IsOwn) continue;
                var numbers = LaneNumbers.Of(own.Kind);
                long distance = (own.Place - minion.Place).LengthSquared;
                if (distance > (long)numbers.ReachMm * numbers.ReachMm) continue;
                bool isNearest = true;
                foreach (var other in scene.View.Minions)
                    isNearest &= other.IsOwn || other.Id == minion.Id || (own.Place - other.Place).LengthSquared >= distance;
                if (isNearest) sum += numbers.Damage * Simulation.TicksPerSecond / numbers.PeriodTicks;
            }
            foreach (var structure in scene.View.Structures)
                if (structure.IsOwn && Ranges.InRange(structure.Place, minion.Place, structure.ReachMm)) sum += LaneNumbers.Of(structure.Kind).Damage / 2;
            return sum;
        }

        /// <summary>
        /// Hitting everything pushes the wave, and a beginner always does. The others only when nobody stops them, when the own wave is bigger
        /// anyway, or when the time for single lanes is over. Otherwise they wait for last hits.
        /// </summary>
        private static bool IsPushing(BotScene scene, SmithLane lane, bool isTogether)
        {
            if (!scene.Skill.Plans || isTogether || scene.Tick >= TeamPlan.GroupTick) return true;
            int own = 0, foes = 0;
            foreach (var minion in scene.View.Minions)
            {
                if (minion.Lane != lane) continue;
                if (minion.IsOwn) own++;
                else foes++;
            }
            if (own >= foes + 3) return true;
            for (int foe = 0; foe < WorldState.SeatCount / 2; foe++)
            {
                int seen = scene.Memory.SeenAt(foe, out Vec2 place);
                if (seen >= 0 && scene.Tick - seen < ForgetTicks && scene.Ground.AsideMm(lane, place) < 8_000) return false;
            }
            return true;
        }

        private static SeenStructure? Siege(BotScene scene, SmithLane lane)
        {
            if (scene.HpPercent < SiegeHpPercent) return null;
            bool isCoreOpen = TeamPlan.Count(scene.View, own: false) < 2;
            foreach (var structure in scene.View.Structures)
            {
                if (structure.IsOwn || structure.Kind == UnitKind.Core && !isCoreOpen || structure.Lane.HasValue && structure.Lane != lane) continue;
                if (scene.DistanceTo(structure.Place) > SiegeLookMm) continue;
                // Without a minion in reach a basic does next to nothing, and one alone falls to the next shot.
                int escort = scene.CountMinions(true, structure.Place, structure.ReachMm);
                if (escort >= 2 || escort == 1 && IsWorthAShot(scene, structure)) return structure;
            }
            return null;
        }

        /// <summary>Behind the own wave, never in reach of a gate that has nobody else to shoot at.</summary>
        private static Vec2 Post(BotScene scene, SmithLane lane)
        {
            var ground = scene.Ground;
            int front = OwnFront(scene.View, lane), foeFront = FoeFront(scene.View, lane), along;
            if (front > 0)
            {
                along = front - 2_000;
                if (scene.IsRanged && foeFront < int.MaxValue) along = Math.Min(along, foeFront - scene.Me.Def.Basic.RangeMm + 500);
            }
            else
            {
                along = Home(scene, lane);
            }

            foreach (var structure in scene.View.Structures)
            {
                if (structure.IsOwn || structure.Lane.HasValue && structure.Lane != lane) continue;
                if (scene.CountMinions(true, structure.Place, structure.ReachMm) >= 2) continue;
                along = Math.Min(along, ground.AlongMm(lane, structure.Place) - structure.ReachMm - GateMarginMm);
            }
            return ground.PointAt(lane, Math.Max(0, along));
        }

        /// <summary>Beside the own gate, or before the core when it has fallen.</summary>
        private static int Home(BotScene scene, SmithLane lane)
        {
            foreach (var structure in scene.View.Structures)
                if (structure.IsOwn && structure.Lane == lane) return scene.Ground.AlongMm(lane, structure.Place) + 3_000;
            return 8_000;
        }

        /// <summary>Not into more foes than friends, and not into the reach of a gate without an own minion (ruling R30).</summary>
        private static bool IsSafe(BotScene scene, Vec2 place)
        {
            int foes = 0, friends = 0;
            foreach (var foe in scene.Foes)
                if (Ranges.InRange(foe.Place, place, LaneBot.SafeMm)) foes++;
            foreach (var friend in scene.View.Friends)
                if (friend.Id == scene.Me.Id || Ranges.InRange(friend.Place, place, LaneBot.SafeMm)) friends++;
            return foes <= friends && !(scene.DangerAt(place) is SeenStructure structure && !IsWorthAShot(scene, structure));
        }

        /// <summary>
        /// The own wave has all but arrived. Whoever is healthy walks ahead of it, takes a shot or two, and kills what holds the wave up.
        /// Otherwise it would stand before every gate for ever: the next wave of the other team is always there first.
        /// </summary>
        private static bool IsWorthAShot(BotScene scene, SeenStructure structure) =>
            scene.HpPercent >= DiveHpPercent && scene.CountMinions(true, structure.Place, structure.ReachMm + 6_000) >= 3;

        /// <summary>This far from a place, on the side where the bot is.</summary>
        private static Vec2 Near(BotScene scene, Vec2 place, int mm) =>
            scene.DistanceTo(place) <= mm || !Direction.TryFrom(scene.Me.Place - place, out var back) ? scene.Me.Place : place + back.Offset(mm);
    }
}
