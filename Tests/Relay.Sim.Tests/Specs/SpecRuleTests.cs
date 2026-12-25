using Relay.Sim;
using Relay.Sim.Tests.World;
using static Relay.Sim.SpecId;
using static Relay.Sim.StatKind;
using static Relay.Sim.UpgradeId;

namespace Relay.Sim.Tests.Specs
{
    public class SpecRuleTests
    {
        private static int _castId = 1_000;

        /// <summary>A hero with a spec who is asked and told as the match will do it.</summary>
        private sealed class Fighter
        {
            private readonly StatSource _items;

            public Fighter(int id, HeroStats hero, SpecId spec = SpecId.None, UpgradeId upgrade = UpgradeId.None, params StatBonus[] items)
            {
                (Id, Hero, Spec) = (id, hero, new HeroSpec(spec, upgrade));
                _items = new StatSource(true, items);
            }

            public int Id { get; }
            public HeroStats Hero { get; }
            public HeroSpec Spec { get; }
            public SpecMemory Memory { get; private set; } = new();
            public Vec2 Place { get; set; }

            public SpecHero At(int now)
            {
                var stats = new List<StatStack> { new(_items) };
                SpecRules.AddStats(Spec, Memory, now, stats);
                return new SpecHero(Id, Spec, new StatSheet(Hero, 1, stats), Memory);
            }

            public int Of(StatKind stat, int now) => At(now).Sheet[stat];

