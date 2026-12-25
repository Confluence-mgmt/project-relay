using Relay.Sim;

namespace Relay.Sim.Tests.Specs
{
    /// <summary>What each spec and upgrade does in a fight on the real loop. The rules by themselves are in SpecRuleTests, the numbers come from TREES.md.</summary>
    public class SpecEffectTests
    {
        private const int Never = 1_000_000;

        private static int Armor(SpecMatch match, int id) => match[id].Sheet![StatKind.Armor];

        // ---- Jinwoo

        [Fact]
        public void Iron_Body_gets_harder_with_every_punch()
        {
            var match = new SpecMatch().Put(1, 0).Put(4, 2_000).Take(1, SpecId.IronBody);
            int armor = Armor(match, 1), magic = match[1].Sheet![StatKind.MagicResist];
            match.Send(1, Verb.CastQ, x: 1).Until(49);
            Assert.Equal(new[] { (5, match.On(4, 46)), (14, match.On(4, 46)), (23, match.On(4, 46)), (32, match.On(4, 46)), (48, match.On(4, 150)) }, match.Damage(1, 4));
            // The layer of the last punch counts from the next tick on.
            Assert.Equal(armor + 8, Armor(match, 1));
            match.Step();
            Assert.Equal((armor + 10, magic + 10), (Armor(match, 1), match[1].Sheet![StatKind.MagicResist]));
            int before = match.On(1, 100);
            match.Hit(60, 4, 1, 100).Until(61);
            Assert.Equal((60, before), Assert.Single(match.Damage(4, 1)));
            Assert.Equal(armor + 10, Armor(match.Until(168), 1));
            Assert.Equal(armor, Armor(match.Step(), 1));
        }

        [Fact]
        public void Mountain_stands_like_one()
        {
            var push = new HitPush(Direction.From(new Vec2(1, 0)), 1_500);
            foreach (int layers in new[] { 9, 10 })
            {
                var match = new SpecMatch(red: BraumKit.Practice).Put(1, 0).Put(4, -2_000).Take(1, SpecId.IronBody, UpgradeId.Mountain).Take(4, SpecId.Vanguard);
                for (int i = 0; i < layers; i++) match.Hit(10 + i, 1, 4, 1);
                match.Hit(25, 5, 1, 1, status: new HitStatus(StatusKind.Stun, 0, 30), push: push).Until(15).Send(4, Verb.CastW, x: -1).Until(30);
                Assert.Equal(layers < 10, match[1].Has(StatusKind.Stun));
                Assert.Equal(layers < 10, match[1].Has(StatusKind.Taunt) || match.Events.Any(e => e.Kind == SimEventKind.StatusApplied && e.Amount == (int)StatusKind.Taunt));
                Assert.Equal(layers == 10 ? 0 : 1_500, match[1].Position.X);
            }
        }

        [Fact]
        public void Reversal_takes_all_layers_from_one_block()
        {
            foreach (var (upgrade, layers) in new[] { (UpgradeId.Mountain, 1), (UpgradeId.Reversal, 10) })
            {
                var match = new SpecMatch().Put(1, 0).Put(4, 2_000).Take(1, SpecId.IronBody, upgrade).Send(1, Verb.CastW, x: 1).Hit(5, 4, 1, 50).Until(7);
                Assert.Empty(match.Damage(4, 1));
                Assert.Equal(layers, match[1].Memory.IronLayers(7));
            }
        }

