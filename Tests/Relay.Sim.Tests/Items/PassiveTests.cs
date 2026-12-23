using Relay.Sim;
using Relay.Sim.Tests.World;
using static Relay.Sim.ItemId;

namespace Relay.Sim.Tests.Items
{
    public class PassiveTests
    {
        private const HitWay Basic = HitWay.Basic, Ability = HitWay.Ability, Passive = HitWay.Passive;
        private int _castId = 1_000;

        /// <summary>A hero with items who is asked and told as the match will do it.</summary>
        private sealed class Fighter
        {
            private readonly HeroStats _hero;
            private readonly int _level;

            public Fighter(int id, HeroStats hero, int level, params ItemId[] items)
            {
                (Id, _hero, _level) = (id, hero, level);
                foreach (var item in items) Assert.Equal(ShopRefusal.None, Bag.Buy(item, 100_000, true));
            }

            public int Id { get; }
            public HeroBag Bag { get; private set; } = new();
            public PassiveMemory Memory { get; private set; } = new();

            public ItemHero At(int now)
            {
                var sources = new List<StatStack>();
                Bag.AddStats(sources);
                PassiveRules.AddStacks(now, Bag.Passives, Memory, sources);
                return new ItemHero(Id, Bag.Passives, new StatSheet(_hero, _level, sources), Memory);
            }

            public Fighter Copy()
            {
                var copy = (Fighter)MemberwiseClone();
                copy.Bag = Bag.Clone();
                copy.Memory = Memory.Clone();
                return copy;
            }

            public ulong Hash()
            {
                var hasher = new StateHasher();
                Memory.WriteTo(hasher);
                return hasher.Checksum;
            }
        }

        private static Fighter Jinwoo(params ItemId[] items) => new(1, StatTable.Jinwoo, 1, items);
        private static Fighter Braum(params ItemId[] items) => new(4, StatTable.Braum, 1, items);

        private (HitChange Change, HitAftermath Left) Hit(int now, Fighter attacker, Fighter target, HitWay way, HitKind kind = HitKind.Physical, int castId = 0)
        {
            var hit = new HeroHit(now, castId == 0 ? ++_castId : castId, way, kind);
            var change = PassiveRules.Before(hit, attacker.At(now), target.At(now));
            return (change, PassiveRules.After(hit, attacker.At(now), target.At(now)));
        }

        private static (int, int, int) Of(HitChange c) => (c.MoreDamage, c.AttackerBp, c.TargetBp);
        private static (int, int, int) Of(HitAftermath a) => (a.SlowBp, a.SlowTicks, a.StingDamage);

        // ---- stacks ----

        [Fact]
        public void Grudge_grows_with_each_hit_and_ends_after_four_seconds()
        {
            Fighter him = Jinwoo(Grudgebearer), foe = Braum();
            int Damage(int now) => him.At(now).Sheet[StatKind.AttackDamage];
            Assert.Equal(114, Damage(99));
            for (int i = 1; i <= 7; i++)
            {
                Hit(100 + i, him, foe, i % 2 == 0 ? Basic : Ability, i % 3 == 0 ? HitKind.Magic : HitKind.Physical);
                Assert.Equal((Math.Min(i, 5), 114 + 2 * Math.Min(i, 5)), (him.Memory.GrudgeStacks(101 + i), Damage(101 + i)));
            }
            // It helps his abilities, but it is no item.
            Assert.Equal((24, 14), (him.At(110).Sheet.Bonus(StatKind.AttackDamage), him.At(110).Sheet.FromItems(StatKind.AttackDamage)));
            Assert.Equal((124, 114), (Damage(107 + 119), Damage(107 + 120)));
            Hit(300, him, foe, Basic);
            Assert.Equal(1, him.Memory.GrudgeStacks(301));
        }

        [Fact]
        public void Storm_only_grows_with_basics()
        {
            Fighter her = new(1, StatTable.Kite, 1, Stormstring), foe = Braum();
            Hit(10, her, foe, Ability);
            Assert.Equal(0, her.Memory.StormStacks(11));
            for (int i = 1; i <= 6; i++) Hit(20 + i, her, foe, Basic);
            Assert.Equal((5, 1_800 + 5 * 400), (her.Memory.StormStacks(27), her.At(27).Sheet[StatKind.AttackSpeed]));
            Assert.Equal((3_800, 1_800), (her.At(26 + 89).Sheet[StatKind.AttackSpeed], her.At(26 + 90).Sheet[StatKind.AttackSpeed]));
        }

        [Fact]
        public void Stacks_are_of_no_use_without_the_item()
        {
            Fighter him = Jinwoo(Grudgebearer), foe = Braum();
            Hit(10, him, foe, Basic);
            him.Bag.Sell(1, true);
            Assert.Equal(100, him.At(11).Sheet[StatKind.AttackDamage]);
        }

        // ---- more damage ----

        [Fact]
        public void Answer_after_a_block()
        {
            Fighter him = Jinwoo(Counterweight), foe = Braum();
            var blocked = new HeroHit(100, 7, Basic, HitKind.Physical);
            Assert.Equal((0, 0, 0), Of(Hit(99, him, foe, Basic).Change));
            PassiveRules.Blocked(blocked, him.At(100));
            // From the next tick on.
            Assert.Equal((false, true, true, false), (him.Memory.HasAnswer(100), him.Memory.HasAnswer(101), him.Memory.HasAnswer(219), him.Memory.HasAnswer(220)));

            // The dragon is magic: it neither gets it nor uses it up. The next fist does both, 8% of 1,100.
            Assert.Equal((0, 0, 0), Of(Hit(150, him, foe, Ability, HitKind.Magic).Change));
            Assert.Equal((88, 0, 0), Of(Hit(219, him, foe, Ability).Change));
            Assert.False(him.Memory.HasAnswer(220));

            him = Jinwoo(Counterweight);
            PassiveRules.Blocked(blocked, him.At(100));
            Assert.Equal((0, 0, 0), Of(Hit(220, him, foe, Basic).Change));
            // A sting that a guard stops is no hit of a hero.
            PassiveRules.Blocked(new HeroHit(300, 8, Passive, HitKind.Magic), him.At(300));
            Assert.False(him.Memory.HasAnswer(301));
            PassiveRules.Blocked(blocked, foe.At(100));
            Assert.False(foe.Memory.HasAnswer(101));
        }

