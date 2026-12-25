using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Specs
{
    /// <summary>Choosing in a match: when, for whom, and what stays (docs/design/TREES.md, "When"). What each spec then does is in SpecEffectTests.</summary>
    public class SpecMatchTests
    {
        private const int Opens = 3_600, Counts = 4_050, UpgradesOpen = 10_800, UpgradesCount = 11_250;

        private static SpecMatch At(int tick, HeroDef? blue = null) => new(blue, tick: tick);

        private static HeroSpec Jinwoo(SpecId spec, UpgradeId upgrade = UpgradeId.None) => new(spec, upgrade);

        [Fact]
        public void A_pick_begins_when_all_begin()
        {
            var match = At(Opens - 1).Send(1, Verb.Choose, 2).Step();
            Assert.Equal(ChoiceRefusal.TooEarly, Assert.Single(match.Last.ChoiceRefusals).Reason);
            match.Send(1, Verb.Choose, 2).Send(4, Verb.Choose, 1).Step();
            Assert.Empty(match.Last.ChoiceRefusals);
            // It is final, and nothing of it is felt yet.
            match.Send(1, Verb.Choose, 1).Step();
            Assert.Equal((1, 3, ChoiceRefusal.AlreadyPicked), (match.Last.ChoiceRefusals[0].Seat + 1, match.Last.ChoiceRefusals[0].Sequence, match.Last.ChoiceRefusals[0].Reason));
            match.Until(Counts);
            Assert.All(match.World.Heroes, h => Assert.Equal(default, h.Spec));
            // Whoever has not chosen gets the left one.
            match.Send(2, Verb.Choose, 2).Step();
            Assert.Equal(ChoiceRefusal.TooLate, Assert.Single(match.Last.ChoiceRefusals).Reason);
            Assert.Equal(new[] { SpecId.KillingBlow, SpecId.IronBody, SpecId.IronBody, SpecId.IronBody, SpecId.IronBody, SpecId.IronBody }, match.World.Heroes.Select(h => h.Spec.Spec));

            // The upgrades, of the spec he has.
            match = match.Copy();
            match.World.Tick = UpgradesOpen;
            match.Send(1, Verb.Choose, 4).Send(2, Verb.Choose, 3).Send(3, Verb.Choose, 4).Until(UpgradesCount);
            Assert.Equal(Jinwoo(SpecId.KillingBlow), match[1].Spec);
            match.Step();
            Assert.Equal(new[] { Jinwoo(SpecId.KillingBlow, UpgradeId.Next), Jinwoo(SpecId.IronBody, UpgradeId.Mountain), Jinwoo(SpecId.IronBody, UpgradeId.Reversal), Jinwoo(SpecId.IronBody, UpgradeId.Mountain) },
                match.World.Heroes.Take(4).Select(h => h.Spec));
        }

        [Fact]
        public void The_dead_choose_too()
        {
            var match = At(Opens).Put(1, 0).Put(4, 1_000).Hit(Opens + 5, 4, 1, 100_000).Until(Opens + 6);
            Assert.False(match[1].IsAlive);
            match.Send(1, Verb.Choose, 2).Until(match.World.EconomyMemory.ReturnTickOf(0) + 1);
            Assert.True(match[1].IsAlive);
            match.Until(Counts).Put(1, 0).Put(4, 1_000).Hit(Counts, 4, 2, 100_000).Until(Counts + 1);
            Assert.Equal((SpecId.KillingBlow, SpecId.IronBody), (match[1].Spec.Spec, match[2].Spec.Spec));
            Assert.Equal((0, false), (match[2].Hp, match[2].IsAlive));
        }

        /// <summary>Ruling R29: the cast goes on as it began.</summary>
        [Fact]
        public void A_cast_goes_to_its_end_first()
        {
            var match = At(Counts - 20).Put(1, 0).Put(4, 2_000).Send(1, Verb.Choose, 2).Send(1, Verb.CastQ, x: 1).Until(Counts - 20 + 57);
            Assert.Equal(default, match[1].Spec);
            Assert.Equal(new[] { 5, 14, 23, 32, 48 }, match.Damage(1, 4).Select(d => d.Tick - (Counts - 20)));
            match.Step();
            Assert.Equal((SpecId.KillingBlow, (ActiveCast?)null), (match[1].Spec.Spec, match[1].Cast));
        }

        [Fact]
        public void Health_and_cooldowns_follow()
        {
            var match = At(Counts - 1, BraumKit.Practice);
            int max = match[1].MaxHp;
            match[1].Hp = max - 10;
            match[1].Abilities[(int)AbilitySlot.W] = new AbilityState(0, Counts + 150, 0);
            match[2].Abilities[(int)AbilitySlot.W] = new AbilityState(0, Counts + 150, 0);
            match.World.Choices = match.World.Choices.Pick(Opens, 1, new ChoiceNode(ChoiceSide.Right)).Next;
            match.Until(Counts + 1);
            // The Warrior has 4% less, and what is above that is gone. For the Vanguard half of 300 is half of 360.
            Assert.Equal(SpecId.Warrior, match[1].Spec.Spec);
            Assert.Equal(max * 96 / 100, match[1].MaxHp);
            Assert.Equal((match[1].MaxHp, max), (match[1].Hp, match[1].HighestMaxHp));
            Assert.Equal((Counts + 150, Counts + 180), (match[1].Abilities[(int)AbilitySlot.W].NextChargeTick, match[2].Abilities[(int)AbilitySlot.W].NextChargeTick));
            Assert.Equal(SpecId.Vanguard, match[2].Spec.Spec);
        }

        [Fact]
        public void Only_in_a_match_and_only_what_there_is()
        {
            var match = At(Opens);
            foreach (int bad in new[] { 0, 5, -1, int.MaxValue }) match.Send(1, Verb.Choose, bad);
            match.Step();
            Assert.Equal(Enumerable.Repeat(RejectReason.UnknownChoice, 4), match.Last.Rejections.Select(r => r.Reason));
            var duel = new SpecMatch(tick: Opens, isDuel: true).Send(1, Verb.Choose, 1).Step();
            Assert.Equal(RejectReason.UnknownVerb, Assert.Single(duel.Last.Rejections).Reason);
            Assert.All(duel.Until(Counts + 10).World.Heroes, h => Assert.Equal(default, h.Spec));
        }

        /// <summary>A copy goes on the same, and a recording has the picks in it.</summary>
        [Fact]
        public void Played_again_it_is_the_same()
        {
            var map = new NamedMap("test-map", TestField.Map);
            var kits = new[] { JinwooKit.Practice, BraumKit.Practice, KiteKit.Practice };
            var simulation = new Simulation(5, kits.Concat(kits).ToArray(), map.Map);
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current, map: map);
            var random = new RandomStream(3, "specs");
            var world = simulation.World;
            var next = new int[6];
            WorldState? halfway = null;
            Simulation? other = null;
            for (int tick = 0; tick < Counts + 1_500; tick++)
            {
                var orders = new List<StampedCommand>();
                for (int seat = 0; seat < 6; seat++)
                {
                    void Send(Verb verb, int target, Vec2 aim) => orders.Add(new StampedCommand(tick, new Command(seat, ++next[seat], 0, verb, target, aim.X, aim.Y)));
                    if (tick == Opens + 10 * seat && seat != 4) Send(Verb.Choose, 1 + (seat + 1) % 2, default);
                    if (tick % 5 != 0 || tick < Counts - 400) continue;
                    // All in the middle, everything on everybody.
                    if (random.Next(3) == 0) Send(Verb.AttackTarget, 1 + (seat / 3 * 3 + 3 + random.Next(3)) % 6, default);
                    else if (random.Next(3) == 0) Send(Verb.CastQ + random.Next(4), 0, new Vec2(random.Next(2_001) - 1_000, random.Next(2_001) - 1_000));
                    else Send(Verb.Move, 0, new Vec2(random.Next(6_000) - 3_000, random.Next(6_000) - 3_000));
                }
                recorder.Step(orders);
                other?.Step(orders);
                if (tick == Counts + 700)
                {
                    halfway = world.Clone();
                    other = new Simulation(halfway, map.Map);
                }
            }
            Assert.Equal(new[] { SpecId.KillingBlow, SpecId.Warrior, SpecId.Longbow, SpecId.IronBody, SpecId.Warrior, SpecId.Hunter }, world.Heroes.Select(h => h.Spec.Spec));
            Assert.Equal(TestWorlds.Checksum(world), TestWorlds.Checksum(halfway!));
            Assert.Empty(StateDiff.Fields(world.Heroes.Select(h => h.Memory).ToArray(), halfway!.Heroes.Select(h => h.Memory).ToArray()));

            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var replay, out _));
            Assert.Equal(5, replay!.Commands.Count(c => c.Stamped.Command.Verb == Verb.Choose));
            var verdict = ReplayVerifier.Verify(replay, RulesVersion.Current, map);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }

        /// <summary>The sheet is kept for speed. It has to be the one that anybody would make from the rest of the state.</summary>
        [Fact]
        public void The_sheet_always_follows()
        {
            var match = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 1_500).Take(1, SpecId.Warrior).Take(4, SpecId.IronBody);
            for (int i = 0; i < 40; i++) match.Hit(10 + 7 * i, i % 3 == 0 ? 4 : 1, i % 3 == 0 ? 1 : 4, 5);
            for (int tick = 0; tick < 600; tick++)
            {
                if (tick == 200) match[1].Gain(50_000);
                if (tick % 90 == 45) match[1].Trade(bag => tick % 180 == 45 ? bag.Buy(ItemId.IronSpike, 50_000, isOpen: true) : bag.Sell(1, isOpen: true));
                match.Step();
                foreach (int id in new[] { 1, 4 })
                {
                    var hero = match[id];
                    var sources = new List<StatStack>();
                    hero.Bag.AddStats(sources);
                    SpecRules.AddStats(hero.Spec, hero.Memory, tick, sources);
                    var fresh = new StatSheet(hero.Kit.Stats!, hero.Level, sources);
                    foreach (var stat in Enum.GetValues<StatKind>()) Assert.Equal(fresh[stat], hero.Sheet![stat]);
                }
            }
        }
    }
}