        [Fact]
        public void Killing_Blow_needs_all_four()
        {
            // On these ticks, and the last one is a crit.
            var match = new SpecMatch().Put(1, 0).Put(4, 2_000).Take(1, SpecId.KillingBlow).Send(1, Verb.CastQ, x: 1).Until(60);
            Assert.Equal(new[] { (4, match.On(4, 52)), (11, match.On(4, 52)), (18, match.On(4, 52)), (25, match.On(4, 52)), (37, match.On(4, 300)) }, match.Damage(1, 4));
            Assert.Null(new SpecMatch().Take(1, SpecId.KillingBlow).Send(1, Verb.CastQ, x: 1).Until(46)[1].Cast);

            // A blocked one, or one he was not there for, and it is only a punch.
            var blocked = new SpecMatch(red: KiteKit.Practice).Put(1, 0).Put(4, 2_000).Take(1, SpecId.KillingBlow).Send(1, Verb.CastQ, x: 1).Until(9).Send(4, Verb.CastW, x: -1).Until(60);
            Assert.Equal(new[] { 4, 18, 25, 37 }, blocked.Damage(1, 4).Select(d => d.Tick));
            Assert.Equal(blocked.On(4, 200), blocked.Damage(1, 4)[^1].Amount);
            var away = new SpecMatch().Put(1, 0).Put(4, 2_000).Take(1, SpecId.KillingBlow).Send(1, Verb.CastQ, x: 1).Until(9).Put(4, 9_000).Until(15).Put(4, 2_000).Until(60);
            Assert.Equal(away.On(4, 200), away.Damage(1, 4)[^1].Amount);
            // A shield does not break it.
            var shielded = new SpecMatch().Put(1, 0).Put(4, 2_000).Take(1, SpecId.KillingBlow);
            shielded[4].Shields = new[] { new Shield(5, Never) };
            Assert.Equal(shielded.On(4, 300), shielded.Send(1, Verb.CastQ, x: 1).Until(60).Damage(1, 4)[^1].Amount);

            // The bonus of a block is for the jabs only, or one button would kill.
            var angry = new SpecMatch().Put(1, 0).Put(4, 2_000).Take(1, SpecId.KillingBlow);
            angry[1].DamageBuff = new DamageBuff(4_000, Never);
            angry.Send(1, Verb.CastQ, x: 1).Until(60);
            Assert.Equal((angry.On(4, 52, attackerBp: 14_000), angry.On(4, 300)), (angry.Damage(1, 4)[0].Amount, angry.Damage(1, 4)[^1].Amount));
        }

        [Fact]
        public void No_Escape_reaches_further()
        {
            foreach (var (upgrade, hits) in new[] { (UpgradeId.Next, 0), (UpgradeId.NoEscape, 1) })
            {
                var match = new SpecMatch().Put(1, 0).Put(4, 4_600).Take(1, SpecId.KillingBlow, upgrade).Send(1, Verb.CastQ, x: 1).Until(60);
                Assert.Equal(hits, match.Damage(1, 4).Length);
            }
        }

        /// <summary>Otherwise the one that clears camps faster wins, whatever happens in fights.</summary>
        [Fact]
        public void Units_feel_nothing_of_it()
        {
            foreach (var spec in new[] { SpecId.None, SpecId.IronBody, SpecId.KillingBlow })
            {
                var match = new SpecMatch().Put(1, 0);
                if (spec != SpecId.None) match.Take(1, spec);
                int minion = match.World.SpawnMinion(UnitKind.MeleeMinion, Team.Red, SmithLane.Upper, new Vec2(1_500, 0), Direction.From(new Vec2(-1, 0)));
                match.Send(1, Verb.CastQ, x: 1).Until(50);
                Assert.Equal(new[] { 55, 55, 55, 55 }, match.Damage(1, minion).Take(4).Select(d => d.Amount));
            }
            var tank = new SpecMatch(BraumKit.Practice).Put(1, 0).Take(1, SpecId.Vanguard);
            int other = tank.World.SpawnMinion(UnitKind.MeleeMinion, Team.Red, SmithLane.Upper, new Vec2(1_500, 0), Direction.From(new Vec2(-1, 0)));
            Assert.Equal(155, tank.Send(1, Verb.CastQ, x: 1).Until(10).Damage(1, other)[0].Amount);
        }

        [Fact]
        public void Next_makes_the_fists_ready_with_a_kill()
        {
            foreach (var (upgrade, isReady) in new[] { (UpgradeId.NoEscape, false), (UpgradeId.Next, true) })
            {
                var match = new SpecMatch().Put(1, 0).Put(4, 2_000).Take(1, SpecId.KillingBlow, upgrade);
                match[4].Hp = 60;
                match.Send(1, Verb.CastQ, x: 1).Until(30);
                Assert.False(match[4].IsAlive);
                Assert.Equal(isReady, match[1].Abilities[(int)AbilitySlot.Q].Charges == 1);
            }
            // Who falls with him gets nothing.
            var both = new SpecMatch().Put(1, 0).Put(4, 2_000).Take(1, SpecId.KillingBlow, UpgradeId.Next).Send(1, Verb.CastQ, x: 1).Hit(2, 1, 4, 100_000).Hit(2, 5, 1, 100_000).Until(10);
            Assert.False(both[1].IsAlive || both[4].IsAlive);
            Assert.Equal(0, both[1].Abilities[(int)AbilitySlot.Q].Charges);
        }