        [Fact]
        public void Ambush_on_someone_he_has_not_hit_for_eight_seconds()
        {
            Fighter him = Jinwoo(AmbushersKnife), foe = Braum();
            var other = new Fighter(5, StatTable.Kite, 1);
            // 30 + 20% of 115.
            Assert.Equal((53, 0, 0), Of(Hit(0, him, foe, Ability, HitKind.Magic).Change));
            Assert.Equal((0, 0, 0), Of(Hit(0, him, foe, Basic).Change));
            Assert.Equal((53, 0, 0), Of(Hit(1, him, other, Basic).Change));
            Assert.Equal((0, 0, 0), Of(Hit(239, him, foe, Basic).Change));
            Assert.Equal((0, 0, 0), Of(Hit(239 + 239, him, foe, Basic).Change));
            Assert.Equal((53, 0, 0), Of(Hit(478 + 240, him, foe, Basic).Change));
        }

        /// <summary>T-122: both are used up and only the larger pays, and the bonus for a block does not multiply it.</summary>
        [Fact]
        public void The_answer_and_the_ambush_never_add_up()
        {
            Fighter him = Jinwoo(Counterweight, AmbushersKnife), wall = Braum(), small = new(5, StatTable.Kite, 1);
            void Block(int now) => PassiveRules.Blocked(new HeroHit(now, 7, Basic, HitKind.Physical), him.At(now));

            // The answer to 1,100 health is 88. The ambush is 30 and 20% of 135: 57.
            Block(100);
            var change = Hit(110, him, wall, Basic).Change;
            Assert.Equal((88, true), (change.MoreDamage, change.IsMoreApart));
            change = Hit(111, him, wall, Basic).Change;
            Assert.Equal((0, false, false), (change.MoreDamage, change.IsMoreApart, him.Memory.HasAnswer(111)));

            // Alone each of them is as it was.
            change = Hit(112, him, small, Basic).Change;
            Assert.Equal((57, false), (change.MoreDamage, change.IsMoreApart));
            Block(120);
            change = Hit(130, him, wall, Basic).Change;
            Assert.Equal((88, false), (change.MoreDamage, change.IsMoreApart));

            // With 185 attack damage from items the ambush on Kite is the larger one: 87 against 66.
            var strong = new StatSheet(StatTable.Jinwoo, 1, new StatStack[] { new(new StatSource(true, new StatBonus(StatKind.AttackDamage, 185))) });
            Block(500);
            var hit = new HeroHit(510, 9, Ability, HitKind.Physical);
            change = PassiveRules.Before(hit, new ItemHero(1, him.Bag.Passives, strong, him.Memory), small.At(510));
            Assert.Equal((87, true), (change.MoreDamage, change.IsMoreApart));
        }

        /// <summary>The knife is bought in the middle of a fight. It counts the hits from before.</summary>
        [Fact]
        public void A_new_item_knows_what_happened_before()
        {
            Fighter him = Jinwoo(), foe = Braum();
            Hit(1_000, him, foe, Basic);
            Hit(1_000, him, foe, Ability);
            him.Bag.Buy(AmbushersKnife, 10_000, true);
            foe.Bag.Buy(Hushcloak, 10_000, true);
            Assert.Equal((0, 0, 0), Of(Hit(1_010, him, foe, Ability).Change));
        }

        [Theory]
        [InlineData(0, 200)] // 1,100 against 880: two full steps of 75
        [InlineData(1, 300)] // 265 more
        [InlineData(4, 500)]
        [InlineData(5, 500)] // 445 more, 5 short of the sixth step
        [InlineData(6, 800)] // 1,105 more would be 14 steps
        public void Giantfeller_one_percent_for_75_health(int hearts, int bp)
        {
            var target = new Fighter(4, StatTable.Braum, 1, Enumerable.Repeat(HeartStone, Math.Min(5, hearts)).ToArray());
            if (hearts == 6) target = new Fighter(4, StatTable.Braum, 10, Slowheart, HeartStone, HeartStone, HeartStone, HeartStone);
            Assert.Equal((0, bp, 0), Of(Hit(10, Jinwoo(Giantfeller), target, Basic).Change));
        }

        [Fact]
        public void Giantfeller_does_nothing_to_the_small()
        {
            Assert.Equal((0, 0, 0), Of(Hit(10, Jinwoo(Giantfeller), new Fighter(5, StatTable.Kite, 1), Basic).Change));
        }

        [Fact]
        public void Dead_eye_never_helps_against_structures()
        {
            var owned = Jinwoo(ItemId.DeadEye).Bag.Passives;
            Assert.Equal((23_000, 20_000), (PassiveRules.CritBp(owned, false), PassiveRules.CritBp(owned, true)));
            Assert.Equal(20_000, PassiveRules.CritBp(Jinwoo(Stormstring).Bag.Passives, false));
        }

        // ---- less damage ----

        [Fact]
        public void Hush_weakens_the_whole_first_ability()
        {
            Fighter him = Jinwoo(), foe = Braum(Hushcloak);
            Assert.Equal((0, 0, 0), Of(Hit(5, him, foe, Basic).Change));
            // Five jabs of one Q, over many ticks.
            for (int i = 0; i < 5; i++) Assert.Equal((0, 0, 4_000), Of(Hit(10 + 6 * i, him, foe, Ability, castId: 70).Change));
            Assert.Equal((0, 0, 0), Of(Hit(40, him, foe, Ability, HitKind.Magic, castId: 71).Change));
            // Ten seconds without one, and each one begins them anew. A basic does not.
            Assert.Equal((0, 0, 0), Of(Hit(40 + 299, him, foe, Ability, castId: 72).Change));
            Hit(500, him, foe, Basic);
            Assert.Equal((0, 0, 4_000), Of(Hit(339 + 300, him, foe, Ability, castId: 73).Change));
        }

