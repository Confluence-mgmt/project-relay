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

        /// <summary>League's own. Every price in here is League's too, that of the item it is most like (ITEMS.md says which, and which of them we only remember).</summary>
        public const int StartGold = 500;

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

        // The last number before the parts is the price of the whole. What is left of it without the parts is the cost of putting them together.
        public static readonly IReadOnlyList<ItemDef> All = new[]
        {
            Part(IronSpike, "Iron Spike", 350, Plus(AttackDamage, 3)),
            Part(GlowShard, "Glow Shard", 400, Plus(AbilityPower, 6)),
            Part(HeartStone, "Heart Stone", 400, Plus(Health, 25)),
            Part(PlateScrap, "Plate Scrap", 300, Plus(Armor, 3)),
            Part(WovenCharm, "Woven Charm", 400, Plus(MagicResist, 4)),
            Part(Sandals, "Sandals", 300, Plus(MoveSpeed, 200)),
            Part(GlassBead, "Glass Bead", 600, Plus(CritChance, 1_000)),
            Part(SandGlass, "Sand Glass", 250, Plus(Haste, 2)),
            Middle(LeechTooth, "Leech Tooth", 900, From(IronSpike), Plus(Lifesteal, 400), Plus(AttackDamage, 5)),
            Middle(FineNeedle, "Fine Needle", 1_000, From(IronSpike, IronSpike), Plus(Lethality, 5), Plus(AttackDamage, 7)),
            Part(QuickString, "Quick String", 250, Plus(AttackSpeed, 400)),

            Middle(StoneMaul, "Stone Maul", 875, From(IronSpike), Plus(AttackDamage, 8)),
            Middle(GreatHeart, "Great Heart", 900, From(HeartStone), Plus(Health, 55)),
            Middle(RingCoat, "Ring Coat", 800, From(PlateScrap), Plus(Armor, 8)),
            Middle(WardedCloak, "Warded Cloak", 850, From(WovenCharm), Plus(MagicResist, 10)),
            Middle(SwornHammer, "Sworn Hammer", 1_050, From(IronSpike, IronSpike, SandGlass), Plus(AttackDamage, 7), Plus(Haste, 3)),
            Middle(RedAxe, "Red Axe", 1_100, From(IronSpike, HeartStone), Plus(AttackDamage, 6), Plus(Health, 35)),
            Middle(TallCandle, "Tall Candle", 850, From(GlowShard), Plus(AbilityPower, 13)),
            Middle(AshPage, "Ash Page", 850, From(GlowShard, SandGlass), Plus(AbilityPower, 9), Plus(Haste, 3)),
            Middle(TwinString, "Twin String", 700, From(QuickString, QuickString), Plus(AttackSpeed, 1_200)),

            Boots(IronSoles, "Iron Soles", 1_200, From(Sandals, PlateScrap), Plus(MoveSpeed, 400), Plus(Armor, 12)),
            Boots(StillSoles, "Still Soles", 1_250, From(Sandals, WovenCharm), Plus(MoveSpeed, 400), Plus(MagicResist, 12), Plus(Tenacity, 2_000)),
            Boots(QuickSoles, "Quick Soles", 1_100, From(Sandals, QuickString, QuickString), Plus(MoveSpeed, 400), Plus(AttackSpeed, 1_400)),
            Boots(ClearSoles, "Clear Soles", 900, From(Sandals, SandGlass), Plus(MoveSpeed, 400), Plus(Haste, 8)),

            Full(Grudgebearer, "Grudgebearer", 3_000, ItemRole.Fighter, ItemPassive.Grudge, From(RedAxe, IronSpike, IronSpike, HeartStone), Plus(AttackDamage, 14), Plus(Health, 100)),
            Full(Counterweight, "Counterweight", 3_100, ItemRole.Fighter, ItemPassive.Answer, From(SwornHammer, StoneMaul, IronSpike), Plus(AttackDamage, 21), Plus(Haste, 8)),
            Full(UnfallenSash, "Unfallen Sash", 3_200, ItemRole.Fighter, ItemPassive.Unfallen, From(RedAxe, StoneMaul, HeartStone), Plus(Health, 110), Plus(AttackDamage, 15)),

            Full(NettleMail, "Nettle Mail", 2_450, ItemRole.Tank, ItemPassive.Sting, From(RingCoat, PlateScrap, HeartStone, HeartStone), Plus(Armor, 17), Plus(Health, 65)),
            Full(Hushcloak, "Hushcloak", 2_900, ItemRole.Tank, ItemPassive.Hush, From(WardedCloak, WardedCloak, HeartStone), Plus(MagicResist, 25), Plus(Health, 105)),
            Full(Slowheart, "Slowheart", 3_100, ItemRole.Tank, ItemPassive.SlowBlood, From(GreatHeart, GreatHeart, HeartStone), Plus(Health, 310)),
            Full(OathBanner, "Oath Banner", 2_200, ItemRole.Tank, ItemPassive.Oath, From(RingCoat, WovenCharm, SandGlass), Plus(Armor, 12), Plus(MagicResist, 12), Plus(Haste, 6)),

            Full(Stormstring, "Stormstring", 3_000, ItemRole.Marksman, ItemPassive.Storm, From(TwinString, StoneMaul, QuickString), Plus(AttackSpeed, 1_800), Plus(AttackDamage, 10)),
            Full(DeadEye, "Dead Eye", 3_500, ItemRole.Marksman, ItemPassive.DeadEye, From(StoneMaul, StoneMaul, GlassBead), Plus(CritChance, 2_500), Plus(AttackDamage, 16)),
            Full(RedThread, "Red Thread", 3_400, ItemRole.Marksman, ItemPassive.Overflow, From(LeechTooth, StoneMaul, StoneMaul), Plus(Lifesteal, 1_000), Plus(AttackDamage, 21)),
            Full(Giantfeller, "Giantfeller", 3_300, ItemRole.Marksman, ItemPassive.Giantfeller, From(FineNeedle, StoneMaul, IronSpike), Plus(AttackDamage, 20), Plus(ArmorPenetration, 2_500)),

            Full(AmbushersKnife, "Ambusher's Knife", 2_800, ItemRole.Assassin, ItemPassive.Ambush, From(FineNeedle, IronSpike, IronSpike), Plus(Lethality, 11), Plus(AttackDamage, 14)),
            Full(NightstepCloak, "Nightstep Cloak", 3_000, ItemRole.Assassin, ItemPassive.Nightstep, From(SwornHammer, StoneMaul, IronSpike), Plus(AttackDamage, 22), Plus(Haste, 10)),
            Full(Rustfang, "Rustfang", 2_800, ItemRole.Assassin, ItemPassive.Rust, From(RedAxe, StoneMaul, HeartStone), Plus(AttackDamage, 17), Plus(Health, 95)),

            Full(Cinderbook, "Cinderbook", 3_000, ItemRole.Mage, ItemPassive.Cinders, From(TallCandle, TallCandle, GlowShard), Plus(AbilityPower, 50)),
            Full(HollowStar, "Hollow Star", 3_000, ItemRole.Mage, ItemPassive.None, From(TallCandle, GlowShard, GlowShard), Plus(AbilityPower, 34), Plus(MagicPenetration, 3_000)),
            Full(Frostglass, "Frostglass", 2_600, ItemRole.Mage, ItemPassive.Frost, From(TallCandle, GlowShard, HeartStone), Plus(AbilityPower, 30), Plus(Health, 85)),
            Full(AshVeil, "Ash Veil", 2_850, ItemRole.Mage, ItemPassive.Ash, From(AshPage, TallCandle, GlowShard), Plus(AbilityPower, 36), Plus(Haste, 10)),

            // The 20% stronger heals and shields of Kindness are a stat, so they stand here.
            Full(KindLantern, "Kind Lantern", 2_200, ItemRole.Support, ItemPassive.Kindness, From(AshPage, GlowShard, SandGlass), Plus(AbilityPower, 25), Plus(Haste, 6), Plus(HealPower, 2_000)),
            Full(Pactstone, "Pactstone", 2_300, ItemRole.Support, ItemPassive.Pact, From(GreatHeart, PlateScrap, SandGlass), Plus(Health, 75), Plus(Armor, 9), Plus(Haste, 6)),
        };

        // ---- what to buy -------------------------------------------------------------------------------------------------------------

        /// <summary>Armor from items that makes somebody worth an answer.</summary>
        public const int MuchArmor = 40;

        /// <summary>Two for each hero, that of the left spec first. The boots before the first full item (ruling R137): so that one comes when it does in League.</summary>
        public static readonly IReadOnlyList<ItemBuild> Builds = new[]
        {
            new ItemBuild(StatTable.Jinwoo, "Iron Body", SwapWhen.OneIsMage, Hushcloak, 3, IronSoles, UnfallenSash, NettleMail, Grudgebearer, Hushcloak, Slowheart),
            new ItemBuild(StatTable.Jinwoo, "Killing Blow", SwapWhen.TwoWearArmor, Giantfeller, 3, ClearSoles, AmbushersKnife, UnfallenSash, NightstepCloak, Giantfeller, DeadEye),
            new ItemBuild(StatTable.Braum, "Warrior", SwapWhen.OneHeals, Rustfang, 3, ClearSoles, UnfallenSash, Grudgebearer, Rustfang, Counterweight, NettleMail),
            new ItemBuild(StatTable.Braum, "Vanguard", SwapWhen.OneIsMageAndNoneHeals, Hushcloak, 2, IronSoles, NettleMail, Slowheart, Hushcloak, OathBanner, Pactstone),
            new ItemBuild(StatTable.Kite, "Hunter", SwapWhen.TwoWearArmor, Giantfeller, 3, QuickSoles, Stormstring, DeadEye, RedThread, Giantfeller, UnfallenSash),
            new ItemBuild(StatTable.Kite, "Longbow", SwapWhen.OnlyHeKnows, UnfallenSash, 3, QuickSoles, DeadEye, Giantfeller, Stormstring, RedThread, UnfallenSash),
            new ItemBuild(StatTable.Sable, "Flood", SwapWhen.Never, None, 0, ClearSoles, Cinderbook, Frostglass, AshVeil, HollowStar, KindLantern),
            new ItemBuild(StatTable.Sable, "Lance", SwapWhen.Never, None, 0, ClearSoles, AshVeil, HollowStar, Cinderbook, Frostglass, UnfallenSash),
            new ItemBuild(StatTable.Vex, "Hit and Run", SwapWhen.Never, None, 0, ClearSoles, NightstepCloak, AmbushersKnife, Giantfeller, Rustfang, DeadEye),
            new ItemBuild(StatTable.Vex, "Executioner", SwapWhen.Never, None, 0, ClearSoles, AmbushersKnife, NightstepCloak, Giantfeller, UnfallenSash, DeadEye),
            new ItemBuild(StatTable.Mira, "Battlemage", SwapWhen.Never, None, 0, ClearSoles, Cinderbook, AshVeil, HollowStar, Frostglass, UnfallenSash),
            new ItemBuild(StatTable.Mira, "Healer", SwapWhen.Never, None, 0, ClearSoles, KindLantern, OathBanner, Frostglass, Pactstone, AshVeil),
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

        private static ItemId[] From(params ItemId[] parts) => parts;

        private static ItemDef Part(ItemId id, string name, int price, params StatBonus[] stats) =>
            new ItemDef(id, name, ItemKind.Part, price, ItemRole.None, ItemPassive.None, Array.Empty<ItemId>(), stats);

        private static ItemDef Middle(ItemId id, string name, int price, ItemId[] parts, params StatBonus[] stats) =>
            new ItemDef(id, name, ItemKind.Middle, price, ItemRole.None, ItemPassive.None, parts, stats);

        private static ItemDef Boots(ItemId id, string name, int price, ItemId[] parts, params StatBonus[] stats) =>
            new ItemDef(id, name, ItemKind.Boots, price, ItemRole.None, ItemPassive.None, parts, stats);

        private static ItemDef Full(ItemId id, string name, int price, ItemRole role, ItemPassive passive, ItemId[] parts, params StatBonus[] stats) =>
            new ItemDef(id, name, ItemKind.Full, price, role, passive, parts, stats);
    }
}