        // ---- Braum

        /// <summary>Everyone within 3.5 m has to go for him for 20 ticks, and nobody else.</summary>
        [Fact]
        public void The_shout_calls_them()
        {
            var match = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 3_500).Put(5, 3_501, 0).Put(6, 0, 3_000).Take(1, SpecId.Vanguard);
            match.Put(5, 0, -3_501).Send(1, Verb.CastW, x: 1).Until(3).Send(4, Verb.CastQ, x: 1).Until(12);
            Assert.NotNull(match[4].Cast);
            match.Step();
            Assert.Equal(new[] { 4, 6 }, match.Events.Where(e => e.Kind == SimEventKind.StatusApplied && e.Amount == (int)StatusKind.Taunt).Select(e => e.TargetId));
            // It ends a cast, and no order counts.
            match.Send(4, Verb.Move, x: 20_000).Send(4, Verb.CastE, x: 1).Send(6, Verb.Recall).Step();
            Assert.Equal(((ActiveCast?)null, OrderKind.Attack, 1), (match[4].Cast, match[4].Order, match[4].OrderTargetId));
            Assert.Contains(match.Last.CastRefusals, r => r.Seat == 3 && r.Reason == CastRefusalReason.Disabled);
            match.Until(33);
            Assert.Contains(match.Events, e => e.Kind == SimEventKind.AttackStarted && e.SourceId == 4 && e.TargetId == 1);
            Assert.True(match[4].Has(StatusKind.Taunt) && match[6].Position.Y < 3_000);
            match.Send(4, Verb.Move, x: 20_000).Step();
            Assert.False(match[4].Has(StatusKind.Taunt));
            Assert.Equal(OrderKind.Move, match[4].Order);
            Assert.Equal(360, match[1].Abilities[(int)AbilitySlot.W].NextChargeTick);