        /// <summary>Two abilities on the same tick are both the first, in either order, and so is the rest of the older one only.</summary>
        [Fact]
        public void Hush_does_not_ask_who_came_first()
        {
            var hashes = new HashSet<ulong>();
            foreach (bool turned in new[] { false, true })
            {
                Fighter one = Jinwoo(), two = new(2, StatTable.Kite, 1), foe = Braum(Hushcloak);
                var hits = new[] { (one, 70), (two, 71) };
                if (turned) Array.Reverse(hits);
                foreach (var (who, cast) in hits) Assert.Equal((0, 0, 4_000), Of(Hit(10, who, foe, Ability, castId: cast).Change));
                Assert.Equal((0, 0, 4_000), Of(Hit(16, one, foe, Ability, castId: 70).Change));
                Assert.Equal((0, 0, 0), Of(Hit(16, two, foe, Ability, castId: 71).Change));
                hashes.Add(foe.Hash());
            }
            Assert.Single(hashes);
        }

        private static AuraHero Aura(int id, int x, params ItemId[] items) => new(id, new Vec2(x, 0), true, new Fighter(id, StatTable.Mira, 1, items).Bag.Passives);

        [Fact]
        public void Oath_reaches_six_metres_and_never_twice()
        {
            Assert.Equal(600, PassiveRules.OathBp(1, new[] { Aura(1, 0, OathBanner) }));
            foreach (var (x, bp) in new[] { (6_000, 600), (6_001, 0) })
            {
                Assert.Equal(bp, PassiveRules.OathBp(1, new[] { Aura(1, 0), Aura(2, x, OathBanner) }));
                Assert.Equal(bp, PassiveRules.OathBp(1, new[] { Aura(3, x, OathBanner), Aura(2, -x, OathBanner), Aura(1, 0) }));
            }
            var dead = new AuraHero(2, default, false, Aura(2, 0, OathBanner).Owned);
            Assert.Equal(0, PassiveRules.OathBp(1, new[] { Aura(1, 0), dead }));
            Assert.Throws<ArgumentException>(() => PassiveRules.OathBp(3, new[] { Aura(1, 0) }));
        }

        [Fact]
        public void Pact_takes_a_share_for_the_nearest_friend()
        {
            // 12% of 210 is 25.2.
            var team = new[] { Aura(1, 0), Aura(2, 5_000, Pactstone), Aura(3, 11_000) };
            Assert.Equal((2, 25), Share(1, team));
            Assert.Equal((0, 0), Share(2, team)); // nobody does it for himself
            Assert.Equal((0, 0), Share(3, team)); // 6 m, but the other one is nearer
            Assert.Equal((0, 0), Share(1, team, HitWay.Passive));
            Assert.Equal((0, 0), Share(1, team, kind: HitKind.True));
            Assert.Equal((2, 25), Share(1, new[] { Aura(1, 0), Aura(2, 8_000, Pactstone) }));
            Assert.Equal((0, 0), Share(1, new[] { Aura(1, 0), Aura(2, 8_001, Pactstone) }));
            // As near as the other: the lower number is looked after.
            Assert.Equal((2, 25), Share(1, new[] { Aura(3, 10_000), Aura(2, 5_000, Pactstone), Aura(1, 0) }));
            Assert.Equal((0, 0), Share(3, new[] { Aura(3, 10_000), Aura(2, 5_000, Pactstone), Aura(1, 0) }));

            // Two stones: the nearer one, on ties the lower number, and never both.
            Assert.Equal((3, 25), Share(1, new[] { Aura(1, 0), Aura(2, 5_000, Pactstone), Aura(3, -3_000, Pactstone) }));
            Assert.Equal((3, 25), Share(1, new[] { Aura(3, -3_000, Pactstone), Aura(2, 5_000, Pactstone), Aura(1, 0) }));
            Assert.Equal((2, 25), Share(1, new[] { Aura(3, -3_000, Pactstone), Aura(2, 3_000, Pactstone), Aura(1, 0) }));

            // The dead neither take nor are looked after.
            var stone = Aura(2, 0, Pactstone).Owned;
            Assert.Equal((0, 0), Share(1, new[] { Aura(1, 0), new AuraHero(2, default, false, stone) }));
            Assert.Equal((2, 25), Share(1, new[] { Aura(1, 5_000), Aura(2, 0, Pactstone), new AuraHero(3, default, false, default) }));
            // Too little for a whole point.
            Assert.Equal((0, 0), Share(1, team, damage: 8));

            static (int, int) Share(int id, AuraHero[] team, HitWay way = Basic, HitKind kind = HitKind.Physical, int damage = 210)
            {
                var share = PassiveRules.Pact(damage, way, kind, id, team);
                return (share.HeroId, share.Damage);
            }
        }

        // ---- what a hit leaves ----

