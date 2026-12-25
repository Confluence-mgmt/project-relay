using Relay.Sim;
using Relay.Sim.Tests.Specs;
using Relay.Sim.Tests.World;
using static Relay.Sim.ItemId;

namespace Relay.Sim.Tests.Items
{
    /// <summary>What full items do in a running match (docs/design/ITEMS.md, "The 20 items"). The rules by themselves are in PassiveTests, buying is in BuyingTests.</summary>
    public class PassivesAliveTests
    {
        /// <summary>The first tick. Late enough that nothing at the beginning matters, and long before the specs.</summary>
        private const int T = 301, Never = 1_000_000;

        private static SpecMatch Match(HeroDef? blue = null, HeroDef? red = null, int tick = T) => new(blue, red, tick);

        /// <summary>He has these items, and all the health they give.</summary>
        private static SpecMatch Own(SpecMatch match, int id, params ItemId[] items)
        {
            var hero = match[id];
            hero.Carry(new HeroBag(items.Concat(Enumerable.Repeat(None, ItemTable.SlotCount)).Take(ItemTable.SlotCount).ToArray(), 0));
            hero.Trade(_ => ShopRefusal.None);
            hero.Hp = hero.MaxHp;
            return match;
        }

        private static int Of(SpecMatch match, int id, StatKind stat) => match[id].Sheet![stat];

        private static int Share(int amount, int bp) => amount * bp / 10_000;

        /// <summary>What one hit takes from him, with everything that is in the formula.</summary>
        private static int On(SpecMatch match, int target, int damage, int attackerBp = 10_000, int targetBp = 10_000, HitKind kind = HitKind.Physical) =>
            StatFormulas.Damage(damage, attackerBp, targetBp, match[target].ResistTo(kind));

        private static int[] Amounts(SpecMatch match, int source, int target) => match.Damage(source, target).Select(d => d.Amount).ToArray();

        private static IEnumerable<SimEvent> Told(SpecMatch match, SimEventKind kind) => match.Events.Where(e => e.Kind == kind);

        // ---- fighters

        [Fact]
        public void Grudge_and_Storm_grow_with_hits()
        {
            var match = Own(Match().Put(1, 0).Put(4, 1_500), 1, Grudgebearer, Stormstring);
            int damage = match[1].BasicDamage, speed = Of(match, 1, StatKind.AttackSpeed);
            for (int i = 0; i < 7; i++) match.Hit(T + i, 1, 4, 1);
            match.Until(T + 1);
            // Of the next tick on, whatever else happens on this one.
            Assert.Equal((damage, speed), (match[1].BasicDamage, Of(match, 1, StatKind.AttackSpeed)));
            match.Step();
            Assert.Equal((damage + 2, speed + 400), (match[1].BasicDamage, Of(match, 1, StatKind.AttackSpeed)));
            match.Until(T + 8);
            Assert.Equal((damage + 10, speed + 2_000), (match[1].BasicDamage, Of(match, 1, StatKind.AttackSpeed)));
            Assert.Equal(match[1].Kit.BasicHundredthsWith(match[1].Sheet), match[1].BasicHundredths);
            // The last one was on T + 6. Storm lasts 90 ticks, Grudge 120.
            match.Until(T + 6 + 90);
            Assert.Equal(speed + 2_000, Of(match, 1, StatKind.AttackSpeed));
            match.Step();
            Assert.Equal((damage + 10, speed), (match[1].BasicDamage, Of(match, 1, StatKind.AttackSpeed)));
            Assert.Equal(damage, match.Until(T + 6 + 121)[1].BasicDamage);

            // An ability is a hit too, but no basic. Units give nothing.
            var other = Own(Match().Put(1, 0).Put(4, 1_500), 1, Grudgebearer, Stormstring).Hit(T, 1, 4, 1, AmountId.Jab).Until(T + 2);
            Assert.Equal((damage + 2, speed), (other[1].BasicDamage, Of(other, 1, StatKind.AttackSpeed)));
            var alone = Own(new SpecMatch().Put(1, 0), 1, Grudgebearer, Stormstring);
            int minion = alone.World.SpawnMinion(UnitKind.MeleeMinion, Team.Red, SmithLane.Upper, new Vec2(1_500, 0), Direction.From(new Vec2(-1, 0)));
            Assert.Equal(damage, alone.Hit(5, 1, minion, 1).Until(7)[1].BasicDamage);
        }

