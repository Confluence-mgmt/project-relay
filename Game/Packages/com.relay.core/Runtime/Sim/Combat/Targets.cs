using System;

namespace Relay.Sim
{
    /// <summary>
    /// Whom a hero attacks when the player has not named anybody: on an attack-move, on hold, and idle. As in League of Legends the nearest one counts
    /// (wiki, Basic attack: attack-move and automatic target acquisition), and on a tie the lowest id, so a hero before a unit (SPEC section 04).
    /// <para>Nobody is ever pulled by accident. A camp that sleeps is only woken by a click on it. An idle hero hits no unit that has not hit him, and
    /// no hero where a hostile gate would answer.</para>
    /// </summary>
    public static class Targets
    {
        /// <summary>An attack-move that is clicked this near to an enemy begins with that one (SPEC section 04).</summary>
        public const int PickMm = 2_000;

        /// <summary>So far to both sides of its line an attack-move goes up to an enemy. In reach he hits everybody. League calls that the acquisition range, and there too it is
        /// more than the reach of a melee champion. Because of the line nobody can lead him far away. The number is ours.</summary>
        public const int AcquireMm = 4_000;

        /// <summary>So much further off, and he lets him go and walks on.</summary>
        public const int LeashMm = 1_000;

        /// <summary>For so long an idle hero remembers who hit him.</summary>
        public const int RememberTicks = 2 * Simulation.TicksPerSecond;

        /// <summary>The visible enemy nearest to where he clicked. Everyone counts, a camp that sleeps and a gate too: he has pointed at it.</summary>
        internal static bool TryPick(WorldState world, TickData tick, HeroState hero, Vec2 click, out UnitInfo target) =>
            TryFind(world, tick, hero, click, PickMm, Pick, out target);

        /// <summary>Whom he takes by himself now. False without anybody, or if he does not do that now.</summary>
        internal static bool TryChoose(WorldState world, TickData tick, HeroState hero, out UnitInfo target)
        {
            target = default;
            int reach = hero.BasicRangeMm(world.Tick);
            switch (hero.Order)
            {
                case OrderKind.AttackMove:
                    // A second click during the windup does not take the blow away.
                    if (hero.Windup is AttackWindup windup && world.TryFind(windup.TargetId, out target) && OnMarch(world, tick, hero, target)
                        && target.IsAlive && TeamSight.Sees(world, tick.Sight, hero.Team, target)) return true;
                    return TryFind(world, tick, hero, hero.Position, Math.Max(reach, AcquireMm), OnMarch, out target);
                case OrderKind.Hold:
                    return TryFind(world, tick, hero, hero.Position, reach, OnHold, out target);
                case OrderKind.None:
                    return IsIdle(world, tick, hero) && TryFind(world, tick, hero, hero.Position, reach, OnIdle, out target);
                default:
                    return false;
            }
        }

        /// <summary>Whether he goes on with whom he has taken by himself. An attack-move follows a little, also whom its click picked. Everyone else stays where he is.</summary>
        internal static bool Keeps(WorldState world, HeroState hero, in UnitInfo target) => hero.Order switch
        {
            // Whom the click picked may be far away still. What counts is that he is near the line.
            OrderKind.Attack => IsWithin(hero.Position, target, hero.BasicRangeMm(world.Tick)) || IsNearTheLine(hero, target, LeashMm),
            OrderKind.AttackMove => IsOnTheWay(world, hero, target, LeashMm),
            _ => IsWithin(hero.Position, target, hero.BasicRangeMm(world.Tick)),
        };

        private static bool IsOnTheWay(WorldState world, HeroState hero, in UnitInfo unit, int moreMm) =>
            IsWithin(hero.Position, unit, hero.BasicRangeMm(world.Tick))
            || IsWithin(hero.Position, unit, AcquireMm + moreMm) && IsNearTheLine(hero, unit, moreMm);

        private static bool IsNearTheLine(HeroState hero, in UnitInfo unit, int moreMm) => hero.March!.Value.IsNear(unit.Place, AcquireMm + moreMm + unit.MoreReachMm);

