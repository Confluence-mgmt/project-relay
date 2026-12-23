using System;
using System.Collections.Generic;
using System.Text;
using Relay.Sim;
using static Relay.Sim.ItemTable;

namespace Relay.Game
{
    /// <summary>The words of the shop. Every number in them comes from the rules, so they cannot say something else than what happens.</summary>
    public static class ShopText
    {
        private const int CutBp = StatTable.FullBp - StatTable.HealingCutBp; // the table has what is left

        // One stack. The rules keep these two to themselves, so a test compares them.
        public const int GrudgeDamage = 2, StormBp = 400;

        /// <summary>In the order of <see cref="StatKind"/>.</summary>
        public static readonly StatKind[] Stats = (StatKind[])Enum.GetValues(typeof(StatKind));

        /// <summary>The stats that a part gives. By these one can look for items.</summary>
        public static readonly StatKind[] Chips =
        {
            StatKind.AttackDamage, StatKind.AbilityPower, StatKind.Health, StatKind.Armor, StatKind.MagicResist, StatKind.AttackSpeed,
            StatKind.Haste, StatKind.CritChance, StatKind.Lifesteal, StatKind.Lethality, StatKind.MoveSpeed,
        };

        public static string NameOf(StatKind stat) => stat switch
        {
            StatKind.Health => "health",
            StatKind.Armor => "armor",
            StatKind.MagicResist => "magic resist",
            StatKind.AttackDamage => "attack damage",
            StatKind.AbilityPower => "ability power",
            StatKind.AttackSpeed => "attack speed",
            StatKind.Haste => "ability haste",
            StatKind.CritChance => "crit chance",
            StatKind.Lifesteal => "lifesteal",
            StatKind.Lethality => "lethality",
            StatKind.ArmorPenetration => "armor penetration",
            StatKind.MagicPenetration => "magic penetration",
            StatKind.MoveSpeed => "move speed",
            StatKind.Tenacity => "tenacity",
            StatKind.HealPower => "healing power",
            _ => $"{stat}",
        };

        /// <summary>For the sheet, where the place is narrow.</summary>
        public static string ShortNameOf(StatKind stat) => stat switch
        {
            StatKind.Health => "Health",
            StatKind.Armor => "Armor",
            StatKind.MagicResist => "Resist",
            StatKind.AttackDamage => "Attack",
            StatKind.AbilityPower => "Power",
            StatKind.AttackSpeed => "Attacks/s",
            StatKind.Haste => "Haste",
            StatKind.CritChance => "Crit",
            StatKind.Lifesteal => "Lifesteal",
            StatKind.Lethality => "Lethality",
            StatKind.ArmorPenetration => "Armor pen.",
            StatKind.MagicPenetration => "Magic pen.",
            StatKind.MoveSpeed => "Speed m/s",
            StatKind.Tenacity => "Tenacity",
            StatKind.HealPower => "Healing",
            _ => $"{stat}",
        };

        private static bool IsShare(StatKind stat) => stat == StatKind.AttackSpeed || stat == StatKind.CritChance || stat == StatKind.Lifesteal || stat == StatKind.ArmorPenetration
            || stat == StatKind.MagicPenetration || stat == StatKind.Tenacity || stat == StatKind.HealPower;

        /// <summary>What an item gives: "14 attack damage", "18% attack speed", "0.4 m/s move speed".</summary>
        public static string Of(StatBonus bonus) => $"{Amount(bonus)} {NameOf(bonus.Stat)}";

        private static string Amount(StatBonus bonus) => IsShare(bonus.Stat) ? Percent(bonus.Amount) : bonus.Stat == StatKind.MoveSpeed ? $"{Plain(bonus.Amount / 1000f)} m/s" : $"{bonus.Amount}";

        /// <summary>A number of his sheet. Attack speed as attacks a second, because that is what one sees.</summary>
        public static string ValueOf(StatKind stat, StatSheet sheet) => stat == StatKind.AttackSpeed ? Fixed(100.0 * Simulation.TicksPerSecond / StatFormulas.BasicHundredths(sheet.Hero.BasicHundredths, sheet[stat]), 2)
            : IsShare(stat) ? Percent(sheet[stat]) : stat == StatKind.MoveSpeed ? Fixed(sheet[stat] / 1000.0, 1) : $"{sheet[stat]}";