        [Fact]
        public void Sting_hurts_whoever_punches_and_cuts_his_healing()
        {
            Fighter him = Jinwoo(), foe = Braum(NettleMail, IronSoles);
            Assert.Equal((0, 0, 0), Of(Hit(10, him, foe, Ability).Left));
            Assert.False(him.Memory.IsHealingCut(11));
            // 8 + 10% of 32 from items, not of all his 67.
            Assert.Equal((0, 0, 11), Of(Hit(20, him, foe, Basic).Left));
            Assert.Equal((true, true, false), (him.Memory.IsHealingCut(21), him.Memory.IsHealingCut(109), him.Memory.IsHealingCut(110)));
            Assert.False(foe.Memory.IsHealingCut(21));
            // The sting itself meets another mail. Nothing comes back, and nobody is noted.
            ulong before = foe.Hash() ^ him.Hash();
            Assert.Equal((0, 0, 0), Of(Hit(30, foe, Jinwoo(NettleMail), Passive, HitKind.Magic).Left));
            Assert.Equal(before, foe.Hash() ^ him.Hash());

            Assert.Equal((5, 4, 0, 0), (PassiveRules.WithoutKilling(5, 6), PassiveRules.WithoutKilling(5, 5), PassiveRules.WithoutKilling(5, 1), PassiveRules.WithoutKilling(5, 0)));
        }

        [Theory]
        [InlineData(Rustfang, true, true)]
        [InlineData(AshVeil, false, true)]
        [InlineData(Grudgebearer, false, false)]
        public void Healing_cuts(ItemId item, bool withBasics, bool withAbilities)
        {
            foreach (var (way, expected) in new[] { (Basic, withBasics), (Ability, withAbilities) })
            {
                var foe = Braum();
                Hit(50, Jinwoo(item), foe, way);
                Assert.Equal((expected, expected, false), (foe.Memory.IsHealingCut(51), foe.Memory.IsHealingCut(139), foe.Memory.IsHealingCut(140)));
                // Two do not add up, and the later one makes it last.
                Hit(100, Jinwoo(item), foe, way);
                Assert.Equal((expected, false), (foe.Memory.IsHealingCut(189), foe.Memory.IsHealingCut(190)));
            }
        }

        [Fact]
        public void Frost_slows_with_abilities()
        {
            var her = new Fighter(1, StatTable.Sable, 1, Frostglass);
            Assert.Equal((2_000, 30, 0), Of(Hit(10, her, Braum(), Ability, HitKind.Magic).Left));
            Assert.Equal((0, 0, 0), Of(Hit(10, her, Braum(), Basic).Left));
        }

        private static int[] Burned(Fighter foe, int from, int to) => Enumerable.Range(from, to - from + 1).Select(t => PassiveRules.Pulse(t, foe.At(t)).BurnDamage).ToArray();

        /// <summary>2% of 880 is 17.6: 8 after one second and 9 after two.</summary>
        [Fact]
        public void Cinders_burn_for_two_seconds()
        {
            Fighter her = new(4, StatTable.Sable, 1, Cinderbook), foe = Jinwoo();
            Hit(90, her, foe, Basic);
            Assert.False(foe.Memory.IsBurning(91));
            Hit(100, her, foe, Ability, HitKind.Magic);
            var burned = Burned(foe, 100, 260);
            Assert.Equal(new[] { (30, 8), (60, 9) }, burned.Select((d, i) => (i, d)).Where(p => p.d > 0));
            Assert.Equal((4, 0), (PassiveRules.Pulse(130, foe.At(130)).BurnSourceId, PassiveRules.Pulse(131, foe.At(131)).BurnSourceId));
            Assert.Equal((true, false), (foe.Memory.IsBurning(160), foe.Memory.IsBurning(161)));
        }

        /// <summary>A field that hits every few ticks: the fire goes on at 1% a second, neither hotter nor put off for ever.</summary>
        [Fact]
        public void Cinders_never_burn_hotter()
        {
            Fighter her = new(4, StatTable.Sable, 1, Cinderbook), other = new(5, StatTable.Mira, 1, Cinderbook), foe = Jinwoo();
            int total = 0;
            for (int t = 0; t <= 400; t++)
            {
                total += PassiveRules.Pulse(t, foe.At(t)).BurnDamage;
                if (t <= 300 && t % 7 == 0) Hit(t, t % 14 == 0 ? her : other, foe, Ability, HitKind.Magic);
            }
            // From tick 30 to 330, eleven pulses of 8.8.
            Assert.Equal(880 * 11 / 100, total);
        }

        /// <summary>Two books on the same tick, from either side of the list.</summary>
        [Fact]
        public void Cinders_do_not_ask_who_came_first()
        {
            var results = new HashSet<(ulong, int)>();
            foreach (var order in new[] { new[] { 4, 5 }, new[] { 5, 4 } })
            {
                var foe = Jinwoo();
                Hit(50, new Fighter(5, StatTable.Mira, 1, Cinderbook), foe, Ability, HitKind.Magic, castId: 3);
                foreach (int id in order) Hit(60, new Fighter(id, StatTable.Sable, 1, Cinderbook), foe, Ability, HitKind.Magic, castId: id);
                results.Add((foe.Hash(), PassiveRules.Pulse(80, foe.At(80)).BurnSourceId));
            }
            Assert.Equal(4, Assert.Single(results).Item2);
        }

        // ---- health ----

        [Fact]
        public void Unfallen_once_a_minute()
        {
            var him = Jinwoo(UnfallenSash); // 980 health, 35% are 343
            Assert.Equal((0, 0), Hurt(100, 343));
            Assert.Equal((0, 0), Hurt(100, 0));
            Assert.Equal((117, 90), Hurt(100, 342));
            Assert.Equal((0, 0), Hurt(101, 1));
            Assert.Equal((0, 0), Hurt(1_899, 1));
            // Sold and bought again, or dead in between: it is the same minute.
            him.Bag.Sell(1, true);
            Assert.Equal((0, 0), Hurt(1_900, 1));
            him.Bag.Buy(UnfallenSash, 10_000, true);
            him.Memory.Fall();
            Assert.Equal((0, 0), Hurt(1_899, 1));
            Assert.Equal((117, 90), Hurt(1_900, 1));

            // 20% stronger shields for a hero with the lantern: 117 * 1.2 = 140.4
            var her = Jinwoo(UnfallenSash, KindLantern);
            Assert.Equal(140, PassiveRules.Hurt(5, her.At(5), 1).Amount);

            (int, int) Hurt(int now, int health)
            {
                var gift = PassiveRules.Hurt(now, him.At(now), health);
                return (gift.Amount, gift.Ticks);
            }
        }