        [Fact]
        public void A_block_is_answered_once()
        {
            var match = Own(Match().Put(1, 0).Put(4, 1_500).Put(5, 1_000), 1, Counterweight);
            int more = Share(match[4].MaxHp, 800);
            match[1].Guard = new GuardWindow(Never, Direction.From(new Vec2(1, 0)), 0, false);
            // On the tick of the block he has it not yet. Then the nearest of two gets it, and the next hit has nothing.
            match.Hit(T, 4, 1, 20).Hit(T, 1, 4, 50).Hit(T + 3, 1, 4, 50).Hit(T + 3, 1, 5, 50).Hit(T + 4, 1, 4, 50).Hit(T + 4, 1, 5, 50).Until(T + 6);
            Assert.Single(Told(match, SimEventKind.Blocked));
            Assert.Equal(Enumerable.Repeat(On(match, 4, 50), 3), Amounts(match, 1, 4));
            Assert.Equal(new[] { On(match, 5, 50 + more), On(match, 5, 50) }, Amounts(match, 1, 5));

            // Four seconds, and only against heroes and with fists.
            foreach (var (after, kind, isAnswer) in new[] { (119, HitKind.Physical, true), (120, HitKind.Physical, false), (5, HitKind.Magic, false) })
            {
                match = Own(Match().Put(1, 0).Put(4, 1_500), 1, Counterweight);
                match[1].Guard = new GuardWindow(Never, Direction.From(new Vec2(1, 0)), 0, false);
                match.Hit(T, 4, 1, 20).Hit(T + after, 1, 4, 50, kind: kind).Until(T + after + 1);
                Assert.Equal(On(match, 4, isAnswer ? 50 + more : 50, kind: kind), Assert.Single(Amounts(match, 1, 4)));
            }
        }

        [Fact]
        public void Unfallen_jumps_up_once_a_minute()
        {
            var match = Own(Match().Put(1, 0).Put(4, 1_500), 4, UnfallenSash);
            int max = match[4].MaxHp, shield = Share(max, 1_200);
            match[4].Hp = max * 35 / 100 + 3;
            // The first leaves him above 35%. The second does not, and the third, on the same tick, meets the shield.
            match.Hit(T, 1, 4, 1).Hit(T + 1, 1, 4, 10).Hit(T + 1, 1, 4, 20).Until(T + 1);
            Assert.Empty(match[4].Shields);
            match.Step();
            Assert.Equal(new[] { shield }, Told(match, SimEventKind.ShieldGained).Select(e => e.Amount));
            Assert.Equal((shield - On(match, 4, 20), T + 1 + 90), (match[4].Shields[0].Amount, match[4].Shields[0].EndTick));
            Assert.Equal(2, Amounts(match, 1, 4).Length);
            match.Hit(T + 1_800, 1, 4, 1).Hit(T + 1_801, 1, 4, 1).Until(T + 1_801);
            match[4].Hp = 50;
            Assert.Single(Told(match, SimEventKind.ShieldGained));
            match.Step();
            Assert.Equal(2, Told(match, SimEventKind.ShieldGained).Count());
        }

        // ---- tanks

        [Fact]
        public void Sting_hurts_whoever_punches_and_never_kills()
        {
            var match = Own(Match().Put(1, 0).Put(4, 1_500), 4, NettleMail);
            int sting = 8 + Share(match[4].Sheet!.FromItems(StatKind.Armor), 1_000);
            match.Hit(T, 1, 4, 10).Hit(T + 1, 1, 4, 10, AmountId.Jab).Until(T + 2);
            Assert.Equal((T, On(match, 1, sting, kind: HitKind.Magic)), Assert.Single(match.Damage(4, 1)));
            Assert.Equal(SimEventFlags.Passive, Told(match, SimEventKind.Damage).Single(e => e.SourceId == 4).Flags);
            // One is left, whatever comes on one tick, his shield counts, and nothing of it is a fight for the one with the mail.
            match[1].Hp = 3;
            match[1].Shields = new[] { new Shield(2, Never) };
            match.Hit(T + 2, 1, 4, 10).Hit(T + 2, 1, 4, 10).Until(T + 3);
            Assert.Equal((1, 0), (match[1].Hp, match[1].Shields.Length));
            Assert.Empty(match.Hit(T + 3, 1, 4, 10).Until(T + 4).Last.Deaths);
        }

        /// <summary>Else a tank who is hit under a gate would have it on him for his mail.</summary>
        [Fact]
        public void Nobody_comes_to_help_because_of_a_passive()
        {
            foreach (int attacker in new[] { 4, 1 })
            {
                // Under the red gate, which has a ram nearer to it. Red hits blue and is stung, or blue hits red.
                var idle = new IdleStages();
                var world = new WorldState(7, Enumerable.Repeat(JinwooKit.Practice, 6).ToArray());
                var simulation = new Simulation(world, new StageSet { Camps = idle, Economy = idle, Ending = idle }, TestField.Map, TestField.Crossroads);
                world.Heroes[0].Carry(new HeroBag(new[] { None, NettleMail, None, None, None, None }, 0));
                (world.Heroes[0].Position, world.Heroes[3].Position) = (new Vec2(39_000, 26_000), new Vec2(40_500, 26_000));
                int ram = world.SpawnMinion(UnitKind.SiegeRam, Team.Blue, SmithLane.Upper, new Vec2(41_500, 28_500), Direction.From(new Vec2(1, 0)));
                var events = new List<SimEvent>();
                while (world.Tick < 100)
                {
                    var orders = new[] { new StampedCommand(world.Tick, new Command(attacker - 1, 1, 0, Verb.AttackTarget, 5 - attacker, 0, 0)) };
                    events.AddRange(simulation.Step(world.Tick == 40 ? orders : Array.Empty<StampedCommand>()).Events);
                }
                Assert.Contains(events, e => e.SourceId == 1 && e.TargetId == 4 && e.Kind == SimEventKind.Damage && e.Flags == (attacker == 4 ? SimEventFlags.Passive : SimEventFlags.None));
                Assert.Equal(attacker == 4 ? new[] { ram } : new[] { ram, 1 },
                    events.Where(e => e.SourceId == TestField.RedUpperGate && e.Kind == SimEventKind.AttackStarted).Select(e => e.TargetId).Distinct());
            }
        }