        private delegate bool Wanted(WorldState world, TickData tick, HeroState hero, in UnitInfo unit);

        // Made once: this runs for every hero on every tick.
        private static readonly Wanted Pick = (WorldState world, TickData tick, HeroState hero, in UnitInfo unit) => !IsImmune(world, unit);
        private static readonly Wanted OnMarch = (WorldState world, TickData tick, HeroState hero, in UnitInfo unit) =>
            !IsImmune(world, unit) && (unit.Kind != UnitKind.Camp || IsAwake(world, unit)) && IsOnTheWay(world, hero, unit, hero.Windup?.TargetId == unit.Id ? LeashMm : 0);
        private static readonly Wanted OnHold = (WorldState world, TickData tick, HeroState hero, in UnitInfo unit) => unit.IsHero || EntityIds.IsMinion(unit.Id);
        private static readonly Wanted OnIdle = MayHitBack;

        private static bool TryFind(WorldState world, TickData tick, HeroState hero, Vec2 from, int withinMm, Wanted isWanted, out UnitInfo found)
        {
            found = default;
            long best = long.MaxValue;
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitInfo unit = world.UnitAt(i);
                if (!unit.IsAlive || !unit.IsHostileTo(hero.Team) || !IsWithin(from, unit, withinMm)) continue;
                long far = Math.Max(0, (unit.Place - from).Length - unit.MoreReachMm);
                if (far > best || far == best && unit.Id > found.Id) continue;
                // Last, because it is the slow part.
                if (!isWanted(world, tick, hero, unit) || !TeamSight.Sees(world, tick.Sight, hero.Team, unit)) continue;
                (found, best) = (unit, far);
            }
            return best < long.MaxValue;
        }

        private static bool IsWithin(Vec2 from, in UnitInfo unit, int withinMm) => Ranges.InRange(from, unit.Place, withinMm + unit.MoreReachMm);

        private static bool IsImmune(WorldState world, in UnitInfo unit) => unit.IsStructure && world.Structures[unit.Id - EntityIds.FirstStructure].State.IsImmune;
        private static bool IsAwake(WorldState world, in UnitInfo unit) => world.Camps[unit.Id - EntityIds.FirstCamp].State.Mode == CampMode.Fighting;

        /// <summary>Nothing else to do, and he may.</summary>
        private static bool IsIdle(WorldState world, TickData tick, HeroState hero)
        {
            if (!world.Seats[hero.Seat].HitsBack || hero.IsStopped || hero.RecallStartTick.HasValue || hero.WaitingClaim.HasValue || tick.Claiming.Contains(hero.EntityId)) return false;
            foreach (SmithClaim claim in world.SmithMemory.Claims)
                if (claim.HeroId == hero.EntityId) return false;
            return true;
        }

        /// <summary>
        /// Whoever hit him, except a gate. And any hero, unless that would give him away in brush or call the minions around that hero. Of those only the ones he sees count, or his keeping still would tell of the others. Where a hostile gate
        /// reaches, no hero at all: it would turn on him.
        /// </summary>
        private static bool MayHitBack(WorldState world, TickData tick, HeroState hero, in UnitInfo unit)
        {
            bool hasHitHim = hero.HurtById == unit.Id && world.Tick - hero.HurtTick <= RememberTicks;
            if (!unit.IsHero) return hasHitHim && !unit.IsStructure;
            foreach (var structure in world.Structures)
                if (structure.IsAlive && structure.Team != hero.Team && Ranges.InRange(hero.Position, structure.Place, LaneNumbers.Of(structure.Kind).ReachMm)) return false;
            if (hasHitHim) return true;
            if (tick.Sight.RevealEnd(hero.Position, world.Tick, 0) != 0) return false; // he stands in brush
            foreach (var minion in world.Minions)
                if (minion.IsAlive && minion.Team != hero.Team && Ranges.InRange(minion.Place, unit.Place, LaneNumbers.HelpMm)
                    && TeamSight.Sees(world, tick.Sight, hero.Team, minion.Place)) return false;
            return true;
        }
    }
}
