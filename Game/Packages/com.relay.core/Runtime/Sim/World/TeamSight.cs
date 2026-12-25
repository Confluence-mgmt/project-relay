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
        public static bool Sees(WorldState world, SightMap sight, Team team, Vec2 place, bool isRevealed = false, int fallenHeroId = EntityIds.None) =>
            Sees(world, sight, team, place, isRevealed, fallenHeroId, world.Ramparts);

        /// <summary>The same about a rampart or its seam: a team sees it with its middle or one of its ends. Others hide it as they hide a hero, itself it does not.</summary>
        public static bool Sees(WorldState world, SightMap sight, Team team, Rampart rampart)
        {
            if (rampart.Team == team) return true;
            var others = OthersThan(world, rampart);
            foreach (int along in PointsOf(rampart))
                if (Sees(world, sight, team, rampart.At(along, 0), true, EntityIds.None, others)) return true;
            return false;
        }

        /// <summary>What one viewer sees, with the ramparts that are up in his way (ruling R13).</summary>
        public static bool CanSee(WorldState world, SightMap sight, Viewer viewer, Vec2 place, bool isRevealed) => CanSee(world, sight, viewer, place, isRevealed, world.Ramparts);

        /// <summary>The same about a rampart or its seam.</summary>
        public static bool CanSee(WorldState world, SightMap sight, Viewer viewer, Rampart rampart)
        {
            var others = OthersThan(world, rampart);
            foreach (int along in PointsOf(rampart))
                if (CanSee(world, sight, viewer, rampart.At(along, 0), true, others)) return true;
            return false;
        }

        /// <summary>
        /// The same about an area on the ground. A team sees it when it sees one part of it, and always when one of its heroes stands in it: brush and walls hide
        /// people, but never what is about to hurt someone.
        /// </summary>
        public static bool Sees(WorldState world, SightMap sight, Team team, in GroundArea area)
        {
            if (area.Team == team) return true;
            foreach (var hero in world.Heroes)
                if (hero.Team == team && hero.IsAlive && area.Contains(hero.Position)) return true;
            foreach (var place in PointsOf(area))
                if (Sees(world, sight, team, place, isRevealed: true)) return true;
            return false;
        }

        /// <summary>A strip along its middle, a circle in its middle and at four places on its edge.</summary>
        private static Vec2[] PointsOf(in GroundArea area)
        {
            if (area.Def.IsStrip) return new[] { area.Place, area.Place + area.Aim.Offset(area.Def.LengthMm / 2), area.Place + area.Aim.Offset(area.Def.LengthMm) };
            int far = area.Def.RadiusMm;
            return new[] { area.Place, area.Place + new Vec2(far, 0), area.Place + new Vec2(-far, 0), area.Place + new Vec2(0, far), area.Place + new Vec2(0, -far) };
        }

        private static int[] PointsOf(in Rampart rampart) => new[] { 0, rampart.LengthMm / 2, -rampart.LengthMm / 2 };

        private static Rampart[] OthersThan(WorldState world, Rampart rampart) => world.Ramparts.Length == 1 ? System.Array.Empty<Rampart>()
            : System.Array.FindAll(world.Ramparts, r => r.CastId != rampart.CastId || r.Place != rampart.Place);

        private static bool CanSee(WorldState world, SightMap sight, Viewer viewer, Vec2 place, bool isRevealed, Rampart[] ramparts)
        {
            if (!sight.CanSee(viewer, place, isRevealed)) return false;
            foreach (var rampart in ramparts)
                if (rampart.IsUp(world.Tick) && rampart.Touches(viewer.Position, place, out _)) return false;
            return true;
        }

        private static bool Sees(WorldState world, SightMap sight, Team team, Vec2 place, bool isRevealed, int fallenHeroId, Rampart[] ramparts)
        {
            foreach (var hero in world.Heroes)
            {
                if (hero.Team != team || (!hero.IsAlive && hero.EntityId != fallenHeroId)) continue;
                if (CanSee(world, sight, new Viewer(hero.Position, Vision.HeroRadiusMm), place, isRevealed, ramparts)) return true;
            }
            var structures = world.Structures;
            for (int i = 0; i < structures.Length; i++)
            {
                if (structures[i].Team != team || !structures[i].IsAlive) continue;
                if (CanSee(world, sight, new Viewer(structures[i].Place, Vision.StructureRadiusMm), place, isRevealed, ramparts)) return true;
            }
            var minions = world.Minions;
            for (int i = 0; i < minions.Length; i++)
            {
                if (minions[i].Team != team || !minions[i].IsAlive) continue;
                if (CanSee(world, sight, new Viewer(minions[i].Place, Vision.MinionRadiusMm), place, isRevealed, ramparts)) return true;
            }
            return false;
        }

        /// <summary>The same about a unit. A team always sees its own, and everyone sees structures, because they never move.</summary>
        public static bool Sees(WorldState world, SightMap sight, Team team, in UnitInfo unit, int fallenHeroId = EntityIds.None) =>
            unit.Team == team || unit.IsStructure
            || Sees(world, sight, team, unit.Place, Vision.IsRevealed(unit.BrushRevealEndTick, world.Tick), fallenHeroId);
    }
}
