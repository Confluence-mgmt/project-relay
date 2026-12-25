using Relay.Sim;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Combat
{
    /// <summary>
    /// Armor, magic resist, levels and growing units in a running match (docs/design/STATS.md). Every number here was worked out by hand from the tables of that page,
    /// not by the code: amounts are 4% of the first value more for each level, the ultimate 25% on top at level 9, and what is left is times 100 / (100 + resist), to the
    /// nearest whole number.
    /// </summary>
    public class CombatTests
    {
        private static HeroDef Kit(string name) => name switch { "Jinwoo" => JinwooKit.Practice, "Braum" => BraumKit.Practice, _ => KiteKit.Practice };

        /// <summary>Everything that hurts, of all three, on all three. Both at level 1, and both at level 10.</summary>
        [Theory]
        [InlineData("Jinwoo", Verb.AttackTarget, "Jinwoo", "80", "92")]
        [InlineData("Jinwoo", Verb.AttackTarget, "Braum", "74", "83")]
        [InlineData("Jinwoo", Verb.AttackTarget, "Kite", "85", "98")]
        [InlineData("Jinwoo", Verb.CastQ, "Jinwoo", "44 44 44 44 160", "54 54 54 54 197")]
        [InlineData("Jinwoo", Verb.CastQ, "Braum", "41 41 41 41 148", "48 48 48 48 178")]
        [InlineData("Jinwoo", Verb.CastQ, "Kite", "47 47 47 47 169", "57 57 57 57 211")]
        [InlineData("Jinwoo", Verb.CastR, "Jinwoo", "154", "232")]
        [InlineData("Jinwoo", Verb.CastR, "Braum", "152", "225")]
        [InlineData("Jinwoo", Verb.CastR, "Kite", "159", "239")]
        [InlineData("Braum", Verb.AttackTarget, "Jinwoo", "74", "83")]
        [InlineData("Braum", Verb.AttackTarget, "Braum", "68", "75")]
        [InlineData("Braum", Verb.AttackTarget, "Kite", "78", "88")]
        [InlineData("Braum", Verb.CastQ, "Jinwoo", "124", "152")]
        [InlineData("Braum", Verb.CastQ, "Braum", "115", "137")]
        [InlineData("Braum", Verb.CastQ, "Kite", "131", "163")]
        [InlineData("Braum", Verb.CastE, "Jinwoo", "77", "98")]
        [InlineData("Braum", Verb.CastE, "Braum", "76", "95")]
        [InlineData("Braum", Verb.CastE, "Kite", "79", "101")]
        [InlineData("Braum", Verb.CastR, "Jinwoo", "131", "196")]
        [InlineData("Braum", Verb.CastR, "Braum", "129", "191")]
        [InlineData("Braum", Verb.CastR, "Kite", "135", "202")]
        [InlineData("Kite", Verb.AttackTarget, "Jinwoo", "61", "71")]
        [InlineData("Kite", Verb.AttackTarget, "Braum", "56", "64")]
        [InlineData("Kite", Verb.AttackTarget, "Kite", "64", "76")]
        [InlineData("Kite", Verb.CastQ, "Jinwoo", "116", "143")]
        [InlineData("Kite", Verb.CastQ, "Braum", "107", "129")]
        [InlineData("Kite", Verb.CastQ, "Kite", "123", "153")]
        [InlineData("Kite", Verb.CastR, "Jinwoo", "248", "362")]
        [InlineData("Kite", Verb.CastR, "Braum", "230", "326")]
        [InlineData("Kite", Verb.CastR, "Kite", "263", "387")]
        public void What_everybody_does_to_everybody(string attacker, Verb verb, string target, string first, string last)
        {
            foreach (var (level, expected) in new[] { (1, first), (10, last) })
            {
                var match = new PracticeMatch(Kit(attacker), Kit(target), new Vec2(verb == Verb.CastR && attacker == "Braum" ? 4_500 : 1_500, 0));
                foreach (var hero in match.World.Heroes) hero.RaiseTo(level);
                match.At(0, verb, 4_000, target: verb == Verb.AttackTarget ? 4 : EntityIds.None).Until(20);
                match.At(20, Verb.Stop).Until(80);
                Assert.Equal(expected, string.Join(" ", match.LossesOf(match.Enemy).Select(l => l.Amount)));
            }
        }

        [Fact]
        public void A_block_counts_what_came_and_not_what_would_have_hurt() // ruling R117
        {
            // 300 are four steps, whoever has how much armor. 240 of them would have hurt him at level 1.
            foreach (int level in new[] { 1, 10 })
            {
                var match = new PracticeMatch(JinwooKit.Practice, new HeroDef(5_000, 5_500, 500, new BasicAttackDef(300, 2_000, 30, 6, 0)), new Vec2(1_500, 0));
                match.Hero.RaiseTo(level);
                match.At(0, Verb.CastW, 1_000).At(0, Verb.AttackTarget, target: 1, seat: 3).Until(7);
                Assert.Equal(300, Assert.Single(match.Events, e => e.Kind == SimEventKind.Blocked).Amount);
                Assert.Equal(4_000, match.Hero.DamageBuff!.Value.BonusBp);
                Assert.Empty(match.LossesOf(match.Hero));
            }
        }

        /// <summary>Minute 10: a minion has 40% more health for a hero, a camp 50%. Among themselves nothing changes, and gates have no armor before all that items do is alive.</summary>
        [Fact]
        public void Units_grow_against_heroes_only()
        {
            foreach (var (tick, minion, camp) in new[] { (301, 100, 100), (1_799, 100, 100), (1_800, 96, 95), (18_000, 71, 67) })
            {
                var battle = new UnitBattle(hero: JinwooKit.Practice).Until(tick);
                battle.World.TryFind(WestFang, out var fang);
                battle.World.Heroes[0].Position = fang.Place; // only from inside its ring
                int red = battle.Minion(Team.Red, 1_000, 0), blue = battle.Minion(Team.Blue, 2_000, 0);
                battle.Units.At(tick, t =>
                {
                    t.Hits.Add(new PendingHit(1, 1, red, 100));
                    t.Hits.Add(new PendingHit(2, blue, red, 100));
                    t.Hits.Add(new PendingHit(3, 1, WestFang, 100));
                    t.Hits.Add(new PendingHit(4, 1, RedUpperGate, 1_000)); // alone: 15%
                });
                battle.Until(tick + 1);
                Assert.Equal(new[] { (red, minion), (red, 100), (WestFang, camp), (RedUpperGate, 150) }, battle.Hits.Select(h => (h.Target, h.Amount)));
            }
        }

        /// <summary>And they hit heroes harder, 4% for each minute, on the real loop with the real lanes and camps. Jinwoo has 25 armor and 30 magic resist.</summary>
        [Theory]
        [InlineData(RedUpperGate, 40, 116)] // 145 / 1.25
        [InlineData(RedUpperGate, 3_610, 125)] // 108% are 156
        [InlineData(WestFang, 301, 32)] // 40 / 1.25
        [InlineData(WestFang, 3_610, 34)] // 43 / 1.25
        [InlineData(WestEmber, 301, 38)] // fire: 50 / 1.3
        [InlineData(WestEmber, 3_610, 42)] // 54 / 1.3
        [InlineData(EntityIds.None, 40, 21)] // a minion: 26 / 1.25
        [InlineData(EntityIds.None, 3_610, 22)] // 28 / 1.25
        public void Units_hit_heroes_harder(int source, int from, int expected)
        {
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray());
            var idle = new IdleStages();
            var match = new Simulation(world, new StageSet { Economy = idle, Ending = idle }, field: TestField.Crossroads);
            while (world.Tick < from) match.Step(Array.Empty<StampedCommand>());
            var hero = world.Heroes[0];
            var orders = new List<StampedCommand>();
            if (source == RedUpperGate) hero.Position = new Vec2(38_000, 26_000);
            else if (source == EntityIds.None)
            {
                hero.Position = new Vec2(20_000, 26_000); // on its road
                source = world.SpawnMinion(UnitKind.MeleeMinion, Team.Red, SmithLane.Upper, new Vec2(20_000 + 1_200, 26_000), Direction.From(new Vec2(-1, 0)));
            }
            else
            {
                Assert.True(world.TryFind(source, out var camp));
                hero.Position = camp.Place - new Vec2(1_500, 0);
                orders.Add(new StampedCommand(from, new Command(0, 1, 0, Verb.AttackTarget, source, 0, 0)));
            }
            for (int i = 0; i < 300; i++)
            {
                foreach (var e in match.Step(orders).Events)
                    if (e.Kind == SimEventKind.Damage && (e.SourceId, e.TargetId) == (source, 1))
                    {
                        Assert.Equal(expected, e.Amount);
                        return;
                    }
                orders.Clear();
            }
            Assert.Fail("Nothing hit him.");
        }

        /// <summary>But each other as on the first tick, or waves would push another way every minute. A melee minion does 26, a ranged one 32.</summary>
        [Theory]
        [InlineData(UnitKind.MeleeMinion, 1_200, 26)]
        [InlineData(UnitKind.RangedMinion, 4_000, 32)]
        public void Units_hit_each_other_as_ever(UnitKind kind, int distance, int expected)
        {
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray());
            var idle = new IdleStages();
            var match = new Simulation(world, new StageSet { Economy = idle, Ending = idle }, field: TestField.Crossroads);
            while (world.Tick < 3_610) match.Step(Array.Empty<StampedCommand>());
            int red = world.SpawnMinion(kind, Team.Red, SmithLane.Upper, new Vec2(20_000 + distance, 26_000), Direction.From(new Vec2(-1, 0)));
            int blue = world.SpawnMinion(UnitKind.MeleeMinion, Team.Blue, SmithLane.Upper, new Vec2(20_000, 26_000), Direction.From(new Vec2(1, 0)));
            var hit = Enumerable.Range(0, 200).SelectMany(_ => match.Step(Array.Empty<StampedCommand>()).Events.ToArray()).First(e => e.Kind == SimEventKind.Damage && e.SourceId == red && e.TargetId == blue);
            Assert.Equal(expected, hit.Amount);
        }

        /// <summary>Thread at level 10: 136% of 145 on the first, of 95 on all behind him, and 18 + 9 x 1.25 armor of a Kite is 29.</summary>
        [Fact]
        public void Everybody_a_shot_goes_through_feels_the_level()
        {
            var world = new WorldState(1, Enumerable.Repeat(KiteKit.Practice, 6).ToArray());
            foreach (var hero in world.Heroes)
            {
                hero.RaiseTo(10);
                hero.Position = new Vec2(0, 20_000 + 2_000 * hero.Seat);
            }
            (world.Heroes[0].Position, world.Heroes[3].Position, world.Heroes[4].Position) = (default, new Vec2(2_000, 0), new Vec2(5_000, 0));
            var match = new Simulation(world);
            var hits = new List<(int, int)>();
            for (int i = 0; i < 30; i++)
                hits.AddRange(match.Step(i == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastQ, 0, 5_000, 0)) } : Array.Empty<StampedCommand>())
                    .Events.Where(e => e.Kind == SimEventKind.Damage).Select(e => (e.TargetId, e.Amount)));
            Assert.Equal(new[] { (4, 153), (5, 100) }, hits); // 197 and 129
        }

        private sealed class ArmoredGates : CombatStage
        {
            protected override int GateArmorPerMinute => StatTable.GateArmorWithItems;
        }

        /// <summary>A real blow in a running match, with the armor that waits for the rest of the items: it reaches the hit, and only later.</summary>
        [Fact]
        public void A_gate_with_armor_loses_less_at_ten_minutes()
        {
            Assert.Equal((150, 68), (Blow(301, new ArmoredGates()), Blow(18_000, new ArmoredGates()))); // 1,000 alone is 150, and 100 of 220 of it
            Assert.Equal(150, Blow(18_000, new CombatStage()));

            static int Blow(int tick, CombatStage combat)
            {
                var strong = new HeroDef(5_000, 5_500, 500, new BasicAttackDef(1_000, 2_000, 30, 6, 0));
                var battle = new UnitBattle(hero: strong, combat: combat).Until(tick);
                battle.World.TryFind(RedUpperGate, out var gate);
                battle.Place(0, gate.Place.X - 2_600, gate.Place.Y).Send(0, Verb.AttackTarget, RedUpperGate).Until(tick + 90);
                return battle.Hits.First(h => h.Target == RedUpperGate).Amount;
            }
        }

        /// <summary>A gate takes less from a hero with every minute, once there are items. Never from a minion.</summary>
        [Fact]
        public void The_armor_of_a_gate_is_for_heroes()
        {
            const int late = 18_000; // 10:00, so 120 armor
            Assert.Equal((120, 0), (UnitGrowth.GateArmorAgainst(1, late, StatTable.GateArmorWithItems), UnitGrowth.GateArmorAgainst(101, late, StatTable.GateArmorWithItems)));
            Assert.Equal(0, UnitGrowth.GateArmorAgainst(1, late)); // not yet, see StatTable

            var wave = new[] { new LaneUnit(101, UnitKind.MeleeMinion, Team.Blue, new Vec2(1_000, 0)) };
            var gate = StructureState.AtStart(UnitKind.Gate).Act(0, new LaneUnit(RedUpperGate, UnitKind.Gate, Team.Red, default), wave).Next;
            // 100 of 220 is 45, and a block's 40% more is in the one rounding.
            Assert.Equal((100, 45, 64), (gate.Hit(0, 100, 10_000).Taken, gate.Hit(0, 100, 10_000, 120).Taken, gate.Hit(0, 100, 14_000, 120).Taken));
        }

        [Fact]
        public void The_fountain_and_the_Smith_ask_for_no_armor()
        {
            // 15% and 12% of his whole health. 1,222 at level 10: 183 and 146.
            foreach (var (level, strike, thrownBack) in new[] { (1, 132, 105), (10, 183, 146) })
                foreach (var (shot, kind, expected) in new[] { (SmithWaves.Strike, WaveKind.Strike, strike), (SmithWaves.Return, WaveKind.Return, thrownBack) })
                {
                    var match = new PracticeMatch(JinwooKit.Practice, JinwooKit.Practice);
                    match.Hero.RaiseTo(level);
                    match.World.FireShot(EntityIds.Smith, 1, Team.Blue, shot, new Vec2(4_000, 0), Direction.From(new Vec2(-1, 0)), HitKind.True, wave: kind);
                    Assert.Equal(expected, Assert.Single(match.Until(20).LossesOf(match.Hero)).Amount);
                }

            var hit = new WorldState(1, Enumerable.Repeat(BraumKit.Hero, 6).ToArray()) { Tick = 10 };
            var tick = new TickData();
            tick.Hits.Add(new PendingHit(1, RedCore, 1, 250, kind: HitKind.True, canBeBlocked: false));
            new CombatStage().ResolveHits(hit, tick);
            Assert.Equal(1_100 - 250, hit.Heroes[0].Hp);
        }

        [Fact]
        public void A_kit_that_disagrees_with_its_stats_is_refused()
        {
            HeroDef Made(int jab, AmountId name) => HeroDef.With(StatTable.Jinwoo, 500, 0, q: new AbilityDef(210, 57, strikes: new StrikeDef(5, 4, 9, jab, 2_800, 40, amount: name)));
            Assert.Equal(880, Made(55, AmountId.Jab).MaxHp);
            Assert.Throws<ArgumentException>(() => Made(56, AmountId.Jab));
            Assert.Throws<ArgumentException>(() => Made(155, AmountId.Sweep)); // not his
            Assert.Throws<ArgumentException>(() => Made(55, default));
            Assert.Throws<ArgumentException>(() => new HeroDef(881, 5_500, 500, JinwooKit.Hero.Basic, stats: StatTable.Jinwoo));
        }
    }
}