            // Whoever dashes out in time is free, and so is everybody when he takes the shield down.
            var quick = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 2_000).Take(1, SpecId.Vanguard).Send(1, Verb.CastW, x: 1).Until(4).Send(4, Verb.CastE, x: 1).Until(20);
            Assert.False(quick[4].Has(StatusKind.Taunt));
            var lowered = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 2_000).Take(1, SpecId.Vanguard).Send(1, Verb.CastW, x: 1).Until(9).Send(1, Verb.CastW, x: 1).Until(20);
            Assert.False(lowered[4].Has(StatusKind.Taunt));
        }

        /// <summary>Whoever has just come back to life is spared, by his voice and by what his armor does.</summary>
        [Fact]
        public void A_Vanguard_leaves_the_returned_alone()
        {
            foreach (bool isBack in new[] { false, true })
            {
                var match = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 3_000).Take(1, SpecId.Vanguard).Send(1, Verb.CastW, x: 1).Until(12);
                if (isBack) match[4].ImmuneEndTick = 100;
                match.Step();
                Assert.NotEqual(isBack, match[4].Has(StatusKind.Taunt));

                var stung = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 3_000).Take(1, SpecId.Vanguard).Until(3);
                if (isBack) stung[4].ImmuneEndTick = 100;
                stung.Hit(3, 4, 1, 100).Step();
                Assert.Single(stung.Damage(4, 1));
                Assert.Equal(isBack ? 0 : 1, stung.Damage(1, 4).Length);
            }
        }

        [Fact]
        public void A_taunt_ends_with_him()
        {
            foreach (bool dies in new[] { true, false })
            {
                var match = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 3_000).Take(1, SpecId.Vanguard).Send(1, Verb.CastW, x: 1).Until(14);
                Assert.True(match[4].Has(StatusKind.Taunt));
                if (dies) match.Hit(14, 5, 1, 100_000).Hit(14, 5, 1, 100_000).Hit(14, 5, 1, 100_000);
                else match.Put(1, -60_000);
                match.Until(16);
                Assert.False(match[4].Has(StatusKind.Taunt));
                match.Send(4, Verb.Move, x: 9_000).Step();
                Assert.Equal(OrderKind.Move, match[4].Order);
            }
        }

        [Fact]
        public void War_Cry_and_Unbreakable()
        {
            foreach (var (upgrade, isFar) in new[] { (UpgradeId.None, false), (UpgradeId.WarCry, true), (UpgradeId.Unbreakable, false) })
            {
                var match = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 5_000).Put(5, 3_000).Put(6, 0, 3_000).Take(1, SpecId.Vanguard, upgrade).Send(1, Verb.CastW, x: 1).Until(14);
                Assert.Equal(isFar, match[4].Has(StatusKind.Taunt));
                int shield = match[1].Shields.Sum(s => s.Amount);
                Assert.Equal(upgrade == UpgradeId.Unbreakable ? match[1].MaxHp * 16 / 100 : 0, shield);
            }
        }

        [Fact]
        public void Whoever_punches_a_Vanguard_is_stung()
        {
            var match = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 1_500).Take(1, SpecId.Vanguard);
            int sting = 10 + Armor(match, 1) / 10;
            match.Hit(5, 4, 1, 50).Hit(5, 4, 1, 40, AmountId.Jab).Hit(9, 1, 4, 100).Until(10);
            // Only by a basic. And he hits heroes for a quarter less.
            Assert.Equal(new[] { (5, match.On(4, sting, HitKind.Magic)), (9, match.On(4, 100, attackerBp: 7_500)) }, match.Damage(1, 4));
            // It never kills, not even with the others together.
            var weak = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(2, 100).Put(4, 1_500).Take(1, SpecId.Vanguard).Take(2, SpecId.Vanguard);
            weak[4].Hp = 5;
            weak.Hit(5, 4, 1, 50).Hit(5, 4, 2, 50).Until(6);
            Assert.Equal(1, weak[4].Hp);
        }

        [Fact]
        public void A_Warrior_gets_angry()
        {
            var match = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 2_000).Take(1, SpecId.Warrior);
            int calm = match[1].BasicDamage;
            for (int i = 0; i < 6; i++) match.Hit(10 + i, 1, 4, 1).Hit(10 + i, 4, 1, 1);
            match.Until(12);
            Assert.Equal(calm + 6, match[1].BasicDamage); // of tick 10 alone: the ones of tick 11 count from the next on
            match.Until(17);
            Assert.Equal(calm + 30, match[1].BasicDamage);
            // With all of it the Sweep gives back 60% of what it takes.
            match[1].Hp = 300;
            match.Send(1, Verb.CastQ, x: 1).Until(30);
            int took = match.Damage(1, 4)[^1].Amount;
            Assert.Equal(match.On(4, 155 + 27), took);
            Assert.Equal(300 + took * 6 / 10 , match[1].Hp);
            Assert.Equal(calm, match.Until(23 + 151)[1].BasicDamage);
        }

        /// <summary>One hit, and then nothing. But he is not slower behind it.</summary>
        [Fact]
        public void The_shield_of_a_Warrior_is_no_cover()
        {
            foreach (var spec in new[] { SpecId.Warrior, SpecId.Vanguard })
            {
                var match = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 2_000).Take(1, spec).Send(1, Verb.CastW, x: 1).Hit(3, 4, 1, 100).Hit(5, 4, 1, 100).Until(6);
                Assert.Equal(StatFormulas.Damage(100, 10_000, spec == SpecId.Warrior ? 10_000 : 5_000, match[1].ResistTo(HitKind.Physical)), Assert.Single(match.Damage(4, 1)).Amount);
                match.Send(1, Verb.Move, y: -9_000).Until(8);
                int walked = -match[1].Position.Y;
                Assert.Equal(spec == SpecId.Warrior, walked * 30 / 2 > match[1].Def.SpeedMmPerSec * 9 / 10);
            }
        }

        [Fact]
        public void Shieldsplitter_and_Relentless()
        {
            foreach (var (upgrade, share) in new[] { (UpgradeId.Relentless, 0), (UpgradeId.Shieldsplitter, 3_500) })
            {
                var match = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 2_000).Take(1, SpecId.Warrior, upgrade).Send(4, Verb.CastW, x: -1).Until(3).Send(1, Verb.CastQ, x: 1).Until(12);
                Assert.Contains(match.Events, e => e.Kind == SimEventKind.Blocked && e.TargetId == 4);
                Assert.Equal(share == 0 ? Array.Empty<int>() : new[] { match.On(4, 155 * 35 / 100) }, match.Damage(1, 4).Select(d => d.Amount));
                Assert.False(match[4].Has(StatusKind.Slow));

                var hits = new SpecMatch(BraumKit.Practice).Put(1, 0).Put(4, 2_000).Take(1, SpecId.Warrior, upgrade);
                hits[1].Abilities[(int)AbilitySlot.E] = new AbilityState(0, 300, 0);
                hits.Hit(10, 1, 4, 5).Hit(12, 1, 4, 5, AmountId.Sweep).Until(13);
                Assert.Equal(upgrade == UpgradeId.Relentless ? 240 : 300, hits[1].Abilities[(int)AbilitySlot.E].NextChargeTick);
            }
        }

        // ---- Kite

        [Fact]
        public void The_hunt()
        {
            var match = new SpecMatch(KiteKit.Practice, tick: 5_000).Put(1, 0).Put(4, 6_000).Put(5, 6_000, 2_000).Put(6, 6_000, -2_000);
            match.World.Choices = match.World.Choices.Pick(3_600, 0, new ChoiceNode(ChoiceSide.Left)).Next;
            match.Step();
            Assert.Equal(SpecId.Hunter, match[1].Spec.Spec);
            int More() => match[1].Sheet!.Bonus(StatKind.AttackDamage); // a kill brings levels too
            void Kill(int id) => match.Hit(match.World.Tick, 1, id, 100_000).Step().Step();
            Kill(4);
            Assert.Equal((5, 1), (More(), match[1].Memory.Hunt.Heads));
            // Not the same one twice.
            match[4].Hp = 100;
            Kill(4);
            Assert.Equal(1, match[1].Memory.Hunt.Heads);
            Kill(5);
            Assert.Equal(10, More());
            // Her death takes the last one.
            match.Hit(match.World.Tick, 6, 1, 100_000).Step();
            match[1].Hp = 500;
            match.Step();
            Assert.Equal(1, match[1].Memory.Hunt.Heads);
            match[5].Hp = 100;
            Kill(5);
            // A part is enough: the third falls to a friend after her arrow.
            match.Hit(match.World.Tick, 1, 6, 1).Step().Hit(match.World.Tick, 2, 6, 100_000).Step().Step();
            Assert.Equal((1, 0, 20), (match[1].Memory.Hunt.Finished, match[1].Memory.Hunt.Heads, More()));
        }

        [Fact]
        public void A_Hunter_leaps_and_shoots()
        {
            var match = new SpecMatch(KiteKit.Practice).Put(1, 0).Put(4, 6_000).Take(1, SpecId.Hunter);
            Assert.Equal(6_500, match[1].BasicRangeMm(0));
            match.Send(1, Verb.AttackTarget, 4).Until(8);
            Assert.True(match[1].AttackReadyTick > 20);
            match.Send(1, Verb.CastE, y: 1).Until(9);
            Assert.True(match[1].AttackReadyTick <= 9);
            Assert.Null(match[1].NextBasic);
            int back = match[1].Abilities[(int)AbilitySlot.E].NextChargeTick;
            match.Until(30);
            // The arrow of the beginning has brought the leap back two seconds sooner.
            int arrows = match.Damage(1, 4).Count(d => d.Tick > 8);
            Assert.True(arrows >= 1);
            Assert.Equal(back - 60 * arrows, match[1].Abilities[(int)AbilitySlot.E].NextChargeTick);
        }

        [Fact]
        public void Twin_Arrow_sends_two()
        {
            foreach (bool leaps in new[] { false, true })
            {
                var match = new SpecMatch(KiteKit.Practice).Put(1, 0).Put(4, 5_000).Take(1, SpecId.Hunter, UpgradeId.TwinArrow);
                if (leaps) match.Send(1, Verb.CastE, y: 1).Until(13);
                match.Send(1, Verb.AttackTarget, 4).Until(80);
                int one = match.On(4, 76), half = match.On(4, 38);
                Assert.Equal(leaps ? new[] { one, half, one } : new[] { one, one }, match.Damage(1, 4).Take(leaps ? 3 : 2).Select(d => d.Amount));
            }
        }

        [Fact]
        public void Blood_Trail_runs_after_a_head()
        {
            int Walked(UpgradeId upgrade, int x)
            {
                var match = new SpecMatch(KiteKit.Practice).Put(1, 0).Put(4, 9_000).Take(1, SpecId.Hunter, upgrade).Send(1, Verb.Move, x: x).Until(10);
                return Math.Abs(match[1].Position.X);
            }
            int usual = Walked(UpgradeId.TwinArrow, 20_000);
            Assert.InRange(Walked(UpgradeId.BloodTrail, 20_000), usual * 119 / 100, usual * 121 / 100);
            Assert.Equal(usual, Walked(UpgradeId.BloodTrail, -20_000));

            // Behind a wall that nobody of her team looks over he could be anywhere. It must not tell her.
            var hidden = new SpecMatch(KiteKit.Practice).Put(1, 0).Put(4, 9_000).Take(1, SpecId.Hunter, UpgradeId.BloodTrail);
            hidden.World.SetRamparts(new[] { new Rampart(Team.Red, 4, 0, new Vec2(7_000, 0), Direction.From(new Vec2(1, 0)), 5_000, 500, -1, 900) });
            hidden.Send(1, Verb.Move, x: 20_000).Until(10);
            Assert.Null(hidden[1].SpeedBuff);
            Assert.InRange(hidden[1].Position.X, 1, usual);

            // It is over as soon as she turns round, and something stronger that she has stays.
            var match = new SpecMatch(KiteKit.Practice).Put(1, 0).Put(4, 9_000).Take(1, SpecId.Hunter, UpgradeId.BloodTrail).Send(1, Verb.Move, x: 20_000).Until(5);
            Assert.Equal((2_000, 5), (match[1].SpeedBuff!.Value.BonusBp, match[1].SpeedBuff!.Value.EndTick));
            int from = match.Send(1, Verb.Move, x: -20_000).Step()[1].Position.X, back = from - match.Step()[1].Position.X;
            Assert.InRange(back, usual / 10 - 1, usual / 10 + 1);
            match[1].SpeedBuff = new SpeedBuff(5_000, 100);
            match.Send(1, Verb.Move, x: 20_000).Step().Step();
            Assert.Equal(5_000, match[1].SpeedBuff!.Value.BonusBp);
        }

        [Fact]
        public void A_Longbow_keeps_her_distance()
        {
            (int Tick, int Amount) First(int x, UpgradeId upgrade = UpgradeId.None)
            {
                var match = new SpecMatch(KiteKit.Practice, BraumKit.Practice).Put(1, 0).Put(4, x).Take(1, SpecId.Longbow, upgrade).Send(1, Verb.AttackTarget, 4).Until(40);
                Assert.Equal(0, match[1].Position.X);

                return match.Damage(1, 4)[0];
            }
            var braum = new SpecMatch(KiteKit.Practice, BraumKit.Practice);
            Assert.Equal(braum.On(4, 76, attackerBp: 10_600), First(7_750).Amount);
            Assert.Equal(braum.On(4, 76, attackerBp: 10_600), First(3_501).Amount);
            Assert.Equal(braum.On(4, 76, attackerBp: 8_600), First(3_500).Amount);
            int armor = Armor(braum, 4);
            Assert.Equal(StatFormulas.Damage(76, 10_600, 10_000, armor - armor / 5 - (armor % 5 == 0 ? 0 : 1)), First(7_000, UpgradeId.EagleEye).Amount);
            Assert.Equal(braum.On(4, 76, attackerBp: 10_600), First(6_999, UpgradeId.EagleEye).Amount);

            // Thread flies 13 m, and Nail slows. The leap is 3 m.
            foreach (var upgrade in new[] { UpgradeId.Nail, UpgradeId.EagleEye })
            {
                var match = new SpecMatch(KiteKit.Practice).Put(1, 0).Put(4, 12_800).Take(1, SpecId.Longbow, upgrade).Send(1, Verb.CastQ, x: 1).Until(30);
                Assert.Single(match.Damage(1, 4));
                Assert.Equal(upgrade == UpgradeId.Nail, match[4].Statuses.Any(s => s.Kind == StatusKind.Slow && s.AmountBp == 3_000));
                // Nothing slows a mountain.
                var steady = new SpecMatch(KiteKit.Practice).Put(1, 0).Put(4, 5_000).Take(1, SpecId.Longbow, upgrade).Take(4, SpecId.IronBody, UpgradeId.Mountain);
                for (int i = 0; i < 10; i++) steady.Hit(i, 4, 2, 1);
                steady.Until(12).Send(1, Verb.CastQ, x: 1).Until(40);
                Assert.Single(steady.Damage(1, 4));
                Assert.False(steady[4].Has(StatusKind.Slow));
                match.Send(1, Verb.CastE, y: 1).Until(50);
                Assert.InRange(match[1].Position.Y, 2_990, 3_010);
            }
        }
    }
}