        private static string Percent(int bp) => $"{Plain(bp / 100f)}%";

        // Always with a point, whatever the language of the PC is.
        private static string Plain(float number) => number.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        private static string Fixed(double number, int digits) => number.ToString(digits == 1 ? "0.0" : "0.00", System.Globalization.CultureInfo.InvariantCulture);

        public static string NameOf(ItemRole role) => role == ItemRole.None ? "" : $"{role}";

        /// <summary>What it does besides its stats. Empty for nothing.</summary>
        public static string Of(ItemPassive passive) => passive switch
        {
            ItemPassive.Grudge => $"Each hit on a hero gives {GrudgeDamage} attack damage, up to {GrudgeMostStacks} times, for {Seconds(GrudgeTicks)}.",
            ItemPassive.Answer => $"Block a hero's hit, and your next physical hit on a hero within {Seconds(AnswerTicks)} takes {Percent(AnswerOfHealthBp)} of his whole health with it.",
            ItemPassive.Unfallen => $"Hurt below {Percent(UnfallenBelowBp)} health, you get a shield of {Percent(UnfallenOfHealthBp)} of your health for {Seconds(UnfallenTicks)}. Once in {Seconds(UnfallenAgainTicks)}.",
            ItemPassive.Sting => $"Whoever hits you with a basic takes {StingDamage} damage and {Percent(StingOfArmorBp)} of your armor from items, and heals {Percent(CutBp)} less for {Seconds(HealingCutTicks)}.",
            ItemPassive.Hush => $"The first ability of a hero that hits you does {Percent(HushBp)} less. Again after {Seconds(HushAgainTicks)} without one.",
            ItemPassive.SlowBlood => $"After {Seconds(SlowBloodAfterTicks)} in which you hit no hero and nothing hurts you, you heal {Percent(SlowBloodOfHealthBp)} of your health a second.",
            ItemPassive.Oath => $"You and friends within {OathRangeMm / 1000} m take {Percent(OathBp)} less damage. Two banners do not add up.",
            ItemPassive.Storm => $"Each basic on a hero gives {Percent(StormBp)} attack speed, up to {StormMostStacks} times, for {Seconds(StormTicks)}.",
            ItemPassive.DeadEye => $"Your crits do {Percent(DeadEyeCritBp)} damage instead of {Percent(StatTable.CritBp)}.",
            ItemPassive.Overflow => $"Healing over full becomes a shield, up to {Percent(OverflowOfHealthBp)} of your health, for {Seconds(OverflowTicks)}.",
            ItemPassive.Giantfeller => $"{Percent(GiantfellerStepBp)} more damage for each {GiantfellerStepHealth} health he has more than you, up to {Percent(GiantfellerMostBp)}.",
            ItemPassive.Ambush => $"Your first hit on a hero you have not hit for {Seconds(AmbushAfterTicks)} does {AmbushDamage} more, and {Percent(AmbushOfAttackBp)} of your attack damage.",
            ItemPassive.Nightstep => $"Have a part in a kill, and your E is ready and you run {Percent(NightstepSpeedBp)} faster for {Seconds(NightstepTicks)}.",
            ItemPassive.Rust => $"Your hits on heroes cut their healing by {Percent(CutBp)} for {Seconds(HealingCutTicks)}.",
            ItemPassive.Cinders => $"Your abilities burn a hero for {Percent(CindersOfHealthBp)} of his health over {Seconds(CindersTicks)}.",
            ItemPassive.Frost => $"Your abilities slow a hero by {Percent(FrostSlowBp)} for {Seconds(FrostTicks)}.",
            ItemPassive.Ash => $"Your abilities cut a hero's healing by {Percent(CutBp)} for {Seconds(HealingCutTicks)}.",
            ItemPassive.Kindness => $"Whoever gets a heal or a shield from you runs {Percent(KindnessSpeedBp)} faster for {Seconds(KindnessTicks)}.",
            ItemPassive.Pact => $"{Percent(PactBp)} of the damage that your nearest friend within {PactRangeMm / 1000} m takes goes to you instead.",
            _ => "",
        };

        private static string Seconds(int ticks) => $"{Plain(ticks / 30f)} s";