        [Fact]
        public void Hush_weakens_the_first_ability()
        {
            var match = Own(Match().Put(1, 0).Put(4, 1_500), 4, Hushcloak);
            // A basic is none. Both hits of the first ability, the second one not, and the pause begins anew with each.
            match.Hit(T, 1, 4, 100).Hit(T + 5, 1, 4, 100, AmountId.Jab, 900).Hit(T + 9, 1, 4, 100, AmountId.Jab, 900).Hit(T + 12, 1, 4, 100, AmountId.Cross, 901)
                .Hit(T + 311, 1, 4, 100, AmountId.Cross, 902).Hit(T + 611, 1, 4, 100, AmountId.Cross, 903).Until(T + 612);
            int full = On(match, 4, 100), less = On(match, 4, 100, targetBp: 6_000);
            Assert.Equal(new[] { full, less, less, full, full, less }, Amounts(match, 1, 4));
        }

        [Fact]
        public void Slow_Blood_waits_for_calm()
        {
            var match = Own(Match().Put(1, 0).Put(4, 60_000), 1, Slowheart);
            int each = Share(match[1].MaxHp, 200);
            match.Hit(T, 4, 1, 300).Until(T + 1);
            int hp = match[1].Hp;
            match.Until(T + 150);
            Assert.InRange(match[1].Hp, hp + 4, hp + 5); // the point a second that everybody has
            match.Step();
            Assert.InRange(match[1].Hp, hp + each + 4, hp + each + 5);
            match.Until(T + 150 + 61);
            Assert.InRange(match[1].Hp, hp + 3 * each + 6, hp + 3 * each + 7);

            // A minion is enough to end it, and a healing cut counts.
            match.Hit(T + 215, 104, 1, 1).Until(T + 216);
            hp = match[1].Hp;
            Assert.InRange(match.Until(T + 215 + 150)[1].Hp, hp + 4, hp + 5);
        }

        [Fact]
        public void One_banner_helps_everybody_near()
        {
            foreach (bool two in new[] { false, true })
            {
                var match = Own(Match().Put(1, 0).Put(4, 1_500).Put(5, 1_500, 6_000).Put(6, 1_500, 6_001), 4, OathBanner);
                if (two) Own(match, 6, OathBanner);
                foreach (int target in new[] { 4, 5, 6 }) match.Hit(T, 1, target, 1_00).Hit(T + 1, 104, target, 100).Hit(T + 2, 1, target, 100, kind: HitKind.True);
                match.Until(T + 3);
                foreach (int target in new[] { 4, 5, 6 })
                {
                    int less = On(match, target, 100, targetBp: target < 6 || two ? 9_400 : 10_000);
                    Assert.Equal(new[] { less, 100 }, Amounts(match, 1, target));
                    Assert.Equal(new[] { less }, Amounts(match, 104, target));
                }
            }
        }

        // ---- marksmen

        /// <summary>Real arrows: about one of four, for 230%, told when it lands. At a gate nobody throws any dice.</summary>
        [Fact]
        public void Crits_come_by_chance_and_are_told_when_they_land()
        {
            var match = Own(Match(KiteKit.Practice).Put(1, 0).Put(4, 6_000), 1, DeadEye);
            int damage = match[1].BasicDamage, plain = On(match, 4, damage), crit = On(match, 4, Share(damage, 23_000));
            match.Send(1, Verb.AttackTarget, 4);
            while (match.Damage(1, 4).Length < 400 && match.World.Tick < T + 20_000)
            {
                match[4].Hp = match[4].MaxHp;
                match.Step();
            }
            var hits = Told(match, SimEventKind.Damage).Where(e => e.SourceId == 1).ToArray();
            Assert.All(hits, e => Assert.Equal(e.Flags == SimEventFlags.Crit ? crit : plain, e.Amount));
            Assert.InRange(hits.Count(e => e.Flags == SimEventFlags.Crit), 80, 120);
            // Nothing but the dice of the match decides.
            var dice = new CritDice();
            foreach (var hit in hits)
            {
                (dice, bool isCrit) = dice.Release(match.World.Seed, 1, 2_500);
                Assert.Equal(isCrit, hit.Flags == SimEventFlags.Crit);
            }

            // A fist can be one too.
            var fists = Own(Match().Put(1, 0).Put(4, 1_500), 1, DeadEye).Send(1, Verb.AttackTarget, 4);
            while (fists.World.Tick < T + 900)
            {
                fists[4].Hp = fists[4].MaxHp;
                fists.Step();
            }
            Assert.InRange(Told(fists, SimEventKind.Damage).Count(e => e.SourceId == 1 && e.Flags == SimEventFlags.Crit), 3, 20);

            // Minions feel them, for 200% without the item. Gates do not, and there no luck is lost.
            var units = new SpecMatch(KiteKit.Practice).Put(1, 0);
            Own(units, 1, GlassBead);
            int minion = units.World.SpawnMinion(UnitKind.SiegeRam, Team.Red, SmithLane.Upper, new Vec2(3_000, 0), Direction.From(new Vec2(-1, 0)));
            units.Send(1, Verb.AttackTarget, minion);
            while (units.Events.All(e => e.Flags != SimEventFlags.Crit) && units.World.Tick < 1_200) units.Step();
            var told = units.Damage(1, minion);
            Assert.Equal((2 * units[1].BasicDamage, units[1].BasicDamage), (told[^1].Amount, told[0].Amount));
            var gates = Own(new SpecMatch(KiteKit.Practice), 1, DeadEye);
            var gate = gates.World.Structures.First(s => s.Team == Team.Red && s.Kind == UnitKind.Gate);
            gates.Put(1, gate.Place.X - 6_000, gate.Place.Y).Send(1, Verb.AttackTarget, gate.Id).Until(400);
            Assert.True(gates.Damage(1, gate.Id).Length > 3, $"{gates.Damage(1, gate.Id).Length} arrows, he has {gates[1].Hp}, stands at {gates[1].Position} and the gate at {gate.Place}");
            Assert.Equal(0, gates[1].Crits.Thrown);
        }