        [Fact]
        public void Slow_blood_after_five_calm_seconds()
        {
            Fighter him = Braum(Slowheart), foe = Jinwoo(); // 1,400 health, 2% are 28
            foreach (bool given in new[] { true, false })
            {
                int start = given ? 1_000 : 2_000;
                Hit(start, given ? him : foe, given ? foe : him, Basic);
                var healed = Enumerable.Range(start, 241).Where(t => PassiveRules.Pulse(t, him.At(t)).Heal > 0).Select(t => t - start);
                Assert.Equal(new[] { 150, 180, 210, 240 }, healed);
            }
            Assert.Equal(28, PassiveRules.Pulse(2_150, him.At(2_150)).Heal);

            // Whoever has not fought yet heals too, on whole seconds, and nobody without the item.
            var fresh = Braum(Slowheart);
            Assert.Equal(10, Enumerable.Range(0, 300).Count(t => PassiveRules.Pulse(t, fresh.At(t)).Heal > 0));
            Assert.All(Enumerable.Range(0, 300), t => Assert.Equal(0, PassiveRules.Pulse(t, foe.At(t)).Heal));
        }

        /// <summary>R82: a camp and a minion end the calm as a hero does. So nobody stands in a camp and heals more than it hurts him.</summary>
        [Fact]
        public void Slow_blood_waits_after_any_damage()
        {
            var him = Braum(Slowheart);
            Assert.Equal(28, PassiveRules.Pulse(300, him.At(300)).Heal);
            Assert.Equal(0, PassiveRules.Hurt(301, him.At(301), 900).Amount);
            var healed = Enumerable.Range(301, 200).Where(t => PassiveRules.Pulse(t, him.At(t)).Heal > 0).Select(t => t - 301);
            Assert.Equal(new[] { 150, 180 }, healed);

            // A camp that bites once a second.
            PassiveRules.Hurt(600, him.At(600), 900);
            for (int t = 601; t <= 1_200; t++)
            {
                Assert.Equal(0, PassiveRules.Pulse(t, him.At(t)).Heal);
                if (t % 30 == 0) PassiveRules.Hurt(t, him.At(t), 900);
            }

            // It counts too while he does not have the item yet.
            var later = Braum();
            PassiveRules.Hurt(2_000, later.At(2_000), 900);
            later.Bag.Buy(Slowheart, 10_000, true);
            Assert.Equal((0, 28), (PassiveRules.Pulse(2_149, later.At(2_149)).Heal, PassiveRules.Pulse(2_150, later.At(2_150)).Heal));
        }

        /// <summary>A healing cut that outlasts the calm is only possible with other numbers, but then it counts: 28 * 0.6 = 16.8.</summary>
        [Fact]
        public void Slow_blood_meets_a_healing_cut()
        {
            var him = Braum(Slowheart);
            Hit(-150, Jinwoo(Rustfang), him, Basic);
            him.Memory.Fall(); // the cut is gone, the calm is not
            Assert.Equal(28, PassiveRules.Pulse(0, him.At(0)).Heal);
            CutOnly(him, 0);
            Assert.Equal((16, 28), (PassiveRules.Pulse(60, him.At(60)).Heal, PassiveRules.Pulse(90, him.At(90)).Heal));
        }

        [Fact]
        public void Overflow_becomes_a_shield()
        {
            var her = new Fighter(1, StatTable.Kite, 1, RedThread); // 830 health, 10% are 83
            Assert.Equal((30, 0, 0), Healed(800, 30, 0));
            Assert.Equal((30, 20, 150), Healed(800, 50, 0));
            Assert.Equal((0, 70, 150), Healed(830, 50, 20));
            Assert.Equal((0, 83, 150), Healed(830, 50, 40));
            Assert.Equal((0, 83, 150), Healed(830, 0 + 1, 83));
            Assert.Equal((30, 0, 0), Healed(800, 30, 40)); // nothing over: the old one runs on
            her = new Fighter(1, StatTable.Kite, 1);
            Assert.Equal((30, 0, 0), Healed(800, 50, 0));

            (int, int, int) Healed(int health, int amount, int left)
            {
                var done = PassiveRules.Healed(her.At(5), health, amount, left);
                return (done.Health, done.Shield.Amount, done.Shield.Ticks);
            }
        }

        // ---- the rest ----

        [Fact]
        public void Nightstep_and_kindness()
        {
            var step = PassiveRules.Takedown(Jinwoo(NightstepCloak).Bag.Passives);
            Assert.Equal((true, 2_500, 60), (step.ResetsE, step.Speed.Amount, step.Speed.Ticks));
            step = PassiveRules.Takedown(Jinwoo(KindLantern).Bag.Passives);
            Assert.Equal((false, 0, 0), (step.ResetsE, step.Speed.Amount, step.Speed.Ticks));

            var kind = PassiveRules.Helped(Jinwoo(KindLantern).Bag.Passives);
            Assert.Equal((1_500, 45), (kind.Amount, kind.Ticks));
            Assert.Equal(0, PassiveRules.Helped(Jinwoo(NightstepCloak).Bag.Passives).Amount);
        }

        [Fact]
        public void Death_takes_what_was_on_him()
        {
            Fighter him = Jinwoo(Grudgebearer, Stormstring, Counterweight), foe = new(4, StatTable.Sable, 1, Cinderbook, AshVeil);
            Hit(10, him, foe, Basic);
            Hit(10, foe, him, Ability, HitKind.Magic);
            PassiveRules.Blocked(new HeroHit(10, 9, Basic, HitKind.Physical), him.At(10));
            Assert.True(him.Memory.HasAnswer(11) && him.Memory.IsBurning(11) && him.Memory.IsHealingCut(11) && him.Memory.GrudgeStacks(11) == 1 && him.Memory.StormStacks(11) == 1);
            him.Memory.Fall();
            Assert.False(him.Memory.HasAnswer(11) || him.Memory.IsBurning(11) || him.Memory.IsHealingCut(11) || him.Memory.GrudgeStacks(11) + him.Memory.StormStacks(11) > 0);
        }

