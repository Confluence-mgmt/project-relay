using System.Reflection;
using Relay.Sim;
using Relay.Sim.Tests.Casting;

namespace Relay.Sim.Tests.Combat
{
    /// <summary>T-112: the sheet says how fast he strikes, how long a windup takes, how soon a button is back and how fast he walks.</summary>
    public class AttackPaceTests
    {
        /// <summary>
        /// Jinwoo with these stats on top at every level but the first. No item is worn in a match yet, so the test puts them on the sheets themselves.
        /// </summary>
        private static HeroDef With(params StatBonus[] bonuses)
        {
            const BindingFlags inside = BindingFlags.NonPublic | BindingFlags.Instance;
            var kit = JinwooKit.Hero;
            var stats = (HeroStats)typeof(object).GetMethod("MemberwiseClone", inside)!.Invoke(kit.Stats, null)!;
            var sheets = Enumerable.Range(1, StatTable.MostLevel).Select(level => level == 1 ? null : new StatSheet(stats, level, new[] { new StatStack(new StatSource(true, bonuses)) })).ToArray();
            typeof(HeroStats).GetField("_sheets", inside)!.SetValue(stats, sheets);
            return new HeroDef(kit.MaxHp, kit.SpeedMmPerSec, kit.RadiusMm, kit.Basic, kit.Q, kit.W, kit.E, kit.R, stats);
        }

        private static StatBonus Plus(StatKind stat, int amount) => new(stat, amount);

        private static WorldState World(HeroDef def) => new(7, Enumerable.Repeat(def, WorldState.SeatCount).ToArray()) { Tick = 100 };

        // Level 2 begins at 60 experience, 10 at the last mark.
        private static Arena At(int level, HeroDef def)
        {
            var arena = new Arena(World(def));
            while (arena.Hero.Level < level) arena.Hero.Gain(100);
            Assert.Equal(level, arena.Hero.Level);
            return arena;
        }

        // The other one never dies.
        private static void Fight(Arena arena, int until)
        {
            while (arena.World.Tick < until)
            {
                arena.Enemy.Hp = arena.Enemy.MaxHp;
                arena.Step();
            }
        }

        /// <summary>
        /// 3,000 hundredths of a tick by hand: 1.5% at level 2 makes 2,955, 13.5% at level 10 makes 2,643, and 50% from items at level 2 1,980. Rounded to whole
        /// ticks the first would be nothing at all, or a whole tick. The hundredths add up, so a hundred basics take what the sheet says.
        /// </summary>
        [Theory]
        [InlineData(1, 0, 3_000)]
        [InlineData(2, 0, 2_955)]
        [InlineData(10, 0, 2_643)]
        [InlineData(2, 5_000, 1_980)]
        [InlineData(2, 30_000, 1_200)] // the cap, 2.5 a second
        public void Hundredths_of_a_tick_add_up(int level, int attackSpeedBp, int hundredths)
        {
            var arena = At(level, attackSpeedBp == 0 ? With() : With(Plus(StatKind.AttackSpeed, attackSpeedBp)));
            Assert.Equal(hundredths, arena.Hero.BasicHundredths);
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            Fight(arena, 100 + 100 * hundredths / 100 + 1);
            Assert.Equal(Enumerable.Range(0, 101).Select(i => 100 + i * hundredths / 100), arena.TicksOf(SimEventKind.AttackStarted));
        }

        /// <summary>He was away: what was left over is gone, and the first basic after it counts from its own start.</summary>
        [Fact]
        public void After_a_pause_nothing_is_left_over()
        {
            var arena = At(2, With()); // 2,955
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            Fight(arena, 110);
            Assert.Equal((129, 55), (arena.Hero.AttackReadyTick, arena.Hero.Pace.LeftHundredths));
            Fight(arena, 140);
            Assert.Equal((159, 10), (arena.Hero.AttackReadyTick, arena.Hero.Pace.LeftHundredths)); // 129 + 29.55 + 0.55
            Arena.OrderStop(arena.Hero);
            Fight(arena, 160);
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            Fight(arena, 170);
            Assert.Equal((189, 55), (arena.Hero.AttackReadyTick, arena.Hero.Pace.LeftHundredths));

            // A windup that is broken off spends nothing.
            Fight(arena, 191);
            Arena.OrderStop(arena.Hero);
            Fight(arena, 192);
            Assert.Equal((189, 55), (arena.Hero.AttackReadyTick, arena.Hero.Pace.LeftHundredths));
        }

        /// <summary>6 ticks of windup, 4 with 50%. Whoever gets faster in the middle of it strikes when he would have, and the next one comes sooner.</summary>
        [Fact]
        public void The_windup_is_fixed_when_it_starts()
        {
            var arena = At(1, With(Plus(StatKind.AttackSpeed, 5_000)));
            Assert.Equal(6, arena.Hero.WindupTicks);
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            Fight(arena, 102);
            while (arena.Hero.Level < 2) arena.Hero.Gain(100);
            Assert.Equal(4, arena.Hero.WindupTicks);
            Assert.Equal((100, 106), (arena.Hero.Windup!.Value.StartTick, arena.Hero.Windup.Value.ReleaseTick));
            Fight(arena, 130);
            Assert.Equal(new[] { 100, 119 }, arena.TicksOf(SimEventKind.AttackStarted)); // 19.80 after the start
            Assert.Equal(new[] { 106, 123 }, arena.TicksOf(SimEventKind.Damage));
        }