        [Fact]
        public void A_blocked_crit_is_spent()
        {
            var match = Own(Match(KiteKit.Practice).Put(1, 0).Put(4, 6_000), 1, DeadEye).Send(1, Verb.AttackTarget, 4);
            while (match.World.FollowingShots.All(s => s.CritBp == 0) && match.World.Tick < T + 1_200)
            {
                match[4].Hp = match[4].MaxHp;
                match.Step();
            }
            int thrown = match[1].Crits.Thrown;
            match[4].Guard = new GuardWindow(Never, Direction.From(new Vec2(-1, 0)), 0, false);
            var flying = match.World.FollowingShots.Single(s => s.CritBp > 0);
            Assert.Equal(23_000, flying.CritBp);
            while (match.World.FollowingShots.Contains(flying)) match.Step();
            var blocked = Assert.Single(match.Last.Events, e => e.Kind == SimEventKind.Blocked);
            // What he stopped is all of it, before armor (ruling R117).
            Assert.Equal((flying.CastId, Share(flying.Damage, 23_000), SimEventFlags.None), (blocked.CastId, blocked.Amount, blocked.Flags));
            Assert.InRange(match[1].Crits.Thrown, thrown, thrown + 1);
        }

        /// <summary>The second arrow after a leap never is one, and throws no dice.</summary>
        [Fact]
        public void The_second_arrow_has_no_luck()
        {
            var match = Own(Match(KiteKit.Practice).Put(1, 0).Put(4, 6_000).Take(1, SpecId.Hunter, UpgradeId.TwinArrow), 1, DeadEye);
            match.Send(1, Verb.CastE, x: 1).Until(T + 30).Send(1, Verb.AttackTarget, 4);
            while (match.World.FollowingShots.Length < 2 && match.World.Tick < T + 200) match.Step();
            Assert.Equal((1, 0), (match[1].Crits.Thrown, match.World.FollowingShots.Single(s => s.IsSecond).CritBp));
        }

        [Fact]
        public void Lifesteal_heals_and_flows_over()
        {
            var match = Own(Match().Put(1, 0).Put(4, 1_500), 1, RedThread);
            int max = match[1].MaxHp;
            match[1].Hp = 100;
            int back = Share(On(match, 4, 200), 1_000);
            Assert.Equal(100 + back, match.Hit(T, 1, 4, 200).Until(T + 1)[1].Hp);
            // Not from an ability.
            Assert.Equal(100 + back, match.Hit(T + 2, 1, 4, 200, AmountId.Jab).Until(T + 3)[1].Hp);

            // At full health it becomes a shield, up to a tenth, and only the new part of it is told.
            match[1].Hp = max - 1;
            match[4].Hp = match[4].MaxHp;
            match.Hit(T + 3, 1, 4, 200).Hit(T + 5, 1, 4, 200).Until(T + 4);
            Assert.Equal((max, back - 1, T + 3 + 150), (match[1].Hp, match[1].Shields[0].Amount, match[1].Shields[0].EndTick));
            match.Until(T + 6);
            Assert.Equal((1, 2 * back - 1, T + 5 + 150), (match[1].Shields.Length, match[1].Shields[0].Amount, match[1].Shields[0].EndTick));
            Assert.Equal(new[] { back - 1, back }, Told(match, SimEventKind.ShieldGained).Select(e => e.Amount));
            match[4].Hp = match[4].MaxHp;
            for (int i = 0; i < 20; i++)
            {
                match.Hit(T + 10 + i, 1, 4, 300).Until(T + 11 + i);
                match[4].Hp = match[4].MaxHp;
            }
            Assert.Equal(Share(max, 1_000), Assert.Single(match[1].Shields).Amount);
            Assert.Empty(match.Until(T + 29 + 151)[1].Shields);

            // Of a minion and a gate too, and only what they really had.
            foreach (bool isGate in new[] { false, true })
            {
                match = Own(new SpecMatch().Put(1, 0), 1, RedThread).Until(5);
                match[1].Hp = 100;
                int id = isGate ? match.World.Structures.First(s => s.Team == Team.Red && s.Kind == UnitKind.Gate).Id : match.World.SpawnMinion(UnitKind.MeleeMinion, Team.Red, SmithLane.Upper, new Vec2(1_500, 1_000), Direction.From(new Vec2(-1, 0)));
                match.Hit(5, 1, id, 100_000).Until(6);
                Assert.Equal(100 + match.Damage(1, id).Single().Amount / 10, match[1].Hp);
            }
        }

