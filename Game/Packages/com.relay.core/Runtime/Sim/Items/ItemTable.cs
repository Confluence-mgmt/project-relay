using System;
using System.Collections.Generic;
using static Relay.Sim.ItemId;
using static Relay.Sim.StatKind;

namespace Relay.Sim
{
    /// <summary>
    /// Every number of docs/design/ITEMS.md, and nothing else: prices, items, what the passives do, and what to buy. The rules are in
    /// <see cref="HeroBag"/>, <see cref="ShopAdvice"/> and <see cref="PassiveRules"/>. T-095 may still move numbers and items: then only this
    /// file and the worked examples in the tests change. Times are ticks, 30 a second. "Bp" is a share, where 10,000 is 100%.
    /// </summary>
    public static class ItemTable
    {
        // ---- the shop ----------------------------------------------------------------------------------------------------------------

        public const int StartGold = 200;
        public const int PartPrice = 200, BootsPrice = 400, FullPrice = 800;

        /// <summary>What a sale pays, of the price without parts, rounded down.</summary>
        public const int SaleBp = 7_000;

        /// <summary>The first is for boots and Sandals, the others for everything else.</summary>
        public const int SlotCount = 6;

        public const int BootsSlot = 0;

        /// <summary>From the middle of the hero to the middle of his fountain, the edge included.</summary>
        public const int ShopRadiusMm = FountainRules.RadiusMm;

        // ---- the passives ------------------------------------------------------------------------------------------------------------

        public const int GrudgeMostStacks = 5, GrudgeTicks = 120;
        internal static readonly StatSource Grudge = new StatSource(isItem: false, new StatBonus(AttackDamage, 2));

        public const int AnswerTicks = 120, AnswerOfHealthBp = 800;

        public const int UnfallenBelowBp = 3_500, UnfallenOfHealthBp = 1_200, UnfallenTicks = 90, UnfallenAgainTicks = 1_800;

        public const int StingDamage = 8, StingOfArmorBp = 1_000;

        public const int HushBp = 4_000, HushAgainTicks = 300;

        public const int SlowBloodAfterTicks = 150, SlowBloodEveryTicks = 30, SlowBloodOfHealthBp = 200;

        public const int OathBp = 600, OathRangeMm = 6_000;

        public const int StormMostStacks = 5, StormTicks = 90;
        internal static readonly StatSource Storm = new StatSource(isItem: false, new StatBonus(AttackSpeed, 400));

        public const int DeadEyeCritBp = 23_000;

        public const int OverflowOfHealthBp = 1_000, OverflowTicks = 150;

        public const int GiantfellerStepHealth = 75, GiantfellerStepBp = 100, GiantfellerMostBp = 800;

        public const int AmbushAfterTicks = 240, AmbushDamage = 30, AmbushOfAttackBp = 2_000;

        public const int NightstepSpeedBp = 2_500, NightstepTicks = 60;

        /// <summary>For Sting, Rust and Ash. How much it cuts is <see cref="StatTable.HealingCutBp"/>.</summary>
        public const int HealingCutTicks = 90;

        public const int CindersOfHealthBp = 200, CindersTicks = 60, CindersEveryTicks = 30;

        public const int FrostSlowBp = 2_000, FrostTicks = 30;

        public const int KindnessSpeedBp = 1_500, KindnessTicks = 45;

        public const int PactBp = 1_200, PactRangeMm = 8_000;

        // ---- parts, boots, items -----------------------------------------------------------------------------------------------------