        /// <summary>25 haste are a fifth less. A button that is already coming back keeps its time.</summary>
        [Fact]
        public void Haste_is_for_the_next_cooldown()
        {
            var arena = new CastingArena(World(With(Plus(StatKind.Haste, 25))));
            var hero = arena.Hero;
            int cooldown = hero.Def.Q!.CooldownTicks, start = arena.World.Tick;
            arena.Order(Verb.CastQ, 1_000);
            arena.Step();
            Assert.Equal(start + cooldown, hero.Abilities[0].NextChargeTick);

            while (hero.Level < 2) hero.Gain(100);
            Assert.Equal(cooldown * 100 / 125, hero.CooldownTicksOf(hero.Def.Q));
            while (arena.World.Tick <= start + cooldown)
            {
                Assert.Equal(0, hero.Abilities[0].Charges);
                Assert.Equal(start + cooldown, hero.Abilities[0].NextChargeTick);
                arena.Step();
            }
            start = arena.World.Tick;
            arena.Order(Verb.CastQ, 1_000);
            arena.Step();
            Assert.Equal(start + cooldown * 100 / 125, hero.Abilities[0].NextChargeTick);
        }

        /// <summary>His dash has two charges. They come back one after another, each by the haste he has when it begins to.</summary>
        [Fact]
        public void Haste_is_for_every_charge()
        {
            var arena = new CastingArena(World(With(Plus(StatKind.Haste, 25))));
            var hero = arena.Hero;
            while (hero.Level < 2) hero.Gain(100);
            int one = hero.Def.E!.CooldownTicks * 100 / 125, first = arena.World.Tick + 5;
            hero.Abilities[2] = new AbilityState(0, first, 0);
            while (arena.World.Tick <= first) arena.Step();
            Assert.Equal((1, first + one), (hero.Abilities[2].Charges, hero.Abilities[2].NextChargeTick));
        }

        [Fact]
        public void Boots_make_him_walk_faster()
        {
            var arena = At(2, With(Plus(StatKind.MoveSpeed, 400)));
            Assert.Equal((5_900, 5_900), (arena.Hero.SpeedMmPerSec, HeroEffects.WalkingSpeed(arena.Hero)));
            Assert.Equal(5_500, At(1, With(Plus(StatKind.MoveSpeed, 400))).Hero.SpeedMmPerSec);
        }

        /// <summary>
        /// Longbow: a heavier bow of 9 ticks and 10% less attack speed. A kit made for the spec may carry the slower period too, and it counts only once:
        /// 2,600 / 0.9 is 2,888 and not 3,209, and the windup is 9 / 0.9.
        /// </summary>
        [Theory]
        [InlineData(26)]
        [InlineData(28)]
        public void A_spec_counts_once(int periodOfTheKit)
        {
            var kit = KiteKit.Hero;
            var basic = new BasicAttackDef(kit.Basic.Damage, kit.Basic.RangeMm, periodOfTheKit, SpecTable.LongbowWindupTicks, kit.Basic.ProjectileSpeedMmPerSec);
            var bow = new HeroDef(kit.MaxHp, kit.SpeedMmPerSec, kit.RadiusMm, basic, stats: kit.Stats);
            var sheet = new StatSheet(StatTable.Kite, 1, new[] { new StatStack(SpecTable.Of(SpecId.Longbow).Stats) });
            Assert.Equal((2_888, 10), (bow.BasicHundredthsWith(sheet), bow.WindupTicksWith(sheet)));
        }

        /// <summary>The real items, as he buys them: Kite in Quick Soles walks and shoots faster at once, in Clear Soles her buttons come back sooner.</summary>
        [Fact]
        public void Items_count_from_the_moment_he_has_them()
        {
            var hero = World(KiteKit.Hero).Heroes[0];
            int q = hero.Def.Q!.CooldownTicks;
            Assert.Equal((5_400, 2_600, q), (hero.SpeedMmPerSec, hero.BasicHundredths, hero.CooldownTicksOf(hero.Def.Q)));
            Buy(ItemId.QuickSoles);
            Assert.Equal((5_800, 2_600 * 100 / 114, q), (hero.SpeedMmPerSec, hero.BasicHundredths, hero.CooldownTicksOf(hero.Def.Q)));
            hero.Trade(bag => bag.Sell(ItemTable.BootsSlot, isOpen: true));
            Assert.Equal((5_400, 2_600), (hero.SpeedMmPerSec, hero.BasicHundredths));
            Buy(ItemId.ClearSoles);
            Assert.Equal((5_800, 2_600, (q * 100 + 107) / 108), (hero.SpeedMmPerSec, hero.BasicHundredths, hero.CooldownTicksOf(hero.Def.Q)));

            void Buy(ItemId item) => Assert.Equal(ShopRefusal.None, hero.Trade(bag => bag.Buy(item, 100_000, isOpen: true)));
        }
    }
}