        [Fact]
        public void Giantfeller_and_everything_that_goes_through_armor()
        {
            var match = Own(Match(red: BraumKit.Practice).Put(1, 0).Put(4, 1_500), 1, Giantfeller);
            Own(match, 4, Slowheart);
            int more = Math.Min(800, (match[4].MaxHp - match[1].MaxHp) / 75 * 100), armor = Of(match, 4, StatKind.Armor), magic = Of(match, 4, StatKind.MagicResist);
            Assert.InRange(more, 100, 800);
            match.Hit(T, 1, 4, 200).Hit(T + 1, 1, 4, 200, kind: HitKind.Magic).Hit(T + 2, 1, 4, 200, kind: HitKind.True).Until(T + 3);
            Assert.Equal(new[] { StatFormulas.Damage(200, 10_000 + more, 10_000, StatFormulas.ResistThatCounts(armor, 2_500, 0)), StatFormulas.Damage(200, 10_000 + more, 10_000, magic), 200 }, Amounts(match, 1, 4));

            // Lethality after the share, and with what his spec ignores. The staff goes through magic resist alone.
            Own(match, 1, Giantfeller, FineNeedle).Hit(T + 3, 1, 4, 200).Until(T + 4);
            Assert.Equal(StatFormulas.Damage(200, 10_000 + more, 10_000, StatFormulas.ResistThatCounts(armor, 2_500, 5)), Amounts(match, 1, 4)[^1]);
            Own(match, 1, HollowStar).Hit(T + 4, 1, 4, 200).Hit(T + 5, 1, 4, 200, kind: HitKind.Magic).Until(T + 6);
            Assert.Equal(new[] { StatFormulas.Damage(200, 10_000, 10_000, armor), StatFormulas.Damage(200, 10_000, 10_000, StatFormulas.ResistThatCounts(magic, 3_000, 0)) }, Amounts(match, 1, 4)[^2..]);
        }

        // ---- assassins

        [Fact]
        public void Ambush_is_for_the_first_hit()
        {
            var match = Own(Match().Put(1, 0).Put(4, 1_500), 1, AmbushersKnife);
            int more = 30 + Share(match[1].BasicDamage, 2_000), resist = StatFormulas.ResistThatCounts(match[4].ResistTo(HitKind.Physical), 0, 11);
            match.Hit(T, 1, 4, 50).Hit(T, 1, 4, 50).Hit(T + 239, 1, 4, 50).Hit(T + 239 + 240, 1, 4, 50).Until(T + 480);
            int plain = StatFormulas.Damage(50, 10_000, 10_000, resist), first = StatFormulas.Damage(50 + more, 10_000, 10_000, resist);
            Assert.Equal(new[] { first, plain, plain, first }, Amounts(match, 1, 4));
        }

        /// <summary>Both are used up, the larger one pays, and the bonus of the block is not for it.</summary>
        [Fact]
        public void Answer_and_ambush_are_not_added()
        {
            var match = Own(Match().Put(1, 0).Put(4, 1_500), 1, AmbushersKnife, Counterweight);
            match[1].Guard = new GuardWindow(Never, Direction.From(new Vec2(1, 0)), 0, false);
            match.Hit(T, 4, 1, 400).Until(T + 1);
            match[1].AttackReadyTick = 0;
            int bonus = match[1].AttackerBp, damage = match[1].BasicDamage, more = Math.Max(Share(match[4].MaxHp, 800), 30 + Share(damage, 2_000));
            Assert.True(bonus > 10_000);
            match.Send(1, Verb.AttackTarget, 4);
            while (match.Damage(1, 4).Length < 2) match.Step();
            int resist = StatFormulas.ResistThatCounts(match[4].ResistTo(HitKind.Physical), 0, 11);
            Assert.Equal(StatFormulas.Damage(damage, bonus, 10_000, resist) + StatFormulas.Damage(more, 10_000, 10_000, resist), Amounts(match, 1, 4)[0]);
            Assert.True(Amounts(match, 1, 4)[1] < Amounts(match, 1, 4)[0] - more / 3);
        }

