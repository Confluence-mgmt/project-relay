using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>One spec: a name, what it does to the sheet, and other amounts for its buttons. Never changes. What it does in a fight is in
    /// <see cref="SpecRules"/>.</summary>
    public sealed class SpecDef
    {
        private readonly AbilityAmount[] _amounts;

        internal SpecDef(SpecId id, string name, HeroStats hero, ChoiceSide side, UpgradeId left, UpgradeId right, StatSource stats, params AbilityAmount[] amounts)
        {
            Id = id;
            Name = name;
            Hero = hero;
            Side = side;
            LeftUpgrade = left;
            RightUpgrade = right;
            Stats = stats;
            _amounts = amounts;
        }

        public SpecId Id { get; }

        /// <summary>As it stands on the card. <see cref="ItemBuild.Spec"/> uses the same.</summary>
        public string Name { get; }

        public HeroStats Hero { get; }

        /// <summary>Left is taken when nobody picks. That is the one that works alone.</summary>
        public ChoiceSide Side { get; }

        public UpgradeId LeftUpgrade { get; }
        public UpgradeId RightUpgrade { get; }

        /// <summary>For the sheet. It is no item.</summary>
        public StatSource Stats { get; }

        /// <summary>The amounts that are not as <see cref="HeroStats"/> has them.</summary>
        public IReadOnlyList<AbilityAmount> Amounts => _amounts;

        /// <summary>Whether he heals himself or others with it. Then a healing cut is an answer, for <see cref="EnemyLook"/>.</summary>
        public bool Heals => Id == SpecId.Warrior || Id == SpecId.Healer;
    }

    /// <summary>
    /// What the choices of T-043 mean for each hero, and when. <see cref="ChoiceState"/> stays as it is: it knows two sides and two moments. Two
    /// things are new here: a pick works only from its deadline on, and until then only the own team knows it.
    /// </summary>
    public static class SpecChoice
    {
        /// <param name="active"><see cref="SeatChoices.Active"/>.</param>
        public static HeroSpec Of(HeroStats hero, ChoiceNode? active)
        {
            if (!(active is ChoiceNode node)) return default;
            if (!node.IsKnown) throw new ArgumentOutOfRangeException(nameof(active));
            var spec = SpecTable.Of(hero, node.Branch);
            return new HeroSpec(spec.Id, node.Upgrade == null ? UpgradeId.None : node.Upgrade == ChoiceSide.Left ? spec.LeftUpgrade : spec.RightUpgrade);
        }

        /// <summary>The way back: which node of the tree this is. Null for the plain hero.</summary>
        public static ChoiceNode? NodeOf(HeroSpec spec)
        {
            if (spec.Spec == SpecId.None) return null;
            var def = SpecTable.Of(spec.Spec);
            return new ChoiceNode(def.Side, spec.Upgrade == UpgradeId.None ? (ChoiceSide?)null : spec.Upgrade == def.LeftUpgrade ? ChoiceSide.Left : ChoiceSide.Right);
        }

        /// <summary>
        /// In place of <see cref="ChoiceState.Apply"/>: nothing begins before 2:15 and 6:15, so all six change at one moment. Otherwise it would
        /// pay to wait and see.
        /// </summary>
        public static ChoiceTurn Apply(ChoiceState state, int tick, int seat, bool isCasting) =>
            state.Of(seat).Picked is ChoiceNode picked && tick >= ChoiceClock.DeadlineTick(picked.Tier)
                ? state.Apply(seat, isCasting)
                : new ChoiceTurn(state, Array.Empty<ChoiceEvent>());

        /// <summary>
        /// What this team may know of a pick on this tick: its own at once, one of the enemy from the deadline of that choice on. Everything
        /// that goes to a client has to go through here, also <see cref="ChoiceEventKind.Picked"/>, which the enemy never gets.
        /// </summary>
        public static ChoiceNode? KnownTo(Team viewer, ChoiceState state, int tick, int seat)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            if (!(state.Of(seat).Picked is ChoiceNode picked)) return null;
            if (Crossroads.TeamOf(seat) == viewer || tick >= ChoiceClock.DeadlineTick(picked.Tier)) return picked;
            // The upgrade is still secret. The spec it belongs to is not, once its own time was up.
            return picked.Tier == ChoiceTier.Upgrade && tick >= ChoiceClock.DeadlineTick(ChoiceTier.Branch) ? new ChoiceNode(picked.Branch) : (ChoiceNode?)null;
        }
    }
}
