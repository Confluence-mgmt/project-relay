namespace Relay.Sim
{
    /// <summary>A bot on a road that is not hurt: a last hit if that is safe, otherwise along with its wave.</summary>
    public static class LaneBot
    {
        /// <summary>From the bot to a minion it goes for.</summary>
        public const int LookMm = LaneNumbers.LookMm;

        /// <summary>Around that minion. Not more enemy heroes than own ones may be in here, the bot counts as one.</summary>
        public const int SafeMm = 8_000;

        internal static BotWish Think(BotView view, SmithLane lane)
        {
            var prey = view.Nearest(u => u.Team != view.Team && LaneNumbers.IsMinion(u.Kind) && u.Hp <= view.BasicDamage
                && Ranges.InRange(view.Place, u.Place, LookMm) && IsSafe(view, u.Place));
            if (prey.HasValue) return BotWish.Attack(prey.Value.Id);

            // Without a wave it waits at home for the next one.
            var wave = view.Nearest(u => u.Team == view.Team && u.Lane == lane);
            return BotWish.Walk(wave?.Place ?? view.Home);
        }

        private static bool IsSafe(BotView view, Vec2 place)
        {
            int enemies = view.Count(place, SafeMm, u => u.Kind == UnitKind.Hero && u.Team != view.Team);
            int friends = view.Count(place, SafeMm, u => u.Kind == UnitKind.Hero && u.Team == view.Team);
            if (enemies > friends + 1) return false;

            // A gate or core shoots minions first, so an own minion in its reach keeps the bot safe.
            foreach (var unit in view.Units)
            {
                if (unit.Team == view.Team || !LaneNumbers.IsStructure(unit.Kind)) continue;
                int reach = LaneNumbers.Of(unit.Kind).ReachMm;
                if (Ranges.InRange(unit.Place, place, reach)
                    && view.Count(unit.Place, reach, u => u.Team == view.Team && LaneNumbers.IsMinion(u.Kind)) == 0) return false;
            }
            return true;
        }
    }
}