        [Fact]
        public void Nightstep_goes_on_to_the_next()
        {
            foreach (bool isOwn in new[] { true, false })
            {
                var match = Own(Match().Put(1, 0).Put(2, 500).Put(4, 1_500).Put(5, 2_500), 1, isOwn ? NightstepCloak : None);
                match[1].Abilities[(int)AbilitySlot.E] = new AbilityState(0, Never, 0);
                int speed = match[1].SpeedMmPerSec;
                // He only helped.
                match.Hit(T, 1, 4, 5).Hit(T + 20, 2, 4, 5_000).Until(T + 21);
                Assert.Equal(isOwn, match[1].Abilities[(int)AbilitySlot.E].Charges > 0);
                Assert.Equal(isOwn ? speed + Share(speed, 2_500) : speed, HeroEffects.WalkingSpeed(match[1]));
                Assert.Equal(isOwn, match.Until(T + 80)[1].SpeedBuff.HasValue);
                Assert.Null(match.Step()[1].SpeedBuff);
                Assert.Null(match[2].SpeedBuff);
            }
        }

        [Fact]
        public void Healing_is_cut()
        {
            // By Rustfang with everything, by Ash Veil with abilities, by Nettle Mail whoever punches it.
            foreach (var (item, part, isCut) in new[] { (Rustfang, default(AmountId), true), (Rustfang, AmountId.Jab, true), (AshVeil, default(AmountId), false), (AshVeil, AmountId.Jab, true), (None, AmountId.Jab, false) })
            {
                const int at = T + 1; // so that nobody's point a second falls on it
                var match = Own(Match().Put(1, 0).Put(4, 1_500), 4, item);
                Own(match, 1, RedThread);
                match.Hit(at, 4, 1, 300, part).Until(at + 1);
                int before = match[1].Hp, stolen = Share(On(match, 4, 300), 1_000);
                match.Hit(at + 1, 1, 4, 300).Until(at + 2);
                Assert.Equal(before + (isCut ? stolen * 60 / 100 : stolen), match[1].Hp);
                // Three seconds, counted from the tick after the hit.
                match.Until(at + 89);
                before = match[1].Hp;
                match[4].Hp = match[4].MaxHp;
                Assert.Equal(before + (isCut ? stolen * 60 / 100 : stolen), match.Hit(at + 89, 1, 4, 300).Hit(at + 90, 1, 4, 300).Until(at + 90)[1].Hp);
                before = match[1].Hp;
                Assert.Equal(before + stolen, match.Until(at + 91)[1].Hp);
            }
        }

        // ---- mages and supports

        [Fact]
        public void Cinders_burn_and_Frost_slows()
        {
            var match = Own(Match().Put(1, 0).Put(4, 1_500), 1, Cinderbook, Frostglass);
            int all = Share(match[4].MaxHp, 200);
            match.Hit(T, 1, 4, 10).Until(T + 1);
            Assert.False(match[4].Has(StatusKind.Slow) || match[4].Passives.IsBurning(T + 1));
            match.Hit(T + 1, 1, 4, 10, AmountId.Jab).Until(T + 2);
            var slow = Assert.Single(match[4].Statuses);
            Assert.Equal((StatusKind.Slow, 2_000, T + 1 + 30), (slow.Kind, slow.AmountBp, slow.EndTick));
            match.Until(T + 100);
            Assert.Equal(new[] { T, T + 1, T + 31, T + 61 }, match.Damage(1, 4).Select(d => d.Tick));
            Assert.Equal(new[] { On(match, 4, all / 2, kind: HitKind.Magic), On(match, 4, all - all / 2, kind: HitKind.Magic) }, Amounts(match, 1, 4)[2..]);

            // It may kill, and the kill is his. Magic penetration counts. Whoever is dead does not burn on.
            Own(match, 1, Cinderbook, HollowStar).Hit(T + 100, 1, 4, 10, AmountId.Jab).Until(T + 101);
            match[4].Hp = 1;
            match.Until(T + 131);
            Assert.Equal((4, 1), (Assert.Single(match.Last.Deaths).VictimId, match.Last.Deaths[0].KillerId));
            Assert.Equal(SimEventFlags.Lethal | SimEventFlags.Passive, match.Last.Events[^1].Flags);
            Assert.False(match[4].Passives.IsBurning(T + 131));
        }

        [Fact]
        public void Kindness_is_for_shields_of_abilities()
        {
            foreach (bool isKind in new[] { false, true })
            {
                var match = Own(Match(BraumKit.Practice).Put(1, 0).Put(4, 2_000).Take(1, SpecId.Vanguard, UpgradeId.Unbreakable), 1, isKind ? KindLantern : None);
                match.Send(1, Verb.CastW, x: 1).Until(T + 30);
                var shield = Told(match, SimEventKind.ShieldGained).Single();
                Assert.Equal(StatFormulas.Healing(Share(match[1].MaxHp, SpecTable.UnbreakableOfHealthBp), isKind ? 2_000 : 0, isCut: false), shield.Amount);
                Assert.Equal(isKind ? (1_500, shield.Tick + 45) : (0, 0), (match[1].SpeedBuff?.BonusBp ?? 0, match[1].SpeedBuff?.EndTick ?? 0));
            }
        }