        /// <summary>When it is the right one, in a few words after "Good when" (docs/design/ITEMS.md). Empty for a part.</summary>
        public static string WhenToBuy(ItemId item) => item switch
        {
            ItemId.IronSoles => "they punch and shoot",
            ItemId.StillSoles => "they stun you, or have a mage",
            ItemId.QuickSoles => "you live from basics",
            ItemId.ClearSoles => "you live from abilities",
            ItemId.Grudgebearer => "you stay in the fight",
            ItemId.Counterweight => "you block well, or they have a tank",
            ItemId.UnfallenSash => "they finish you with one burst",
            ItemId.NettleMail => "they live from basics or lifesteal",
            ItemId.Hushcloak => "one big ability kills you",
            ItemId.Slowheart => "you go in, get out and go in again",
            ItemId.OathBanner => "your team fights together",
            ItemId.Stormstring => "you can shoot for long",
            ItemId.DeadEye => "damage comes first",
            ItemId.RedThread => "they poke you out of your lane",
            ItemId.Giantfeller => "two of them buy armor",
            ItemId.AmbushersKnife => "you come out of the brush",
            ItemId.NightstepCloak => "you want the second one too",
            ItemId.Rustfang => "they heal, and you hit",
            ItemId.Cinderbook => "they have much health",
            ItemId.HollowStar => "two of them buy magic resist",
            ItemId.Frostglass => "they run at you",
            ItemId.AshVeil => "they heal, and you cast",
            ItemId.KindLantern => "you heal",
            ItemId.Pactstone => "one friend carries the match",
            _ => "",
        };

        public static string Why(SwapWhen why) => why switch
        {
            SwapWhen.TwoWearArmor => "Two of them wear armor",
            SwapWhen.OneHeals => "One of them heals",
            SwapWhen.OneIsMage => "They have a mage",
            SwapWhen.OneIsMageAndNoneHeals => "They have a mage, and nobody heals",
            _ => "",
        };

        /// <summary>What stands in the way, and what to do about it.</summary>
        /// <param name="missing">Gold.</param>
        public static string Of(ShopRefusal why, int missing) => why switch
        {
            ShopRefusal.None => "",
            ShopRefusal.NotAtHome => $"Only at home. {KeyCaps.Of(GameAction.Recall)} takes you there",
            ShopRefusal.TooLittleGold => missing > 0 ? $"{missing} more gold" : "Too little gold",
            ShopRefusal.SlotsFull => "No free slot. Sell something",
            ShopRefusal.AlreadyOwned => "You have it",
            ShopRefusal.HasBoots => "Sell your boots first",
            ShopRefusal.NothingThere => "Nothing there",
            ShopRefusal.NothingToUndo => "Nothing to take back",
            _ => $"{why}",
        };

        /// <summary>Everything that a search looks through, in small letters.</summary>
        internal static string AllAbout(ItemDef item)
        {
            var all = new StringBuilder(item.Name).Append(' ').Append(NameOf(item.Role)).Append(item.Kind == ItemKind.Full ? "" : item.IsForFeet ? " boots shoes" : " part").Append(' ');
            IReadOnlyList<StatBonus> stats = item.Stats.Bonuses;
            for (int i = 0; i < stats.Count; i++) all.Append(NameOf(stats[i].Stat)).Append(' ').Append(OtherWordsFor(stats[i].Stat)).Append(' ');
            if (item.Heals) all.Append("heal ");
            if (item.Passive == ItemPassive.Sting || item.Passive == ItemPassive.Rust || item.Passive == ItemPassive.Ash) all.Append("heal cut ");
            return all.Append(Of(item.Passive)).Append(' ').Append(WhenToBuy(item.Id)).ToString().ToLowerInvariant();
        }

        // What a player of another game types.
        private static string OtherWordsFor(StatKind stat) => stat switch
        {
            StatKind.Health => "hp",
            StatKind.MagicResist => "mr",
            StatKind.AttackDamage => "ad",
            StatKind.AbilityPower => "ap",
            StatKind.AttackSpeed => "as",
            StatKind.Haste => "cooldown cdr",
            StatKind.CritChance => "critical",
            StatKind.Lifesteal => "vamp",
            StatKind.MoveSpeed => "ms",
            _ => "",
        };
    }
}