        // Parts alone are weak on purpose: about half of what they cost. Finishing an item is the jump.
        public static readonly IReadOnlyList<ItemDef> All = new[]
        {
            Part(IronSpike, "Iron Spike", Plus(AttackDamage, 6)),
            Part(GlowShard, "Glow Shard", Plus(AbilityPower, 11)),
            Part(HeartStone, "Heart Stone", Plus(Health, 45)),
            Part(PlateScrap, "Plate Scrap", Plus(Armor, 7)),
            Part(WovenCharm, "Woven Charm", Plus(MagicResist, 7)),
            Part(Sandals, "Sandals", Plus(MoveSpeed, 200)),
            Part(GlassBead, "Glass Bead", Plus(CritChance, 800)),
            Part(SandGlass, "Sand Glass", Plus(Haste, 5)),
            Part(LeechTooth, "Leech Tooth", Plus(Lifesteal, 400)),
            Part(FineNeedle, "Fine Needle", Plus(Lethality, 8)),
            Part(QuickString, "Quick String", Plus(AttackSpeed, 800)),

            Boots(IronSoles, "Iron Soles", Plus(MoveSpeed, 400), Plus(Armor, 12)),
            Boots(StillSoles, "Still Soles", Plus(MoveSpeed, 400), Plus(MagicResist, 12), Plus(Tenacity, 2_000)),
            Boots(QuickSoles, "Quick Soles", Plus(MoveSpeed, 400), Plus(AttackSpeed, 1_400)),
            Boots(ClearSoles, "Clear Soles", Plus(MoveSpeed, 400), Plus(Haste, 8)),

            Full(Grudgebearer, "Grudgebearer", ItemRole.Fighter, ItemPassive.Grudge, IronSpike, HeartStone, Plus(AttackDamage, 14), Plus(Health, 100)),
            Full(Counterweight, "Counterweight", ItemRole.Fighter, ItemPassive.Answer, IronSpike, SandGlass, Plus(AttackDamage, 20), Plus(Haste, 8)),
            Full(UnfallenSash, "Unfallen Sash", ItemRole.Fighter, ItemPassive.Unfallen, HeartStone, IronSpike, Plus(Health, 100), Plus(AttackDamage, 14)),

            Full(NettleMail, "Nettle Mail", ItemRole.Tank, ItemPassive.Sting, PlateScrap, HeartStone, Plus(Armor, 20), Plus(Health, 80)),
            Full(Hushcloak, "Hushcloak", ItemRole.Tank, ItemPassive.Hush, WovenCharm, HeartStone, Plus(MagicResist, 26), Plus(Health, 110)),
            Full(Slowheart, "Slowheart", ItemRole.Tank, ItemPassive.SlowBlood, HeartStone, HeartStone, Plus(Health, 300)),
            Full(OathBanner, "Oath Banner", ItemRole.Tank, ItemPassive.Oath, PlateScrap, WovenCharm, Plus(Armor, 16), Plus(MagicResist, 16), Plus(Haste, 8)),

            Full(Stormstring, "Stormstring", ItemRole.Marksman, ItemPassive.Storm, QuickString, IronSpike, Plus(AttackSpeed, 1_800), Plus(AttackDamage, 10)),
            Full(DeadEye, "Dead Eye", ItemRole.Marksman, ItemPassive.DeadEye, GlassBead, IronSpike, Plus(CritChance, 2_500), Plus(AttackDamage, 12)),
            Full(RedThread, "Red Thread", ItemRole.Marksman, ItemPassive.Overflow, LeechTooth, IronSpike, Plus(Lifesteal, 1_000), Plus(AttackDamage, 20)),
            Full(Giantfeller, "Giantfeller", ItemRole.Marksman, ItemPassive.Giantfeller, IronSpike, FineNeedle, Plus(AttackDamage, 18), Plus(ArmorPenetration, 2_500)),

            Full(AmbushersKnife, "Ambusher's Knife", ItemRole.Assassin, ItemPassive.Ambush, FineNeedle, IronSpike, Plus(Lethality, 12), Plus(AttackDamage, 15)),
            Full(NightstepCloak, "Nightstep Cloak", ItemRole.Assassin, ItemPassive.Nightstep, IronSpike, SandGlass, Plus(AttackDamage, 22), Plus(Haste, 10)),
            Full(Rustfang, "Rustfang", ItemRole.Assassin, ItemPassive.Rust, IronSpike, HeartStone, Plus(AttackDamage, 18), Plus(Health, 100)),

            Full(Cinderbook, "Cinderbook", ItemRole.Mage, ItemPassive.Cinders, GlowShard, GlowShard, Plus(AbilityPower, 50)),
            Full(HollowStar, "Hollow Star", ItemRole.Mage, ItemPassive.None, GlowShard, GlowShard, Plus(AbilityPower, 34), Plus(MagicPenetration, 3_000)),
            Full(Frostglass, "Frostglass", ItemRole.Mage, ItemPassive.Frost, GlowShard, HeartStone, Plus(AbilityPower, 34), Plus(Health, 100)),
            Full(AshVeil, "Ash Veil", ItemRole.Mage, ItemPassive.Ash, GlowShard, SandGlass, Plus(AbilityPower, 38), Plus(Haste, 10)),

            // The 20% stronger heals and shields of Kindness are a stat, so they stand here.
            Full(KindLantern, "Kind Lantern", ItemRole.Support, ItemPassive.Kindness, GlowShard, SandGlass, Plus(AbilityPower, 34), Plus(Haste, 8), Plus(HealPower, 2_000)),
            Full(Pactstone, "Pactstone", ItemRole.Support, ItemPassive.Pact, HeartStone, PlateScrap, Plus(Health, 100), Plus(Armor, 12), Plus(Haste, 8)),
        };