        /// <summary>Mira's heals: the cut is with the one she heals, what is too much overflows for him, and her lantern makes him run.</summary>
        [Fact]
        public void Heals_of_abilities_know_the_items()
        {
            int Healed(bool isCut, bool isFull, bool isKind, out SpecMatch match)
            {
                match = Own(Own(Match(MiraKit.Practice).Put(1, 0).Put(2, 3_000).Put(4, 3_000, 1_500), 4, Rustfang), 2, RedThread);
                Own(match, 1, isKind ? KindLantern : None).Hit(T, isCut ? 4 : 5, 2, 200).Until(T + 1);
                if (isFull) match[2].Hp = match[2].MaxHp;
                match.Send(1, Verb.CastQ, x: 1).Until(T + 40);
                Assert.Equal(isKind ? (1_500, 45) : (0, 0), match[2].SpeedBuff is SpeedBuff fast ? (fast.BonusBp, fast.EndTick - match.Events.Single(e => e.Kind is SimEventKind.HealthGained or SimEventKind.ShieldGained).Tick) : (0, 0));
                return Told(match, isFull ? SimEventKind.ShieldGained : SimEventKind.HealthGained).Single(e => e.TargetId == 2).Amount;
            }
            int plain = Healed(false, false, false, out _);
            Assert.Equal(45, plain);
            Assert.Equal(27, Healed(true, false, false, out _));
            Assert.Equal(plain, Healed(false, true, false, out var full));
            Assert.Equal((plain, true), (full[2].Shields.Single().Amount, full[2].Shields.Single().IsOverflow));
            // A fifth more, and what the power of the lantern gives.
            int kind = Healed(false, false, true, out var match);
            Assert.Equal(StatFormulas.Healing(match[1].Sheet!.AmountOf(StatTable.Mira.Ability(AmountId.MiraBoltHeal)), 2_000, isCut: false), kind);
            Assert.Equal(kind * 60 / 100, Healed(true, false, true, out _));
        }

        [Fact]
        public void A_friend_takes_his_part()
        {
            var match = Own(Match(red: BraumKit.Practice).Put(1, 0).Put(4, 1_500).Put(5, 1_500, 8_000).Put(6, 1_500, 9_000), 5, Pactstone);
            // The nearest one to him is number 6 until he goes.
            match.Hit(T, 1, 4, 200).Until(T + 1);
            Assert.Equal(On(match, 4, 200), Assert.Single(Amounts(match, 1, 4)));
            match.Put(6, 40_000).Hit(T + 1, 1, 4, 200).Hit(T + 2, 1, 5, 200).Hit(T + 3, 104, 4, 200).Until(T + 4);
            Assert.Equal(new[] { On(match, 4, 200), On(match, 4, 176) }, Amounts(match, 1, 4));
            Assert.Equal(new[] { (T + 1, On(match, 5, 24)), (T + 2, On(match, 5, 200)) }, match.Damage(1, 5));
            Assert.Equal((On(match, 4, 200), 0), (match.Damage(104, 4).Single().Amount, match.Damage(104, 5).Length));
            // What the attacker multiplies with counts for him too.
            Own(Own(match, 4, Slowheart), 1, Giantfeller).Hit(T + 4, 1, 4, 200).Until(T + 5);
            int more = Math.Min(800, (match[4].MaxHp - match[1].MaxHp) / 75 * 100);
            Assert.True(more > 0);
            Assert.Equal(StatFormulas.Damage(24, 10_000 + more, 10_000, StatFormulas.ResistThatCounts(match[5].ResistTo(HitKind.Physical), 2_500, 0)), Amounts(match, 1, 5)[^1]);
            Own(match, 1);
            // Too far.
            match.Put(5, 1_500, 8_001).Hit(T + 5, 1, 4, 200).Until(T + 6);
            Assert.Equal(On(match, 4, 200), Amounts(match, 1, 4)[^1]);
        }

        [Fact]
        public void Still_Soles_make_stuns_shorter()
        {
            foreach (var (kind, expected) in new[] { (StatusKind.Stun, 24), (StatusKind.Root, 24), (StatusKind.Slow, 30) })
            {
                var match = Own(Match().Put(1, 0).Put(4, 1_500), 4, StillSoles).Hit(T, 1, 4, 1, status: new HitStatus(kind, 1_000, 30)).Until(T + 1);
                Assert.Equal(T + expected, Assert.Single(match[4].Statuses).EndTick);
            }
        }

        // ---- all together