        /// <summary>What a passive does sets off nothing: no stack, no fire, no answer, no sting, and no time begins anew.</summary>
        [Fact]
        public void No_passive_sets_off_another()
        {
            var full = ItemTable.All.Where(i => i.Passive != ItemPassive.None).Select(i => i.Id).Chunk(5).ToArray();
            foreach (var his in full)
                foreach (var theirs in full)
                    foreach (var kind in new[] { HitKind.Physical, HitKind.Magic, HitKind.True })
                    {
                        Fighter him = Jinwoo(his), foe = Braum(theirs);
                        PassiveRules.Blocked(new HeroHit(500, 9, Basic, HitKind.Physical), him.At(500));
                        var before = (him.Hash(), foe.Hash());
                        var (change, left) = Hit(501, him, foe, Passive, kind);
                        Assert.Equal(((0, 0, 0), (0, 0, 0), before), (Of(change), Of(left), (him.Hash(), foe.Hash())));
                    }
        }

        /// <summary>
        /// All pairs of items on both sides, in a fight of random hits, blocks and calm: bought in either order everything is the same, and together they
        /// do just what each one does alone, added up. The one exception: of the answer and the ambush on one hit only the larger pays (T-122).
        /// </summary>
        [Fact]
        public void Two_passives_in_one_moment()
        {
            // Without the stats, or one item would change what the other does by its share of health or AD.
            var passives = Enum.GetValues<ItemPassive>().Where(p => p != ItemPassive.None).ToArray();
            var changed = new int[11];
            for (int x = 0; x < passives.Length; x++)
                for (int y = x + 1; y < passives.Length; y++)
                {
                    var none = new PassiveSet();
                    var worlds = new[] { none.With(passives[x]).With(passives[y]), none.With(passives[y]).With(passives[x]), none.With(passives[x]), none.With(passives[y]), none }
                        .Select(set => (Set: set, Him: new PassiveMemory(), Foe: new PassiveMemory())).ToArray();
                    var random = new Random(100 * x + y);
                    int cast = 1, now = 0;
                    for (int i = 0; i < 60; i++)
                    {
                        int last = now;
                        now += random.Next(3) == 0 ? random.Next(400) : random.Next(12);
                        if (random.Next(3) != 0) cast++;
                        bool isBlocked = random.Next(4) == 0;
                        var hit = new HeroHit(now, cast, random.Next(2) == 0 ? Basic : Ability, random.Next(3) == 0 ? HitKind.Magic : HitKind.Physical);
                        int health = random.Next(1, 1_100), over = random.Next(40);
                        var done = worlds.Select(w =>
                        {
                            // The same set on both, so that both sides of a hit are asked.
                            var sources = new List<StatStack>();
                            PassiveRules.AddStacks(now, w.Set, w.Him, sources);
                            var stacked = new StatSheet(StatTable.Jinwoo, 1, sources);
                            // What a share is taken of stays the same in all worlds.
                            var him = new ItemHero(1, w.Set, new StatSheet(StatTable.Jinwoo, 1, Array.Empty<StatStack>()), w.Him);
                            var foe = new ItemHero(4, w.Set, new StatSheet(StatTable.Braum, 1, Array.Empty<StatStack>()), w.Foe);
                            // Everything that came since the last hit.
                            var pulses = Enumerable.Range(last + 1, now - last).Select(t => PassiveRules.Pulse(t, foe)).ToArray();
                            var change = isBlocked ? default : PassiveRules.Before(hit, him, foe);
                            var left = isBlocked ? default : PassiveRules.After(hit, him, foe);
                            if (isBlocked) PassiveRules.Blocked(hit, him);
                            var hurt = PassiveRules.Hurt(now, foe, health);
                            var healed = PassiveRules.Healed(foe, health, over + 1_100 - health, 0);
                            return new[]
                            {
                                pulses.Sum(p => p.Heal), pulses.Sum(p => p.BurnDamage), change.MoreDamage, change.AttackerBp, change.TargetBp, left.SlowBp, left.StingDamage, hurt.Amount, healed.Shield.Amount,
                                stacked[StatKind.AttackDamage] - 100, stacked[StatKind.AttackSpeed],
                            };
                        }).ToArray();
                        Assert.Equal(done[0], done[1]);
                        Assert.Equal(Hash(worlds[0].Him), Hash(worlds[1].Him));
                        Assert.Equal(Hash(worlds[0].Foe), Hash(worlds[1].Foe));
                        // Only a healing cut reaches into another passive, by lowering what Slow blood heals.
                        bool isPair = passives[x] == ItemPassive.Answer && passives[y] == ItemPassive.Ambush;
                        Assert.False(passives[x] == ItemPassive.Ambush && passives[y] == ItemPassive.Answer); // or it would not be seen
                        for (int n = 1; n < done[0].Length; n++)
                            Assert.Equal(isPair && n == 2 ? Math.Max(done[2][n], done[3][n]) : done[2][n] + done[3][n] - done[4][n], done[0][n]);
                        Assert.InRange(done[0][0], 0, done[2][0] + done[3][0]);
                        for (int n = 0; n < changed.Length; n++) if (done[0][n] != 0) changed[n]++;
                    }
                }
            Assert.True(changed.All(c => c > 20), string.Join(" ", changed));
        }

        private static ulong Hash(PassiveMemory memory)
        {
            var hasher = new StateHasher();
            memory.WriteTo(hasher);
            return hasher.Checksum;
        }

