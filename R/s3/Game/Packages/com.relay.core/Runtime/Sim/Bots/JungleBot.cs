using System;

namespace Relay.Sim
{
    /// <summary>
    /// A bot in the jungle that is not hurt. It goes round: camps 1, 2 and 3, the nearest threatened lane, the Smith, and
    /// again. A step with nothing to do is skipped at once.
    /// </summary>
    public static class JungleBot
    {
        /// <summary>This near to the home of a camp, and still no camp in sight: it is not there.</summary>
        public const int ArrivedMm = 2_000;

        /// <summary>A lane is threatened by an enemy hero or minion this near to a standing own gate or core.</summary>
        public const int ThreatMm = 14_000;

        /// <summary>The longest help for a lane, the way there included. Otherwise a lost lane would end the round.</summary>
        public const int HelpTicks = 15 * Simulation.TicksPerSecond;

        private const int Camps = 3, Steps = 5;

        internal static BotWish Think(int tick, BotView view, ref BotStep step, ref int helpUntil)
        {
            if (view.Camps.Count != Camps) throw new ArgumentException("A jungle bot needs its three camps.", nameof(view));
            for (int i = 0; i < Camps; i++)
                if ((int)view.Camps[i].Kind != i + 1) throw new ArgumentException("Camps come in the order 1, 2, 3.", nameof(view));

            for (int i = 0; i < Steps; i++)
            {
                if (Try(tick, view, step, helpUntil) is BotWish wish) return wish;
                step = (BotStep)(((int)step + 1) % Steps);
                helpUntil = step == BotStep.Lane ? tick + HelpTicks : 0;
            }
            // Nothing to do anywhere: wait where the next round starts.
            step = BotStep.Camp1;
            helpUntil = 0;
            return BotWish.Walk(view.Camps[0].Home);
        }

        /// <summary>Null when there is nothing to do.</summary>
        private static BotWish? Try(int tick, BotView view, BotStep step, int helpUntil)
        {
            switch (step)
            {
                case BotStep.Lane: return tick < helpUntil ? Help(view) : null;
                case BotStep.Boss: return Contest(view);
                default: return Clear(view, view.Camps[(int)step]);
            }
        }

        private static BotWish? Clear(BotView view, BotCamp camp)
        {
            if (camp.SeenId != EntityIds.None) return BotWish.Attack(camp.SeenId);
            // "Unknown" is worth a look. Nobody else would ever find out that it is back.
            bool mayBeThere = camp.Timer == CampTimerKind.Standing || camp.Timer == CampTimerKind.Unknown;
            if (!mayBeThere || Ranges.InRange(view.Place, camp.Home, ArrivedMm)) return null;
            return BotWish.Walk(camp.Home);
        }

        private static BotWish? Help(BotView view)
        {
            var threat = view.Nearest(u => u.Team != view.Team && !LaneNumbers.IsStructure(u.Kind)
                && view.Count(u.Place, ThreatMm, own => own.Team == view.Team && LaneNumbers.IsStructure(own.Kind)) > 0);
            return threat.HasValue ? BotWish.Attack(threat.Value.Id) : (BotWish?)null;
        }

        /// <summary>Enemy heroes in the pit first: only their damage and ours decide who gets to claim.</summary>
        private static BotWish? Contest(BotView view)
        {
            if (view.Boss == BotBoss.Away) return null;
            var rival = view.Nearest(u => u.Team != view.Team && u.Kind == UnitKind.Hero
                && Ranges.InRange(SmithState.Place, u.Place, SmithState.PitRadiusMm));
            if (rival.HasValue) return BotWish.Attack(rival.Value.Id);
            if (!Ranges.InRange(SmithState.Place, view.Place, SmithState.ClaimReachMm)) return BotWish.Walk(SmithState.Place);
            return view.Boss == BotBoss.Kneeling ? BotWish.Claim() : default(BotWish);
        }
    }
}