        /// <summary>One blow with every item there is on both sides, and spec against spec. Everything counts once, and what a passive does sets nothing off.</summary>
        [Fact]
        public void Never_twice_on_one_hit()
        {
            var match = Match(BraumKit.Practice).Put(1, 0).Put(4, 1_500).Put(5, 1_500, 3_000).Take(1, SpecId.Warrior).Take(4, SpecId.IronBody);
            Own(match, 1, None, Grudgebearer, Giantfeller, Rustfang, AmbushersKnife, RedThread);
            Own(match, 4, None, NettleMail, Hushcloak, OathBanner, UnfallenSash, Slowheart);
            Own(match, 5, None, Pactstone, NettleMail, Grudgebearer);
            match[1].Hp = 500;
            int more = 30 + Share(match[1].BasicDamage, 2_000), bp = 10_000 + Math.Min(800, Math.Max(0, match[4].MaxHp - match[1].MaxHp) / 75 * 100);
            int all = 100 + more, part = Share(all, 1_200);
            int Resist(int id) => StatFormulas.ResistThatCounts(match[id].ResistTo(HitKind.Physical), 2_500, 11);
            int his = StatFormulas.Damage(all - part, bp, 9_400, Resist(4)), friends = StatFormulas.Damage(part, bp, 9_400, Resist(5));
            int sting = On(match, 1, 8 + Share(match[4].Sheet!.FromItems(StatKind.Armor), 1_000), kind: HitKind.Magic);
            match.Hit(T, 1, 4, 100).Until(T + 1);

            Assert.Equal(new[] { (1, 4, his, SimEventFlags.None), (1, 5, friends, SimEventFlags.Passive), (4, 1, sting, SimEventFlags.Passive) },
                Told(match, SimEventKind.Damage).Select(e => (e.SourceId, e.TargetId, e.Amount, e.Flags)));
            Assert.Equal(500 + Share(his, 1_000) - sting, match[1].Hp);
            Assert.Equal((1, 0, 0), (match[1].Passives.GrudgeStacks(T + 1), match[4].Passives.GrudgeStacks(T + 1), match[5].Passives.GrudgeStacks(T + 1)));
            // Of the specs: one for the Warrior, one for the Iron Body, and none for a sting.
            Assert.Equal((1, 0), (match[1].Memory.RageStacks(T + 1), match[4].Memory.IronLayers(T + 1)));
            Assert.True(match[1].Passives.IsHealingCut(T + 1) && match[4].Passives.IsHealingCut(T + 1) && !match[5].Passives.IsHealingCut(T + 1));
        }

        /// <summary>Items are bought in the shop of a real match, and everybody hits everybody. A copy goes on the same, the sheets follow, and the recording plays again.</summary>
        [Fact]
        public void Played_again_it_is_the_same()
        {
            const int buys = 18_000;
            var map = new NamedMap("test-map", TestField.Map);
            var kits = new[] { JinwooKit.Practice, BraumKit.Practice, KiteKit.Practice };
            var simulation = new Simulation(5, kits.Concat(kits).ToArray(), map.Map);
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current, map: map);
            var random = new RandomStream(3, "items");
            var world = simulation.World;
            var next = new int[6];
            var items = new[] { Grudgebearer, NettleMail, Stormstring, AmbushersKnife, Cinderbook, Rustfang };
            WorldState? halfway = null;
            Simulation? other = null;
            int stung = 0;
            for (int tick = 0; tick < buys + 3_000; tick++)
            {
                var orders = new List<StampedCommand>();
                for (int seat = 0; seat < 6; seat++)
                {
                    void Send(Verb verb, int target, Vec2 aim) => orders.Add(new StampedCommand(tick, new Command(seat, ++next[seat], 0, verb, target, aim.X, aim.Y)));
                    if (tick == buys) Send(Verb.Buy, (int)items[seat], default);
                    if (tick % 5 != 0 || tick <= buys) continue;
                    if (random.Next(3) == 0) Send(Verb.AttackTarget, 1 + (seat / 3 * 3 + 3 + random.Next(3)) % 6, default);
                    else if (random.Next(3) == 0) Send(Verb.CastQ + random.Next(4), 0, new Vec2(random.Next(2_001) - 1_000, random.Next(2_001) - 1_000));
                    else Send(Verb.Move, 0, new Vec2(random.Next(6_000) - 3_000, random.Next(6_000) - 3_000));
                }
                var done = recorder.Step(orders);
                stung += done.Events.Count(e => (e.Flags & SimEventFlags.Passive) != 0);
                other?.Step(orders);
                if (tick == buys + 700)
                {
                    halfway = world.Clone();
                    other = new Simulation(halfway, map.Map);
                }
                if (tick < buys || done.Deaths.Count > 0) continue; // a hunt counts its heads after the hits
                foreach (var hero in world.Heroes)
                {
                    var sources = new List<StatStack>();
                    hero.Bag.AddStats(sources);
                    SpecRules.AddStats(hero.Spec, hero.Memory, tick, sources);
                    PassiveRules.AddStacks(tick, hero.Bag.Passives, hero.Passives, sources);
                    var fresh = new StatSheet(hero.Kit.Stats!, hero.Level, sources);
                    foreach (var stat in Enum.GetValues<StatKind>()) Assert.Equal(fresh[stat], hero.Sheet![stat]);
                }
            }
            Assert.Equal(items, world.Heroes.Select(h => h.Bag.Slots.Single(i => i != None)));
            Assert.True(stung > 10, $"{stung} hits by passives");
            Assert.Equal(TestWorlds.Checksum(world), TestWorlds.Checksum(halfway!));
            Assert.Empty(StateDiff.Fields(world.Heroes.Select(h => h.Passives).ToArray(), halfway!.Heroes.Select(h => h.Passives).ToArray()));

            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var replay, out _));
            var verdict = ReplayVerifier.Verify(replay!, RulesVersion.Current, map);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }
    }
}