            public Fighter Copy()
            {
                var copy = (Fighter)MemberwiseClone();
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

        private static Fighter Jinwoo(SpecId spec = SpecId.None, UpgradeId upgrade = UpgradeId.None) => new(1, StatTable.Jinwoo, spec, upgrade);
        private static Fighter Braum(SpecId spec = SpecId.None, UpgradeId upgrade = UpgradeId.None, params StatBonus[] items) => new(4, StatTable.Braum, spec, upgrade, items);
        private static Fighter Kite(SpecId spec = SpecId.None, UpgradeId upgrade = UpgradeId.None) => new(3, StatTable.Kite, spec, upgrade);

        private static SpecHit On(int now, AmountId amount = 0, int castId = 0, long mm = 1_000, int health = 1_000, int before = 0, bool isSecond = false,
            HitKind kind = HitKind.Physical, HitWay? way = null) =>
            new(new HeroHit(now, castId == 0 ? ++_castId : castId, way ?? (amount == 0 ? HitWay.Basic : HitWay.Ability), kind), amount, mm * mm, health, before, isSecond);

        private static SpecAftermath Land(SpecHit hit, Fighter attacker, Fighter target) => SpecRules.After(hit, attacker.At(hit.Hit.Tick), target.At(hit.Hit.Tick));
        private static SpecChange Ask(SpecHit hit, Fighter attacker, Fighter target) => SpecRules.Before(hit, attacker.At(hit.Hit.Tick), target.At(hit.Hit.Tick));
        private static void Block(SpecHit hit, Fighter attacker, Fighter blocker) => SpecRules.Blocked(hit, attacker.At(hit.Hit.Tick), blocker.At(hit.Hit.Tick));

        // ---- Iron Body ----

        /// <summary>"+2 armor and +2 magic resist, up to 10 times, all fall off 4 s after the last one."</summary>
        [Fact]
        public void Iron_layers()
        {
            Fighter him = Jinwoo(IronBody), foe = Braum();
            var parts = new[] { default(AmountId), AmountId.Jab, AmountId.Cross };
            for (int i = 1; i <= 12; i++)
            {
                Land(On(100 + i, parts[i % 3]), him, foe);
                // The hits of this tick do not help yet, those before it do.
                int before = Math.Min(10, i - 1), now = Math.Min(10, i);
                Assert.Equal((25 + 2 * before, 30 + 2 * before, now), (him.Of(Armor, 100 + i), him.Of(MagicResist, 100 + i), him.Memory.IronLayers(100 + i)));
            }
            Assert.Equal((45, 45, 25), (him.Of(Armor, 113), him.Of(Armor, 112 + 119), him.Of(Armor, 112 + 120)));
            // From the start again. The dragon gives none.
            Land(On(300, AmountId.Dragon, kind: HitKind.Magic), him, foe);
            Assert.Equal(0, him.Memory.IronLayers(301));
            Land(On(300), him, foe);
            Assert.Equal(1, him.Memory.IronLayers(301));
            // Nobody else has layers, and no stacks of it on others.
            foreach (var other in new[] { Jinwoo(), Jinwoo(KillingBlow) })
            {
                Land(On(10), other, him);
                Assert.Equal((25, 0), (other.Of(Armor, 11), other.Memory.IronLayers(11)));
            }
        }

        [Fact]
        public void A_blocked_blow_is_a_layer_and_with_reversal_all_ten()
        {
            Fighter him = Jinwoo(IronBody), master = Jinwoo(IronBody, Reversal), foe = Braum();
            Block(On(10), foe, him);
            Block(On(10), foe, master);
            Assert.Equal((27, 45), (him.Of(Armor, 11), master.Of(Armor, 11)));
            // A sting that a guard stops is no hit of a hero.
            Block(On(20, way: HitWay.Passive, kind: HitKind.Magic), foe, him);
            Assert.Equal(1, him.Memory.IronLayers(21));
            Block(On(30), foe, foe);
            Assert.Equal(0, foe.Memory.IronLayers(31));
        }

        [Fact]
        public void Mountain_stands()
        {
            Fighter him = Jinwoo(IronBody, Mountain), plain = Jinwoo(IronBody, Reversal), foe = Braum();
            for (int i = 1; i <= 10; i++) { Land(On(i), him, foe); Land(On(i), plain, foe); }
            // The tenth layer came on tick 10.
            Assert.Equal((false, true, true, false), (SpecRules.IsSteady(him.At(10), 10), SpecRules.IsSteady(him.At(11), 11), SpecRules.IsSteady(him.At(129), 129), SpecRules.IsSteady(him.At(130), 130)));
            Assert.False(SpecRules.IsSteady(plain.At(11), 11));
        }

        // ---- Killing Blow ----

        [Fact]
        public void Four_jabs_make_the_cross_a_crit()
        {
            Fighter him = Jinwoo(KillingBlow), foe = Braum(), other = new(5, StatTable.Kite);
            void Jabs(int start, int cast, Fighter target, int count)
            {
                for (int i = 0; i < count; i++) Land(On(start + 4 + 7 * i, AmountId.Jab, cast), him, target);
            }
            int Crit(int start, int cast, Fighter target) => Ask(On(start + 37, AmountId.Cross, cast), him, target).CritBp;

            Jabs(100, 7, foe, 4);
            Jabs(100, 7, other, 3);
            Assert.Equal((15_000, 0), (Crit(100, 7, foe), Crit(100, 7, other)));
            // Only the cross, only of this Q.
            Assert.Equal((0, 0, 0), (Ask(On(137, AmountId.Jab, 7), him, foe).CritBp, Ask(On(137), him, foe).CritBp, Crit(300, 8, foe)));
            // One missing in the next Q: the old jabs are forgotten. A blocked one is as good as a miss.
            Jabs(300, 8, foe, 3);
            Block(On(325, AmountId.Jab, 8), him, foe);
            Assert.Equal(0, Crit(300, 8, foe));

            Fighter iron = Jinwoo(IronBody);
            for (int i = 0; i < 4; i++) Land(On(i, AmountId.Jab, 9), iron, foe);
            Assert.Equal(0, Ask(On(37, AmountId.Cross, 9), iron, foe).CritBp);
            // Through the sheet: the cross of 200 does 300. The bonus for a block helps every punch but this one.
            Assert.Equal(300, StatFormulas.Crit(200, SpecTable.ChainCritBp));
            Assert.Equal((true, false, false), (Ask(On(137, AmountId.Cross, 7), Chained(), foe).IgnoresBlockBonus, Ask(On(137, AmountId.Cross, 7), iron, foe).IgnoresBlockBonus,
                Ask(On(137, AmountId.Jab, 7), him, foe).IgnoresBlockBonus));

            Fighter Chained()
            {
                Fighter one = Jinwoo(KillingBlow);
                for (int i = 0; i < 4; i++) Land(On(i, AmountId.Jab, 7), one, foe);
                return one;
            }
        }

        [Fact]
        public void Next()
        {
            Assert.Equal((true, false), (SpecRules.Takedown(Jinwoo(KillingBlow, UpgradeId.Next).At(5), 4, 5).ResetsQ, SpecRules.Takedown(Jinwoo(KillingBlow, NoEscape).At(5), 4, 5).ResetsQ));
            Assert.Throws<ArgumentOutOfRangeException>(() => SpecRules.Takedown(Jinwoo().At(5), 101, 5));
        }

        // ---- Warrior ----

        /// <summary>"Each hit he gives or takes gives +3 attack damage, up to 10 times, for 5 s. At full Rage his Sweep heals him for 60%."</summary>
        [Fact]
        public void Rage()
        {
            Fighter him = Braum(Warrior), foe = Jinwoo();
            for (int i = 1; i <= 11; i++)
            {
                if (i % 2 == 0) Land(On(i, AmountId.Shoulder, kind: HitKind.Magic), him, foe);
                else Land(On(i), foe, him);
                Assert.Equal(92 + 3 * Math.Min(10, i - 1), him.Of(AttackDamage, i));
                // Full Rage from the tick after the tenth hit on.
                Assert.Equal(i == 11, Land(On(i, AmountId.Sweep), him.Copy(), foe).HealsWarrior);
            }
            Assert.Equal((122, 122, 92), (him.Of(AttackDamage, 12), him.Of(AttackDamage, 11 + 149), him.Of(AttackDamage, 11 + 150)));
            Assert.False(Land(On(20), him.Copy(), foe).HealsWarrior);
            // What a guard stops is no hit taken.
            Block(On(400), foe, him);
            Assert.Equal((0, 0), (him.Memory.RageStacks(401), foe.Memory.RageStacks(20)));

            var sheet = him.At(20).Sheet;
            Assert.Equal((60, 36, 0), (SpecRules.SweepHeal(101, sheet, false), SpecRules.SweepHeal(101, sheet, true), SpecRules.SweepHeal(0, sheet, false)));
        }

        [Fact]
        public void The_upgrades_of_the_warrior()
        {
            Fighter splitter = Braum(Warrior, Shieldsplitter), relentless = Braum(Warrior, Relentless), foe = Jinwoo();
            Assert.Equal((3_500, 0, 0), (Ask(On(1, AmountId.Sweep), splitter, foe).ThroughGuardBp, Ask(On(1), splitter, foe).ThroughGuardBp, Ask(On(1, AmountId.Sweep), relentless, foe).ThroughGuardBp));
            Assert.Equal((60, 0, 0), (Land(On(1), relentless, foe).LeapSoonerTicks, Land(On(1, AmountId.Sweep), relentless, foe).LeapSoonerTicks, Land(On(1), splitter, foe).LeapSoonerTicks));
        }

        // ---- Vanguard ----

        [Fact]
        public void Vanguard_stings_whoever_punches_him()
        {
            Fighter wall = Braum(Vanguard, UpgradeId.None, new StatBonus(Armor, 50)), foe = Jinwoo();
            // 35 armor and 110% of 50 are 90: 10 and a tenth of it.
            Assert.Equal((19, 0), (Land(On(1), foe, wall).StingDamage, Land(On(1, AmountId.Jab), foe, wall).StingDamage));
            Assert.Equal((13, 0), (Land(On(1), foe, Braum(Vanguard)).StingDamage, Land(On(1), foe, Braum(Warrior)).StingDamage));
            // A quarter less to heroes, with everything.
            Assert.Equal((-2_500, -2_500, 0), (SpecRules.AttackerBp(wall.Spec, HitWay.Basic, 0, true), Ask(On(1, AmountId.Sweep), wall, foe).AttackerBp, SpecRules.AttackerBp(wall.Spec, HitWay.Passive, 0, true)));
            // On minions, camps and gates he hits as hard as anybody.
            Assert.Equal((0, 0), (SpecRules.AttackerBp(wall.Spec, HitWay.Basic, 0, false), SpecRules.AttackerBp(wall.Spec, HitWay.Ability, 0, false)));
        }

        private static ShoutOutcome Shout(int now, Fighter braum, params Fighter[] enemies) =>
            SpecRules.Shout(now, braum.At(now), braum.Place, enemies.Select(e => new ShoutTarget(e.At(now), e.Place, true)).ToArray());

        [Fact]
        public void The_shout()
        {
            Fighter wall = Braum(Vanguard), near = Jinwoo(), far = new(2, StatTable.Braum), calm = new(3, StatTable.Kite, items: new StatBonus(Tenacity, 2_000));
            (near.Place, far.Place, calm.Place) = (new(3_500, 0), new(0, 3_501), new(100, 0));
            var heard = Shout(100, wall, calm, far, near);
            Assert.Equal(new[] { 1, 3 }, heard.Taunted);
            Assert.Equal((0, 0), (heard.Shield, heard.ShieldTicks));
            // 20 ticks, the first is the next one. With 20% tenacity 16.
            Assert.Equal(Enumerable.Range(101, 20), Enumerable.Range(90, 60).Where(t => near.Memory.TauntedBy(t) == 4));
            Assert.Equal(Enumerable.Range(101, 16), Enumerable.Range(90, 60).Where(t => calm.Memory.TauntedBy(t) != 0));
            Assert.Equal(0, far.Memory.TauntedBy(101));
            near.Memory.EndTaunt();
            Assert.Equal(0, near.Memory.TauntedBy(101));

            // War Cry reaches 5 m. Nobody else shouts.
            Assert.Equal(new[] { 2 }, Shout(200, Braum(Vanguard, WarCry), far).Taunted);
            Assert.Empty(Shout(200, Braum(Warrior), near).Taunted);
            // Whoever cannot be held at all is not taunted.
            Assert.Empty(Shout(200, wall, new Fighter(3, StatTable.Kite, items: new StatBonus(Tenacity, 10_000))).Taunted);
            // The dead, the immune, a mountain.
            Assert.Empty(SpecRules.Shout(300, wall.At(300), default, new[] { new ShoutTarget(near.At(300), default, false) }).Taunted);
            Fighter mountain = Jinwoo(IronBody, Mountain);
            for (int i = 0; i < 10; i++) Land(On(290 + i), mountain, wall);
            Assert.Empty(Shout(300, wall, mountain).Taunted);
        }

        /// <summary>8% of 1,100 for each hero he holds, for 3 s.</summary>
        [Fact]
        public void Unbreakable()
        {
            Fighter wall = Braum(Vanguard, UpgradeId.Unbreakable), a = Jinwoo(), b = Kite();
            Assert.Equal((176, 90), (Shout(1, wall, a, b).Shield, Shout(1, wall, a, b).ShieldTicks));
            b.Place = new(9_000, 0);
            Assert.Equal(88, Shout(1, wall, a, b).Shield);
            a.Place = b.Place;
            Assert.Equal((0, 0), (Shout(1, wall, a, b).Shield, Shout(1, wall, a, b).ShieldTicks));
        }

        [Fact]
        public void Two_shouts()
        {
            // Two walls taunt each other on one tick, whoever comes first.
            foreach (bool isBlueFirst in new[] { true, false })
            {
                Fighter blue = new(2, StatTable.Braum, Vanguard), red = Braum(Vanguard);
                if (isBlueFirst) { Shout(10, blue, red); Shout(10, red, blue); }
                else { Shout(10, red, blue); Shout(10, blue, red); }
                Assert.Equal((4, 2), (blue.Memory.TauntedBy(11), red.Memory.TauntedBy(11)));
            }

            // Two of one team on one tick: the nearer one. A newer shout takes the place of an older one.
            Fighter near = new(5, StatTable.Braum, Vanguard) { Place = new(1_000, 0) }, far = Braum(Vanguard);
            far.Place = new(2_000, 0);
            foreach (var order in new[] { new[] { near, far }, new[] { far, near } })
            {
                var victim = Jinwoo();
                foreach (var braum in order) Shout(10, braum, victim);
                Assert.Equal(5, victim.Memory.TauntedBy(11));
                Shout(20, far, victim);
                Assert.Equal(5, victim.Memory.TauntedBy(20)); // the old one, up to the end of this tick
                Assert.Equal((4, 4, 0), (victim.Memory.TauntedBy(21), victim.Memory.TauntedBy(40), victim.Memory.TauntedBy(41)));
            }
        }

        // ---- Kite ----

        [Fact]
        public void The_leap_of_the_hunter()
        {
            Fighter hunter = Kite(Hunter), twin = Kite(Hunter, TwinArrow), foe = Braum();
            Assert.Equal((60, 0, 0), (Land(On(1), hunter, foe).LeapSoonerTicks, Land(On(1, AmountId.ThreadFirst), hunter, foe).LeapSoonerTicks, Land(On(1), Kite(), foe).LeapSoonerTicks));

            Assert.Equal((true, false), (SpecRules.Leapt(hunter.At(10), 10), SpecRules.Leapt(Kite(Longbow).At(10), 10)));
            Assert.False(SpecRules.TakesTwin(hunter.At(12), 12));
            // Without a leap none, with one just once, and only within 68 ticks of the press.
            Assert.False(SpecRules.TakesTwin(twin.At(9), 9));
            foreach (var (start, hasIt) in new[] { (10, true), (77, true), (78, false) })
            {
                SpecRules.Leapt(twin.At(10), 10);
                Assert.Equal((hasIt, false), (SpecRules.TakesTwin(twin.At(start), start), SpecRules.TakesTwin(twin.At(start), start) && hasIt));
            }
        }

        [Fact]
        public void Blood_trail_leads_to_missing_heads()
        {
            Fighter her = Kite(Hunter, BloodTrail);
            int Speed(Fighter who, params (int, Vec2)[] seen) => SpecRules.TrailSpeedBp(who.At(1), default, Direction.From(new Vec2(1, 0)), seen);
            (int, Vec2) ahead = (5, new(10_000, 0)), behind = (6, new(-1_000, 0));
            Assert.Equal((2_000, 0, 0, 0), (Speed(her, behind, ahead), Speed(her, behind), Speed(her, (5, new(10_001, 0))), Speed(Kite(Hunter, TwinArrow), ahead)));
            // 60 degrees to either side.
            Assert.Equal((2_000, 0), (Speed(her, (5, new(1_000, 1_700))), Speed(her, (5, new(1_000, 1_800)))));
            SpecRules.EndTick(her.At(1), new[] { 5 }, false);
            Assert.Equal((0, 2_000), (Speed(her, ahead), Speed(her, ahead, (4, new(500, 0)))));
            for (int i = 0; i < 3; i++) SpecRules.EndTick(her.At(1), new[] { 4, 5, 6 }, false);
            Assert.Equal(0, Speed(her, ahead));
        }

        /// <summary>6% more, 20 points less within 3.5 m, a fifth of the armor gone from 7 m on. Q is no arrow.</summary>
        [Theory]
        [InlineData(3_500, -1_400, 0)]
        [InlineData(3_501, 600, 0)]
        [InlineData(6_999, 600, 0)]
        [InlineData(7_000, 600, 2_000)]
        public void Longbow_by_distance(int mm, int bp, int penetration)
        {
            Fighter her = Kite(Longbow, EagleEye), foe = Braum();
            var arrow = Ask(On(1, mm: mm), her, foe);
            Assert.Equal((bp, penetration), (arrow.AttackerBp, arrow.ArmorPenetrationBp));
            Assert.Equal(bp, SpecRules.AttackerBp(her.Spec, HitWay.Basic, (long)mm * mm, false)); // the same on a gate
            var thread = Ask(On(1, AmountId.ThreadFirst, mm: mm), her, foe);
            Assert.Equal((0, 0), (thread.AttackerBp, thread.ArmorPenetrationBp));
            Assert.Equal(0, Ask(On(1, mm: mm), Kite(Longbow, Nail), foe).ArmorPenetrationBp);
        }

        [Fact]
        public void Nail_slows()
        {
            Fighter her = Kite(Longbow, Nail), foe = Braum();
            (int, int) Slow(Fighter who, AmountId amount) { var left = Land(On(1, amount), who, foe); return (left.SlowBp, left.SlowTicks); }
            Assert.Equal(((3_000, 30), (3_000, 30), (0, 0), (0, 0), (0, 0)), (Slow(her, AmountId.ThreadFirst), Slow(her, AmountId.ThreadLater), Slow(her, 0), Slow(her, AmountId.Rail), Slow(Kite(Longbow, EagleEye), AmountId.ThreadFirst)));
        }

        // ---- Sable, Vex, Mira ----

        [Fact]
        public void Undertow_brings_her_other_buttons_back()
        {
            Fighter her = new(1, StatTable.Sable, Flood), foe = Braum();
            int Q(int cast, AmountId amount = AmountId.SableQ) => Land(On(1, amount, cast, kind: HitKind.Magic), her, foe).OthersSoonerTicks;
            // Three heroes a cast and no more, for each button by itself, however the hits of both come in.
            Assert.Equal(new[] { 30, 30, 30, 30, 0, 30, 30, 30, 0 }, new[] { Q(5), Q(6, AmountId.SableR), Q(5), Q(5), Q(5), Q(6, AmountId.SableR), Q(7), Q(6, AmountId.SableR), Q(6, AmountId.SableR) });
            Assert.Equal((0, -2_000), (Land(On(1), her, foe).OthersSoonerTicks, SpecRules.AttackerBp(her.Spec, HitWay.Ability, 0, false)));
        }

        [Fact]
        public void Lance_pierces_and_comes_a_second_time()
        {
            Fighter her = new(1, StatTable.Sable, Lance, SecondLance), foe = Braum();
            for (int i = 1; i <= 5; i++)
            {
                Land(On(i, i % 2 == 0 ? 0 : AmountId.SableR, kind: HitKind.Magic), her, foe);
                Assert.Equal(32 - 6 * Math.Min(3, i - 1), foe.Of(MagicResist, i));
            }
            Assert.Equal((14, 32), (foe.Of(MagicResist, 5 + 149), foe.Of(MagicResist, 5 + 150)));
            Assert.False(SpecRules.HasSecondLance(her.At(6), 6)); // no Q yet

            Block(On(10, AmountId.SableQ, kind: HitKind.Magic), her, foe); // touched is enough
            bool[] Has(params int[] ticks) => ticks.Select(t => SpecRules.HasSecondLance(her.At(t), t)).ToArray();
            Assert.Equal(new[] { false, true, true, false }, Has(10, 11, 70, 71));
            SpecRules.ThrewSecondLance(her.At(20));
            Land(On(25, AmountId.SableQ, isSecond: true, kind: HitKind.Magic), her, foe);
            Assert.Equal(new[] { false }, Has(26));
            Land(On(30, AmountId.SableQ, kind: HitKind.Magic), her, foe);
            Assert.Equal(new[] { true }, Has(31));
            Land(On(40, AmountId.SableQ, kind: HitKind.Magic), her, foe);
            Assert.Equal(new[] { true }, Has(40)); // still from the first one
            Fighter other = new(1, StatTable.Sable, Lance, LongLance);
            Land(On(30, AmountId.SableQ, kind: HitKind.Magic), other, foe);
            Assert.False(SpecRules.HasSecondLance(other.At(31), 31));
        }

        /// <summary>1% for each 3% of 1,100 health that is missing, at most 25.</summary>
        [Theory]
        [InlineData(1_100, 0)]
        [InlineData(1_068, 0)]     // 2.9%
        [InlineData(1_067, 100)]   // 3%
        [InlineData(550, 1_600)]   // 50%: sixteen steps
        [InlineData(275, 2_500)]   // 75%
        [InlineData(0, 2_500)]
        [InlineData(2_000, 0)]
        public void Smell_of_blood(int health, int bp)
        {
            Fighter vex = new(1, StatTable.Vex, Executioner);
            Assert.Equal((bp, bp), (Ask(On(1, health: health), vex, Braum()).AttackerBp, Ask(On(1, AmountId.VexR, health: health, kind: HitKind.Magic), vex, Braum()).AttackerBp));
            Assert.Equal(0, Ask(On(1, health: health), new(1, StatTable.Vex, HitAndRun), Braum()).AttackerBp);
        }

        [Fact]
        public void An_execution_makes_the_leap_ready()
        {
            Fighter vex = new(1, StatTable.Vex, Executioner), foe = Braum(), other = new(5, StatTable.Kite);
            Assert.False(SpecRules.Takedown(vex.At(5), 4, 5).ResetsE);
            Land(On(100, AmountId.VexLeap), vex, foe);
            Land(On(100, AmountId.VexQ), vex, other);
            Assert.Equal((true, true, false, false), (SpecRules.Takedown(vex.At(100), 4, 100).ResetsE, SpecRules.Takedown(vex.At(190), 4, 190).ResetsE,
                SpecRules.Takedown(vex.At(191), 4, 191).ResetsE, SpecRules.Takedown(vex.At(101), 5, 101).ResetsE));
        }

        /// <summary>30% of 235 is 70: 23, 23 and 24.</summary>
        [Fact]
        public void Bleed()
        {
            Fighter vex = new(1, StatTable.Vex, Executioner, UpgradeId.Bleed), foe = Braum();
            Land(On(10, AmountId.VexLeap, before: 235), vex, foe);
            (int, int, int)[] Pulses() => Enumerable.Range(10, 200).Select(t => (t, SpecRules.Pulse(foe.Memory, t).Damage, SpecRules.Pulse(foe.Memory, t).SourceId)).Where(p => p.Damage > 0).ToArray();
            Assert.Equal(new[] { (40, 23, 1), (70, 23, 1), (100, 24, 1) }, Pulses());
            // A new wound takes the place of the old one, but for its pulse on that very tick. Of two on one tick the larger one counts.
            foreach (var order in new[] { new[] { 90, 100 }, new[] { 100, 90 } })
            {
                var copy = foe.Copy();
                foreach (int before in order) Land(On(40, AmountId.VexLeap, before: before), vex, copy);
                Assert.Equal(new[] { (40, 23), (70, 10), (100, 10), (130, 10) }, Enumerable.Range(40, 200).Select(t => (t, SpecRules.Pulse(copy.Memory, t).Damage)).Where(p => p.Damage > 0));
            }
            // Two equal ones: the lower number, whoever comes first.
            Fighter second = new(2, StatTable.Vex, Executioner, UpgradeId.Bleed);
            foreach (bool isLowFirst in new[] { true, false })
            {
                foe = Braum();
                Land(On(10, AmountId.VexLeap, before: 100), isLowFirst ? vex : second, foe);
                Land(On(10, AmountId.VexLeap, before: 100), isLowFirst ? second : vex, foe);
                Assert.Equal((10, 1), SpecRules.Pulse(foe.Memory, 40));
            }
            foe = Braum();
            Land(On(10, AmountId.VexQ, before: 235), vex, foe);
            Land(On(10, AmountId.VexLeap, before: 235), new(1, StatTable.Vex, Executioner, Arc), foe);
            Assert.Empty(Pulses());
        }

        [Fact]
        public void Blessing()
        {
            Fighter mira = new(1, StatTable.Mira, Healer), friend = Jinwoo();
            for (int i = 1; i <= 3; i++)
            {
                SpecRules.Healed(mira.At(i), friend.Memory, i);
                Assert.Equal((25 + 5 * Math.Min(2, i - 1), 30 + 5 * Math.Min(2, i - 1)), (friend.Of(Armor, i), friend.Of(MagicResist, i)));
            }
            Assert.Equal((35, 25), (friend.Of(Armor, 3 + 119), friend.Of(Armor, 3 + 120)));
            var other = Jinwoo();
            SpecRules.Healed(new Fighter(1, StatTable.Mira).At(1), other.Memory, 1);
            Assert.Equal(25, other.Of(Armor, 2));
        }

        [Fact]
        public void Every_third_bolt_bursts()
        {
            Fighter mira = new(1, StatTable.Mira, Battlemage), a = Braum(), b = new(5, StatTable.Kite);
            bool Bolt(int now, int cast, Fighter target) => Land(On(now, AmountId.MiraBolt, cast, kind: HitKind.Magic), mira, target).IsBurst;
            // One that goes through two is still one bolt.
            Assert.Equal(new[] { false, false, false }, new[] { Bolt(1, 1, a), Bolt(1, 1, b), Bolt(10, 2, a) });
            // The third bursts for both of the tick on which it hits first. PassiveRules.MayAnswer picks one of them. Later ones of the same bolt never.
            Assert.Equal(new[] { true, true, false }, new[] { Bolt(20, 3, a), Bolt(20, 3, b), Bolt(21, 3, a) });
            Assert.Equal(new[] { false, false, true }, new[] { Bolt(30, 4, a), Bolt(40, 5, a), Bolt(50, 6, a) });
            // Her basic and her field are no bolts.
            Assert.False(Land(On(60, AmountId.MiraField, 7, kind: HitKind.Magic), mira, a).IsBurst || Land(On(60), mira, a).IsBurst);
        }

        // ---- all of them ----

        [Fact]
        public void No_passive_hit_sets_anything_off()
        {
            foreach (var spec in SpecTable.All)
                foreach (var upgrade in new[] { spec.LeftUpgrade, spec.RightUpgrade })
                {
                    Fighter one = new(1, spec.Hero, spec.Id, upgrade), foe = new(4, spec.Hero, spec.Id, upgrade);
                    var before = (one.Hash(), foe.Hash());
                    foreach (var kind in new[] { HitKind.Magic, HitKind.True })
                    {
                        var hit = On(5, way: HitWay.Passive, kind: kind);
                        Assert.Equal(default, Ask(hit, one, foe));
                        Assert.Equal(default, Land(hit, one, foe));
                        Block(hit, one, foe);
                    }
                    Assert.Equal(before, (one.Hash(), foe.Hash()));
                }
        }

        [Fact]
        public void Death_takes_the_stacks_and_not_the_hunt()
        {
            Fighter her = Kite(Hunter, TwinArrow), vex = new(4, StatTable.Vex, Executioner, UpgradeId.Bleed), wall = new(5, StatTable.Braum, Vanguard), sable = new(6, StatTable.Sable, Lance);
            SpecRules.EndTick(her.At(5), new[] { 4, 5 }, false);
            SpecRules.Leapt(her.At(10), 10);
            Land(On(10, AmountId.VexLeap, before: 300), vex, her);
            Land(On(10), sable, her);
            Shout(10, wall, her);
            SpecRules.EndTick(her.At(10), Array.Empty<int>(), true);
            Assert.Equal((1, 0, 0, 26, false), (her.Memory.Hunt.Heads, her.Memory.TauntedBy(11), SpecRules.Pulse(her.Memory, 40).Damage, her.Of(MagicResist, 11), SpecRules.TakesTwin(her.At(12), 12)));

            // Mira blessed herself twice and has two charges, Sable has touched somebody with the lance.
            Fighter healer = new(1, StatTable.Mira, Healer), mage = new(2, StatTable.Mira, Battlemage), lance = new(3, StatTable.Sable, Lance, SecondLance), foe = Braum();
            SpecRules.Healed(healer.At(9), healer.Memory, 9);
            SpecRules.Healed(healer.At(10), healer.Memory, 10);
            foreach (int cast in new[] { 71, 72 }) Assert.False(Land(On(10, AmountId.MiraBolt, cast, kind: HitKind.Magic), mage, foe).IsBurst);
            Land(On(10, AmountId.SableQ, 73, kind: HitKind.Magic), lance, foe);
            Assert.Equal((30, true), (healer.Of(Armor, 11), SpecRules.HasSecondLance(lance.At(11), 11)));
            foreach (var who in new[] { healer, mage, lance }) SpecRules.EndTick(who.At(10), Array.Empty<int>(), true);
            Assert.Equal((20, false), (healer.Of(Armor, 11), SpecRules.HasSecondLance(lance.At(11), 11)));
            // The next bolt is the first again, not the third.
            Assert.Equal(new[] { false, false, true }, new[] { 81, 82, 83 }.Select(cast => Land(On(cast, AmountId.MiraBolt, cast, kind: HitKind.Magic), mage, foe).IsBurst));

            Fighter iron = Jinwoo(IronBody), rage = Braum(Warrior);
            Land(On(10), iron, rage);
            foreach (var who in new[] { iron, rage }) SpecRules.EndTick(who.At(10), Array.Empty<int>(), true);
            Assert.Equal((0, 0), (iron.Memory.IronLayers(11), rage.Memory.RageStacks(11)));
        }

        /// <summary>
        /// Six heroes of every spec, several hits, blocks, shouts, heals and deaths on a tick, played in two orders. Every answer and all that is remembered has to be the
        /// same.
        /// </summary>
        [Fact]
        public void The_order_within_a_tick_does_not_matter()
        {
            var random = new Random(118);
            for (int round = 0; round < 150; round++)
            {
                var first = Enumerable.Range(1, 6).Select(id =>
                {
                    var spec = SpecTable.All[random.Next(12)];
                    return new Fighter(id, spec.Hero, spec.Id, random.Next(2) == 0 ? spec.LeftUpgrade : spec.RightUpgrade) { Place = new(random.Next(3) * 2_000, random.Next(3) * 2_000) };
                }).ToArray();
                var second = first.Select(f => f.Copy()).ToArray();
                int now = 1, cast = 100 + 1_000 * round;
                for (int tick = 0; tick < 60; tick++)
                {
                    now += random.Next(12) == 0 ? 130 : 1 + random.Next(8);
                    var things = new List<Func<Fighter[], string>>();
                    foreach (var one in first)
                    {
                        int id = one.Id;
                        // At most one cast of each button a tick, as in the match, and it may hit all three.
                        var hits = one.Hero.Abilities.Where(a => a.Hit != null).Select(a => a.Id).Append(default).OrderBy(_ => random.Next()).Take(1 + random.Next(3)).ToList();
                        // The cross comes long after the jabs.
                        if (hits.Contains(AmountId.Cross)) hits.Remove(AmountId.Jab);
                        foreach (var amount in hits)
                        {
                            int castId = random.Next(3) == 0 ? cast - 6 : ++cast;
                            foreach (int foe in Enumerable.Range(1, 6).Where(f => f <= 3 != id <= 3 && random.Next(2) == 0))
                            {
                                bool isBlocked = random.Next(4) == 0;
                                var hit = On(now, amount, castId, 500 * random.Next(20), random.Next(1_200), random.Next(400));
                                things.Add(all =>
                                {
                                    Fighter his = all[id - 1], theirs = all[foe - 1];
                                    var change = Ask(hit, his, theirs);
                                    string text = $"{hit.Hit.CastId} {amount} {foe}: {change.AttackerBp} {change.CritBp} {change.ArmorPenetrationBp} {change.ThroughGuardBp}";
                                    if (isBlocked) { Block(hit, his, theirs); return text; }
                                    var left = Land(hit, his, theirs);
                                    return $"{text} {left.StingDamage} {left.LeapSoonerTicks} {left.SlowBp} {left.HealsWarrior} {left.IsBurst}";
                                });
                            }
                        }
                        if (one.Spec.Spec == Vanguard && random.Next(3) == 0)
                            things.Add(all => { var heard = Shout(now, all[id - 1], all.Where(f => f.Id <= 3 != id <= 3).ToArray()); return $"{id} {string.Join(',', heard.Taunted)} {heard.Shield}"; });
                        if (one.Spec.Spec == Healer) things.Add(all => { SpecRules.Healed(all[id - 1].At(now), all[id <= 3 ? 0 : 3].Memory, now); return ""; });
                    }
                    // What holds during the tick, wherever it is asked.
                    things.Add(all => string.Join(' ', all.Select(f => $"{SpecRules.IsSteady(f.At(now), now)} {f.Of(Armor, now)} {f.Of(MagicResist, now)} {f.Of(AttackDamage, now)} {SpecRules.Pulse(f.Memory, now)} {f.Memory.TauntedBy(now)} {SpecRules.HasSecondLance(f.At(now), now)}")));

                    string[] a = things.Select(t => t(first)).ToArray();
                    int[] order = Enumerable.Range(0, things.Count).OrderBy(_ => random.Next()).ToArray();
                    var b = new string[things.Count];
                    foreach (int i in order) b[i] = things[i](second);
                    Assert.Equal(a, b);

                    if (random.Next(6) == 0)
                    {
                        int[] dead = Enumerable.Range(1, 6).Where(_ => random.Next(3) == 0).ToArray();
                        foreach (var who in first) SpecRules.EndTick(who.At(now), dead.Where(d => d <= 3 != who.Id <= 3).ToArray(), dead.Contains(who.Id));
                        foreach (var who in second.Reverse()) SpecRules.EndTick(who.At(now), dead.Reverse().Where(d => d <= 3 != who.Id <= 3).ToArray(), dead.Contains(who.Id));
                    }
                    Assert.Equal(first.Select(f => f.Hash()), second.Select(f => f.Hash()));
                }
            }
        }

        [Fact]
        public void Every_field_is_in_the_checksum()
        {
            var tried = new List<string>();
            var her = Kite(Hunter);
            Assert.Empty(StateFields.NotInChecksum(her.Memory, her.Hash, tried));
            // Four of each stack, the chain, two lists by seat, two by button, four numbers, the bolt after a jump, the song, the second lance, the lance, bleeding, taunt, hunt.
            Assert.Equal(4 * 4 + 1 + 2 * 6 + 2 * 4 + 4 + 2 + 3 + 2 + 2 + 5 + 5 + 3, tried.Count);
        }

        [Fact]
        public void A_copy_goes_its_own_way()
        {
            foreach (var spec in SpecTable.All)
            {
                Fighter one = new(1, spec.Hero, spec.Id), foe = Braum(Warrior), copy = one.Copy(), copied = foe.Copy();
                var before = (one.Hash(), foe.Hash());
                Assert.Equal(before, (copy.Hash(), copied.Hash()));
                foreach (var amount in spec.Hero.Abilities.Where(a => a.Hit != null)) Land(On(10, amount.Id, before: 100), copy, copied);
                Land(On(10), copy, copied);
                Block(On(10), copied, copy);
                Assert.Equal(before, (one.Hash(), foe.Hash()));
                Assert.NotEqual(copied.Hash(), foe.Hash());
            }
        }

        [Fact]
        public void Extremes()
        {
            Fighter vex = new(1, StatTable.Vex, Executioner, UpgradeId.Bleed), foe = Braum(Vanguard, UpgradeId.Unbreakable, new StatBonus(Armor, 1_000_000), new StatBonus(Health, 1_000_000));
            Land(On(0, AmountId.VexLeap, before: int.MaxValue), vex, foe);
            Assert.True(SpecRules.Pulse(foe.Memory, 30).Damage > 0);
            Assert.True(Land(On(0), vex, foe).StingDamage > 0);
            Assert.InRange(Ask(On(0, health: int.MaxValue), vex, foe).AttackerBp, 0, 0);
            Assert.True(Shout(0, foe, vex).Shield > 0);
            Assert.InRange(SpecRules.SweepHeal(1_000_000, foe.At(0).Sheet, false), 1, 1_000_000);
            Assert.Throws<ArgumentException>(() => On(1, AmountId.Jab, way: HitWay.Basic));
            Assert.Throws<ArgumentException>(() => On(1, way: HitWay.Ability));
            Assert.Throws<ArgumentOutOfRangeException>(() => On(1, health: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => On(1, before: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SpecHero(101, default, vex.At(0).Sheet, new SpecMemory()));
        }
    }
}
