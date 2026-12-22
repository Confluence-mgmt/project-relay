namespace Relay.Sim
{
    /// <summary>
    /// Who sees for a team (SPEC section 06): its living heroes, standing structures and living minions, each with its own radius.
    /// Everything that asks whether a team sees something asks here: shots, lanes, camp timers, bots, and what a client may be sent.
    /// </summary>
    public static class TeamSight
    {
        /// <summary>True when this team sees a place with someone in it who is not its own.</summary>
        /// <param name="sight">The walls and brush, <see cref="TickData.Sight"/>.</param>
        /// <param name="isRevealed">He attacked from brush lately, see <see cref="Vision.IsRevealed"/>.</param>
        /// <param name="fallenHeroId">This hero of the team sees even when he is dead (ruling R35).</param>
        public static bool Sees(WorldState world, SightMap sight, Team team, Vec2 place, bool isRevealed = false, int fallenHeroId = EntityIds.None)
        {
            foreach (var hero in world.Heroes)
            {
                if (hero.Team != team || (!hero.IsAlive && hero.EntityId != fallenHeroId)) continue;
                if (sight.CanSee(new Viewer(hero.Position, Vision.HeroRadiusMm), place, isRevealed)) return true;
            }
            var structures = world.Structures;
            for (int i = 0; i < structures.Length; i++)
            {
                if (structures[i].Team != team || !structures[i].IsAlive) continue;
                if (sight.CanSee(new Viewer(structures[i].Place, Vision.StructureRadiusMm), place, isRevealed)) return true;
            }
            var minions = world.Minions;
            for (int i = 0; i < minions.Length; i++)
            {
                if (minions[i].Team != team || !minions[i].IsAlive) continue;
                if (sight.CanSee(new Viewer(minions[i].Place, Vision.MinionRadiusMm), place, isRevealed)) return true;
            }
            return false;
        }

        /// <summary>The same about a unit. A team always sees its own, and everyone sees structures, because they never move.</summary>
        public static bool Sees(WorldState world, SightMap sight, Team team, in UnitInfo unit, int fallenHeroId = EntityIds.None) =>
            unit.Team == team || unit.IsStructure
            || Sees(world, sight, team, unit.Place, Vision.IsRevealed(unit.BrushRevealEndTick, world.Tick), fallenHeroId);
    }
}