        /// <summary>A cut without a fight, which no item does today.</summary>
        private static void CutOnly(Fighter target, int now)
        {
            var field = typeof(PassiveMemory).GetField("HealingCut", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            object moment = field.GetValue(target.Memory)!;
            field.SetValue(target.Memory, moment.GetType().GetMethod("At")!.Invoke(moment, new object[] { now }));
        }

        /// <summary>Two archers with lifesteal and a healing cut hit each other on the same tick. Both heal in full, whoever comes first, and both are cut after it.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_healing_cut_begins_on_the_next_tick(bool isRedFirst)
        {
            Fighter blue = Jinwoo(RedThread, Rustfang), red = new(4, StatTable.Jinwoo, 1, RedThread, Rustfang);
            Assert.Equal((10, 10), Trade(100));
            Assert.Equal((6, 6), Trade(101));
            Assert.Equal((6, 6), Trade(190)); // the 89 ticks after the last one
            Assert.Equal((10, 10), Trade(190 + 90));

            (int Blue, int Red) Trade(int now)
            {
                int Steal(Fighter from, Fighter to)
                {
                    Hit(now, from, to, Basic);
                    return StatFormulas.Healing(StatFormulas.Lifesteal(100, from.At(now).Sheet[StatKind.Lifesteal]), 0, from.Memory.IsHealingCut(now));
                }
                if (!isRedFirst) return (Steal(blue, red), Steal(red, blue));
                int second = Steal(red, blue);
                return (Steal(blue, red), second);
            }
        }

        /// <summary>He blocks and hits on the same tick: an older answer is still good, and the new one waits for the next tick, in either order.</summary>
        [Fact]
        public void A_block_and_a_hit_on_one_tick()
        {
            foreach (bool hasOlder in new[] { false, true })
            {
                var hashes = new HashSet<ulong>();
                foreach (bool isBlockFirst in new[] { false, true })
                {
                    Fighter her = Jinwoo(Counterweight), foe = Braum();
                    void Block(int now) => PassiveRules.Blocked(new HeroHit(now, 7, Basic, HitKind.Physical), her.At(now));
                    if (hasOlder) Block(50);
                    if (isBlockFirst) Block(100);
                    Assert.Equal((hasOlder ? 88 : 0, 0, 0), Of(Hit(100, her, foe, Basic).Change));
                    if (!isBlockFirst) Block(100);
                    hashes.Add(her.Hash());
                    Assert.Equal((88, 0, 0), Of(Hit(219, her, foe, Basic).Change));
                    Assert.Equal((0, 0, 0), Of(Hit(219 + 1, her, foe, Basic).Change));
                }
                Assert.Single(hashes);
            }
        }

        /// <summary>One sweep on two: never by seat, and never by the order of the list.</summary>
        [Fact]
        public void The_answer_goes_to_the_nearest()
        {
            Check(new[] { false, true }, new(9, 4, 5_000, 100, 1_000), new(9, 5, 4_999, 1_000, 1_000));
            Check(new[] { true, false }, new(9, 4, 5_000, 330, 1_000), new(9, 5, 5_000, 400, 1_200)); // 33.0% and 33.3%
            Check(new[] { false, true }, new(9, 4, 5_000, 330, 1_000), new(9, 5, 5_000, 390, 1_200)); // and 32.5%
            Check(new[] { true, true }, new(9, 4, 5_000, 500, 1_000), new(9, 5, 5_000, 600, 1_200)); // alike
            Check(new[] { false, true, false }, new(9, 4, 5_000, 500, 1_000), new(8, 4, 5_000, 500, 1_000), new(3, 5, 6_000, 1, 1_000)); // two casts on one, the older
            Check(new[] { true }, new AnswerChoice(9, 4, 0, 1, 1));

            // What the others do not get is still there for the one who does, whoever comes first.
            Fighter him = Jinwoo(Counterweight), one = Braum(), two = new(5, StatTable.Braum, 1);
            PassiveRules.Blocked(new HeroHit(5, 1, Basic, HitKind.Physical), him.At(5));
            int More(Fighter foe, bool mayAnswer)
            {
                var hit = new HeroHit(10, 9, Ability, HitKind.Physical, mayAnswer);
                int more = PassiveRules.Before(hit, him.At(10), foe.At(10)).MoreDamage;
                PassiveRules.After(hit, him.At(10), foe.At(10));
                return more;
            }
            Assert.Equal((0, 88, 0, false), (More(one, false), More(two, true), More(one, false), him.Memory.HasAnswer(11)));
            // Two that are alike in everything both get it, and not only the first.
            him = Jinwoo(Counterweight);
            PassiveRules.Blocked(new HeroHit(5, 1, Basic, HitKind.Physical), him.At(5));
            Assert.Equal((88, 88, false), (More(one, true), More(two, true), him.Memory.HasAnswer(11)));

            static void Check(bool[] expected, params AnswerChoice[] all)
            {
                Assert.Equal(expected, all.Select(c => PassiveRules.MayAnswer(c, all)));
                Assert.Equal(expected.Reverse(), all.Reverse().Select(c => PassiveRules.MayAnswer(c, all.Reverse().ToArray())));
            }
        }

        /// <summary>
        /// Six heroes with all kinds of items, and on each tick several hits and blocks among them, in the order of the casts and in any other one.
        /// Every hit does the same and everybody remembers the same. Only the hits of one hero on one other keep their own order.
        /// </summary>
        [Fact]
        public void The_order_within_a_tick_does_not_matter()
        {
            var items = ItemTable.All.Where(i => i.Passive != ItemPassive.None).Select(i => i.Passive).ToArray();
            int answers = 0, blocks = 0, cuts = 0, both = 0;
            for (int match = 0; match < 3_000; match++)
            {
                var random = new Random(match);
                var owned = Enumerable.Range(0, 6).Select(_ =>
                {
                    var set = random.Next(2) == 0 ? new PassiveSet().With(ItemPassive.Answer) : new PassiveSet();
                    foreach (var item in items.OrderBy(_ => random.Next()).Take(4)) set = set.With(item);
                    return set;
                }).ToArray();
                var straight = Enumerable.Range(0, 6).Select(_ => new PassiveMemory()).ToArray();
                int now = 0, cast = 1;
                for (int tick = 0; tick < 12; tick++)
                {
                    now += random.Next(3) == 0 ? random.Next(300) : random.Next(1, 20);
                    var acts = Enumerable.Range(0, random.Next(1, 8)).Select(_ =>
                    {
                        int from = random.Next(6);
                        return (From: from, To: (from < 3 ? 3 : 0) + random.Next(3), Way: random.Next(2) == 0 ? Basic : Ability,
                            Kind: random.Next(3) == 0 ? HitKind.Magic : HitKind.Physical, IsBlocked: random.Next(4) == 0, Cast: cast++);
                    }).GroupBy(a => (a.From, a.To)).Select(g => g.First()).ToArray();
                    // No distance is the same, so exactly one of his hits carries his answer.
                    var choices = acts.Select(a => new AnswerChoice(a.Cast, a.To + 1, 1_000 + (a.Cast * 7919L) % 1_000, 1, 2)).ToArray();
                    var shuffled = straight.Select(m => m.Clone()).ToArray();
                    var order = Enumerable.Range(0, acts.Length).OrderBy(_ => random.Next()).ToArray();
                    var one = Play(straight, Enumerable.Range(0, acts.Length));
                    var two = Play(shuffled, order);
                    Assert.Equal(one, two);
                    Assert.Equal(straight.Select(Hash), shuffled.Select(Hash));

                    string[] Play(PassiveMemory[] memories, IEnumerable<int> inOrder)
                    {
                        var results = new string[acts.Length];
                        foreach (int i in inOrder)
                        {
                            var a = acts[i];
                            // His stacks count from his next hit on, so among several of his own on one tick they are not compared here.
                            ItemHero Hero(int seat) => new(seat + 1, owned[seat], new StatSheet(StatTable.Heroes[seat], 1, Array.Empty<StatStack>()), memories[seat]);
                            var his = choices.Where((_, n) => acts[n].From == a.From && acts[n].Kind == HitKind.Physical).ToArray();
                            var hit = new HeroHit(now, a.Cast, a.Way, a.Kind, a.Kind == HitKind.Physical && PassiveRules.MayAnswer(choices[i], his));
                            if (a.IsBlocked)
                            {
                                PassiveRules.Blocked(hit, Hero(a.To));
                                results[i] = "blocked";
                                blocks++;
                                continue;
                            }
                            var change = PassiveRules.Before(hit, Hero(a.From), Hero(a.To));
                            bool isAnswer = hit.MayAnswer && owned[a.From].Has(ItemPassive.Answer) && memories[a.From].HasAnswer(now);
                            var left = PassiveRules.After(hit, Hero(a.From), Hero(a.To));
                            bool isCut = memories[a.From].IsHealingCut(now);
                            results[i] = $"{Of(change)} {Of(left)} {isCut} {isAnswer}";
                            if (isAnswer) answers++;
                            if (isAnswer && acts.Any(o => o.IsBlocked && o.To == a.From)) both++;
                            if (isCut) cuts++;
                        }
                        return results;
                    }
                }
            }
            Assert.True(answers > 2_000 && blocks > 20_000 && cuts > 5_000 && both > 300, $"{answers} {blocks} {cuts} {both}");
        }

        /// <summary>By reflection, so that a field somebody adds later is covered too.</summary>
        [Fact]
        public void Every_field_is_in_the_checksum()
        {
            Fighter him = Jinwoo(Grudgebearer, Stormstring, Counterweight, Rustfang), foe = new(4, StatTable.Sable, 1, Cinderbook, AshVeil, Hushcloak);
            Hit(10, him, foe, Basic);
            Hit(10, foe, him, Ability, HitKind.Magic);
            PassiveRules.Blocked(new HeroHit(10, 9, Basic, HitKind.Physical), him.At(10));
            foreach (var who in new[] { him, foe })
            {
                var tried = new List<string>();
                Assert.Empty(StateFields.NotInChecksum(who.Memory, who.Hash, tried));
                Assert.Equal(6 + 2 * 2 + 2 + 1 + 1 + 1 + 1 + 2 + 2 + 3, tried.Count);
            }
        }

        [Fact]
        public void A_copy_goes_its_own_way()
        {
            Fighter him = Jinwoo(Grudgebearer), foe = Braum(Hushcloak);
            Hit(10, him, foe, Ability);
            Fighter copy = him.Copy(), copied = foe.Copy();
            Assert.Equal((him.Hash(), foe.Hash()), (copy.Hash(), copied.Hash()));
            var before = (him.Hash(), foe.Hash());
            Hit(20, copy, copied, Ability);
            Assert.Equal(before, (him.Hash(), foe.Hash()));
            Assert.NotEqual(him.Hash(), copy.Hash());
            Assert.NotEqual(foe.Hash(), copied.Hash());
        }

        [Fact]
        public void Extremes()
        {
            foreach (int now in new[] { 0, 1, 1_000_000 })
            {
                Fighter him = Jinwoo(Counterweight, AmbushersKnife, Giantfeller), foe = Braum(Hushcloak, Slowheart, NettleMail);
                Assert.True(Hit(now, him, foe, Ability).Change.MoreDamage > 0);
                Assert.True(PassiveRules.Pulse(now + 150, foe.At(now + 150)).Heal > 0);
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeroHit(1, 1, 0, HitKind.Magic));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeroHit(1, 1, Basic, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AuraHero(11, default, true, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ItemHero(101, default, Jinwoo().At(0).Sheet, new PassiveMemory()));
        }
    }
}