        // ---- what to buy -------------------------------------------------------------------------------------------------------------

        /// <summary>Armor from items that makes somebody worth an answer.</summary>
        public const int MuchArmor = 40;

        /// <summary>Two for each hero, that of the left spec first.</summary>
        public static readonly IReadOnlyList<ItemBuild> Builds = new[]
        {
            new ItemBuild(StatTable.Jinwoo, "Iron Body", SwapWhen.OneIsMage, Hushcloak, 3, UnfallenSash, IronSoles, NettleMail, Grudgebearer, Hushcloak, Slowheart),
            new ItemBuild(StatTable.Jinwoo, "Killing Blow", SwapWhen.TwoWearArmor, Giantfeller, 3, AmbushersKnife, ClearSoles, DeadEye, NightstepCloak, Giantfeller, UnfallenSash),
            new ItemBuild(StatTable.Braum, "Warrior", SwapWhen.OneHeals, Rustfang, 3, UnfallenSash, ClearSoles, Grudgebearer, Rustfang, Counterweight, NettleMail),
            new ItemBuild(StatTable.Braum, "Vanguard", SwapWhen.OneIsMageAndNoneHeals, Hushcloak, 1, NettleMail, IronSoles, Slowheart, Hushcloak, OathBanner, Pactstone),
            new ItemBuild(StatTable.Kite, "Hunter", SwapWhen.TwoWearArmor, Giantfeller, 3, Stormstring, QuickSoles, DeadEye, RedThread, Giantfeller, UnfallenSash),
            new ItemBuild(StatTable.Kite, "Longbow", SwapWhen.OnlyHeKnows, UnfallenSash, 3, DeadEye, QuickSoles, Giantfeller, Stormstring, RedThread, UnfallenSash),
            new ItemBuild(StatTable.Sable, "Flood", SwapWhen.Never, None, 0, Cinderbook, ClearSoles, Frostglass, AshVeil, HollowStar, KindLantern),
            new ItemBuild(StatTable.Sable, "Lance", SwapWhen.Never, None, 0, AshVeil, ClearSoles, HollowStar, Cinderbook, Frostglass, UnfallenSash),
            new ItemBuild(StatTable.Vex, "Hit and Run", SwapWhen.Never, None, 0, NightstepCloak, ClearSoles, AmbushersKnife, Giantfeller, Rustfang, DeadEye),
            new ItemBuild(StatTable.Vex, "Executioner", SwapWhen.Never, None, 0, AmbushersKnife, ClearSoles, NightstepCloak, Giantfeller, UnfallenSash, DeadEye),
            new ItemBuild(StatTable.Mira, "Battlemage", SwapWhen.Never, None, 0, Cinderbook, ClearSoles, AshVeil, HollowStar, Frostglass, UnfallenSash),
            new ItemBuild(StatTable.Mira, "Healer", SwapWhen.Never, None, 0, KindLantern, ClearSoles, OathBanner, Frostglass, Pactstone, AshVeil),
        };

        // ------------------------------------------------------------------------------------------------------------------------------

        private static readonly ItemDef?[] ById = Indexed();

        public static bool Exists(ItemId id) => id > None && (int)id < ById.Length && ById[(int)id] != null;

        public static ItemDef Of(ItemId id) => Exists(id) ? ById[(int)id]! : throw new ArgumentOutOfRangeException(nameof(id));

        private static ItemDef?[] Indexed()
        {
            int most = 0;
            foreach (var item in All) most = Math.Max(most, (int)item.Id);
            var byId = new ItemDef?[most + 1];
            foreach (var item in All)
            {
                if (byId[(int)item.Id] != null) throw new InvalidOperationException($"{item.Id} is there twice.");
                byId[(int)item.Id] = item;
            }
            return byId;
        }

        private static StatBonus Plus(StatKind stat, int amount) => new StatBonus(stat, amount);

        private static ItemDef Part(ItemId id, string name, params StatBonus[] stats) =>
            new ItemDef(id, name, ItemKind.Part, PartPrice, ItemRole.None, ItemPassive.None, Array.Empty<ItemId>(), stats);

        private static ItemDef Boots(ItemId id, string name, params StatBonus[] stats) =>
            new ItemDef(id, name, ItemKind.Boots, BootsPrice, ItemRole.None, ItemPassive.None, new[] { Sandals }, stats);

        private static ItemDef Full(ItemId id, string name, ItemRole role, ItemPassive passive, ItemId first, ItemId second, params StatBonus[] stats) =>
            new ItemDef(id, name, ItemKind.Full, FullPrice, role, passive, new[] { first, second }, stats);
    }
}
