using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Specs
{
    /// <summary>What the specs of Vex and Mira do in a fight on the real loop (docs/design/TREES.md, "Vex and Mira, alive").</summary>
    public class NewHeroSpecTests
    {
        private const int Never = 1_000_000, Landing = 7;

        private static SpecMatch Vex(SpecId spec, UpgradeId upgrade = UpgradeId.None, HeroDef? red = null)
        {
            var match = new SpecMatch(VexKit.Practice, red).Put(1, 0).Put(4, 4_000).Take(1, spec, upgrade);
            match[1].Mark = new HeroMark(4, 0, Never);
            return match;
        }

        private static SpecMatch Mira(SpecId spec, UpgradeId upgrade = UpgradeId.None, HeroDef? red = null) => new SpecMatch(MiraKit.Practice, red).Put(1, 0).Take(1, spec, upgrade);

        private static int Speed(SpecMatch match, int id) => HeroEffects.WalkingSpeed(match[id]);

        private static (int Tick, int Amount)[] Heals(SpecMatch match, int target) =>
            match.Events.Where(e => e.Kind == SimEventKind.HealthGained && e.TargetId == target).Select(e => (e.Tick, e.Amount)).ToArray();

        private static void Refill(SpecMatch match) => match[1].Abilities[(int)AbilitySlot.Q] = new AbilityState(1, 0, 0);

        private static ulong Checksum(WorldState world)
        {
            var hasher = new StateHasher();
            world.WriteTo(hasher);
            return hasher.Checksum;
        }

        private static void Slow(SpecMatch match, int id) => match[id].Statuses = new[] { new Status(StatusKind.Slow, 9, 4_000, Never) };

        // ---- Vex: Hit and Run

        [Fact]
        public void Hit_and_Run_is_back_a_second_later()
        {
            var match = Vex(SpecId.HitAndRun).Send(1, Verb.CastE, x: 1).Until(Landing + 1);
            Assert.Equal((Landing, match.On(4, 60)), Assert.Single(match.Damage(1, 4)));
            Assert.Equal((default(Vec2), Landing + 31), (match.World.Beacons.Single().Place, match.World.Beacons.Single().EndTick)); // everybody who looks there sees where
            Assert.InRange(match[1].Position.X, 2_900, 3_100);
            match.Until(Landing + 30);
            int before = Speed(match, 1);
            Assert.InRange(match[1].Position.X, 2_900, 3_100);
            match.Step();
            Assert.Equal(default, match[1].Position);
            Assert.Empty(match.World.Beacons);
            Assert.Equal(before * 13 / 10, Speed(match, 1));
            Assert.Equal(before, Speed(match.Until(Landing + 61), 1));
            // The button itself gives nothing back sooner without Patience.
            Assert.Equal(270, match[1].Abilities[(int)AbilitySlot.E].NextChargeTick);
        }

        [Fact]
        public void The_plain_Vex_and_the_Executioner_stay()
        {
            var plain = new SpecMatch(VexKit.Practice).Put(1, 0).Put(4, 4_000);
            plain[1].Mark = new HeroMark(4, 0, Never);
            foreach (var match in new[] { plain, Vex(SpecId.Executioner) }) Assert.InRange(match.Send(1, Verb.CastE, x: 1).Until(100)[1].Position.X, 2_900, 3_100);
        }

        [Fact]
        public void He_walks_on_to_where_he_wanted()
        {
            var match = Vex(SpecId.HitAndRun).Send(1, Verb.CastE, x: 1).Until(20).Send(1, Verb.Move, x: 0, y: 9_000).Until(Landing + 31);
            Assert.Equal(new Vec2(0, 9_000), match[1].MoveGoal);
            Assert.InRange(match[1].Position.Y, 1, 400);
            Assert.Equal(new Vec2(0, 9_000), match.Until(120)[1].Position);
        }

        [Theory]
        [InlineData(StatusKind.Stun, UpgradeId.None, false)]
        [InlineData(StatusKind.Root, UpgradeId.None, false)]
        [InlineData(StatusKind.Root, UpgradeId.Slip, true)]
        [InlineData(StatusKind.Stun, UpgradeId.Slip, false)]
        public void Whoever_holds_him_keeps_him(StatusKind kind, UpgradeId upgrade, bool isBack)
        {
            var match = Vex(SpecId.HitAndRun, upgrade).Send(1, Verb.CastE, x: 1).Until(Landing + 25).Hit(Landing + 25, 4, 1, 1, status: new HitStatus(kind, 0, 20)).Until(120);
            Assert.Equal(isBack, match[1].Position == default);
            Assert.Empty(match.World.Beacons);
            // Held only before: he goes.
            Assert.Equal(default, Vex(SpecId.HitAndRun, upgrade).Send(1, Verb.CastE, x: 1).Until(10).Hit(10, 4, 1, 1, status: new HitStatus(kind, 0, 20)).Until(120)[1].Position);
        }

        [Fact]
        public void Slip_shakes_off_slows()
        {
            foreach (var upgrade in new[] { UpgradeId.None, UpgradeId.Slip })
            {
                var match = Vex(SpecId.HitAndRun, upgrade).Send(1, Verb.CastE, x: 1).Until(20);
                Slow(match, 1);
                Assert.Equal(upgrade != UpgradeId.Slip, match.Until(Landing + 31)[1].Has(StatusKind.Slow));
            }
        }

        [Fact]
        public void Patience_chooses_when()
        {
            var match = Vex(SpecId.HitAndRun, UpgradeId.Patience).Send(1, Verb.CastE, x: 1).Until(Landing + 50);
            Assert.NotEqual(default, match[1].Position);
            Assert.Equal(default, match.Send(1, Verb.CastE, x: 1).Step()[1].Position);
            Assert.Empty(match.Last.CastRefusals);
            Assert.Equal(CastRefusalReason.NotReady, Assert.Single(match.Send(1, Verb.CastE, x: 1).Step().Last.CastRefusals).Reason);

            var late = Vex(SpecId.HitAndRun, UpgradeId.Patience).Send(1, Verb.CastE, x: 1).Until(Landing + 60);
            Assert.NotEqual(default, late[1].Position);
            Assert.Equal(default, late.Step()[1].Position);
            // Without it the button does nothing meanwhile.
            Assert.Equal(CastRefusalReason.NotReady, Assert.Single(Vex(SpecId.HitAndRun).Send(1, Verb.CastE, x: 1).Until(30).Send(1, Verb.CastE, x: 1).Step().Last.CastRefusals).Reason);
        }

        [Fact]
        public void A_leap_that_was_stopped_has_no_way_back_and_death_ends_it()
        {
            var stopped = Vex(SpecId.HitAndRun).Send(1, Verb.CastE, x: 1).Until(3).Hit(3, 5, 1, 1, status: new HitStatus(StatusKind.Stun, 0, 5)).Until(60);
            Assert.NotEqual(default, stopped[1].Position);
            var dead = Vex(SpecId.HitAndRun).Send(1, Verb.CastE, x: 1).Hit(20, 4, 1, 100_000).Until(21);
            Assert.False(dead[1].IsAlive);
            Assert.Empty(dead.World.Beacons);
        }

        /// <summary>The afterimage strikes where the leap was, though he is home again.</summary>
        [Fact]
        public void The_afterimage_does_not_need_him_there()
        {
            var match = Vex(SpecId.HitAndRun).Send(1, Verb.CastE, x: 1).Until(Landing + 20).Send(1, Verb.CastR, x: 1).Until(80);
            Assert.Equal(new[] { Landing, Landing + 20 + 17 }, match.Damage(1, 4).Select(d => d.Tick));
            Assert.Equal(default, match[1].Position);
        }

        // ---- Vex: Executioner

        [Fact]
        public void The_Executioner_hits_the_wounded_harder()
        {
            int First(int healthPercent)
            {
                var match = Vex(SpecId.Executioner);
                match[4].Hp = match[4].MaxHp * healthPercent / 100;
                return Assert.Single(match.Send(1, Verb.CastE, x: 1).Until(Landing + 1).Damage(1, 4)).Amount;
            }
            var full = Vex(SpecId.Executioner);
            Assert.Equal(full.On(4, 160), First(100));
            Assert.Equal(full.On(4, 160, attackerBp: 11_000), First(69));
            Assert.Equal(full.On(4, 160, attackerBp: 12_500), First(24));
            Assert.True(full[1].MaxHp < new SpecMatch(VexKit.Practice)[1].MaxHp);
        }

        [Fact]
        public void He_uses_the_mark_up_and_gets_the_leap_back_for_a_kill()
        {
            var match = Vex(SpecId.Executioner).Send(1, Verb.CastE, x: 1).Until(1);
            Assert.Null(match[1].Mark);
            Assert.NotNull(Vex(SpecId.HitAndRun).Send(1, Verb.CastE, x: 1).Until(1)[1].Mark);
            foreach (var (tick, isBack) in new[] { (Landing + 90, true), (Landing + 91, false) })
            {
                // Somebody else may have done it.
                var hunt = Vex(SpecId.Executioner).Send(1, Verb.CastE, x: 1).Until(9).Hit(tick, 2, 4, 100_000).Until(tick + 2);
                Assert.False(hunt[4].IsAlive);
                Assert.Equal(isBack ? 1 : 0, hunt[1].Abilities[(int)AbilitySlot.E].Charges);
            }
        }

        [Fact]
        public void His_guard_no_longer_shakes_off_slows()
        {
            foreach (var spec in new[] { SpecId.HitAndRun, SpecId.Executioner })
            {
                var match = Vex(spec);
                Slow(match, 1);
                match.Send(1, Verb.CastW, x: 1).Hit(3, 4, 1, 50).Until(5);
                Assert.Empty(match.Damage(4, 1));
                Assert.Equal(spec == SpecId.Executioner, match[1].Has(StatusKind.Slow));
            }
        }

        [Fact]
        public void Arc_marks_the_next_one()
        {
            var match = Vex(SpecId.Executioner, UpgradeId.Arc).Put(5, 6_000, 1_500).Put(6, 4_000, 2_900).Send(1, Verb.CastE, x: 1).Until(Landing + 1);
            Assert.Equal((5, Landing + 120), (match[1].Mark!.Value.TargetId, match[1].Mark!.Value.EndTick));
            Assert.Null(Vex(SpecId.Executioner, UpgradeId.Arc).Put(5, 7_100).Send(1, Verb.CastE, x: 1).Until(Landing + 1)[1].Mark);
            // A block stops that too.
            var blocked = Vex(SpecId.Executioner, UpgradeId.Arc).Put(5, 6_000).Until(2).Send(1, Verb.CastE, x: 1).Until(6).Send(4, Verb.CastW, x: -1).Until(20);
            Assert.Empty(blocked.Damage(1, 4));
            Assert.Null(blocked[1].Mark);
        }

        [Fact]
        public void Bleed_comes_again_and_no_guard_stops_it()
        {
            var match = Vex(SpecId.Executioner, UpgradeId.Bleed).Send(1, Verb.CastE, x: 1).Until(Landing + 28).Send(4, Verb.CastW, x: -1).Until(150);
            Assert.Equal(new[] { (Landing, match.On(4, 160)), (Landing + 30, match.On(4, 16)), (Landing + 60, match.On(4, 16)), (Landing + 90, match.On(4, 16)) }, match.Damage(1, 4));
            Assert.DoesNotContain(match.Events, e => e.Kind == SimEventKind.Blocked);
            // It can kill, and the kill is his.
            var weak = Vex(SpecId.Executioner, UpgradeId.Bleed).Send(1, Verb.CastE, x: 1).Until(Landing + 5);
            weak[4].Hp = 5;
            weak.Until(Landing + 31);
            Assert.Equal((4, 1), (weak.Last.Deaths.Single().VictimId, weak.Last.Deaths.Single().KillerId));
        }

        // ---- Mira: Healer

        [Fact]
        public void Whoever_the_Healer_heals_is_harder_to_hurt()
        {
            var match = Mira(SpecId.Healer).Put(2, 3_000).Put(4, 6_000);
            int armor = match[2].Sheet![StatKind.Armor], magic = match[2].Sheet![StatKind.MagicResist];
            match[2].Hp -= 300;
            match.Send(1, Verb.CastQ, x: 1).Until(30);
            Assert.Equal((armor + 8, magic + 8), (match[2].Sheet![StatKind.Armor], match[2].Sheet![StatKind.MagicResist]));
            Assert.Equal(match.On(4, 95, HitKind.Magic), Assert.Single(match.Damage(1, 4)).Amount);
            (int heal, int amount) = Heals(match, 2).Single();
            Assert.Equal(80, amount);
            Assert.Equal(armor + 8, match.Until(heal + 120)[2].Sheet![StatKind.Armor]);
            Assert.Equal(armor, match.Step().Step()[2].Sheet![StatKind.Armor]);
        }

        [Fact]
        public void Her_beacon_sings()
        {
            var match = Mira(SpecId.Healer).Put(2, 5_000, 2_900).Put(3, 5_000, 3_100).Put(4, 5_000, -500).Send(1, Verb.CastE, x: 5_000).Until(20);
            foreach (int id in new[] { 1, 2, 3 }) match[id].Hp -= 300;
            Slow(match, 2);
            int[] before = new[] { 1, 2, 3 }.Select(id => match[id].Hp).ToArray();
            match.Send(1, Verb.CastE, x: 1).Step();
            Assert.Equal(new[] { before[0], before[1] + 110, before[2] }, new[] { 1, 2, 3 }.Select(id => match[id].Hp));
            Assert.Equal(default, match[1].Position); // no way out any more
            Assert.Empty(match.World.Beacons);
            Assert.True(match[2].Has(StatusKind.Slow));
            Assert.Equal(new[] { (20, 110) }, Heals(match.Until(60), 2)); // and nothing after it
            // Used up is used up.
            Assert.Equal(CastRefusalReason.NotReady, Assert.Single(match.Send(1, Verb.CastE, x: 1).Step().Last.CastRefusals).Reason);

            // She stands in it herself.
            var alone = Mira(SpecId.Healer).Send(1, Verb.CastE, x: 1_000).Until(20);
            alone[1].Hp -= 200;
            int left = alone[1].Hp;
            Assert.Equal(left + 110, alone.Send(1, Verb.CastE, x: 1).Step()[1].Hp);
        }

        [Fact]
        public void Echo_sings_once_more_and_Far_Song_reaches_further()
        {
            var match = Mira(SpecId.Healer, UpgradeId.Echo).Put(2, 5_000).Put(3, 9_000).Send(1, Verb.CastE, x: 5_000).Until(20);
            foreach (int id in new[] { 2, 3 }) match[id].Hp -= 500;
            match.Send(1, Verb.CastE, x: 1).Until(40).Put(3, 6_000).Until(100);
            Assert.Equal(new[] { (20, 110), (50, 55) }, Heals(match, 2));
            Assert.Equal(new[] { (50, 55) }, Heals(match, 3));

            var far = Mira(SpecId.Healer, UpgradeId.FarSong).Put(2, 5_000, 3_900).Send(1, Verb.CastE, x: 5_000).Until(20);
            far[2].Hp -= 500;
            Slow(far, 2);
            far.Send(1, Verb.CastE, x: 1).Until(100);
            Assert.Equal(new[] { (20, 110) }, Heals(far, 2));
            Assert.False(far[2].Has(StatusKind.Slow));
        }

        // ---- Mira: Battlemage

        [Fact]
        public void The_Battlemage_heals_nobody()
        {
            var match = Mira(SpecId.Battlemage).Put(2, 3_000).Put(4, 1_500, 1_500);
            foreach (int id in new[] { 1, 2 }) match[id].Hp = 300;
            match.Send(1, Verb.CastQ, x: 1).Until(20).Send(1, Verb.CastW, x: 1).Hit(22, 4, 1, 50).Until(40).Send(1, Verb.CastR, x: 1_000).Until(160);
            Assert.Contains(match.Events, e => e.Kind == SimEventKind.Blocked);
            Assert.Equal(3, match.Damage(1, 4).Length); // the field beats as always, and harder
            Assert.Equal(match.On(4, 110, HitKind.Magic), match.Damage(1, 4)[0].Amount);
            Assert.DoesNotContain(match.Events, e => e.Kind == SimEventKind.HealthGained);
            Assert.Equal(new SpecMatch(MiraKit.Practice)[2].Sheet![StatKind.Armor], match[2].Sheet![StatKind.Armor]);
        }

        /// <summary>Lets her throw a bolt every 40 ticks.</summary>
        private static SpecMatch Bolts(SpecMatch match, int count, Action<int>? before = null)
        {
            for (int i = 0; i < count; i++)
            {
                before?.Invoke(i);
                Refill(match);
                match.Send(1, Verb.CastQ, x: 1).Until((i + 1) * 40);
            }
            return match;
        }

        [Fact]
        public void Every_third_bolt_bursts()
        {
            var match = Mira(SpecId.Battlemage).Put(4, 4_000).Put(5, 4_000, 1_900).Put(6, 4_000, 2_100);
            foreach (int id in new[] { 4, 5, 6 }) match[id].Shields = new[] { new Shield(1, Never) };
            int speed = Speed(match, 1);
            Bolts(match, 2);
            Assert.Empty(match.Damage(1, 5));
            Assert.Equal(speed, Speed(match, 1));
            Refill(match);
            match.Send(1, Verb.CastQ, x: 1).Until(100);
            Assert.Equal(speed * 12 / 10, Speed(match, 1));
            match.Until(130);
            Assert.Equal(speed, Speed(match, 1));
            int tick = match.Damage(1, 5).Single().Tick;
            Assert.Equal(new[] { match.On(4, 165, HitKind.Magic), match.On(4, 60, HitKind.Magic) }, match.Damage(1, 4).Where(d => d.Tick == tick).Select(d => d.Amount));
            Assert.Empty(match.Damage(1, 6));
            Assert.False(match[5].Has(StatusKind.Slow));
            // The burst is no charge itself: the next one comes three bolts later.
            for (int i = 0; i < 3; i++)
            {
                Assert.Single(match.Damage(1, 5));
                Refill(match);
                match.Send(1, Verb.CastQ, x: 1).Until(170 + 40 * i);
            }
            Assert.Equal(2, match.Damage(1, 5).Length);
        }

        [Fact]
        public void One_bolt_through_two_is_one_charge()
        {
            var match = Bolts(Mira(SpecId.Battlemage).Put(4, 3_000).Put(5, 5_000), 2);
            Assert.Equal((2, 2), (match.Damage(1, 4).Length, match.Damage(1, 5).Length));
            // On the third it bursts at the first one it meets, and reaches the other one: exactly 2 m between them.
            Refill(match);
            match.Send(1, Verb.CastQ, x: 1).Until(120);
            Assert.Equal((4, 4), (match.Damage(1, 4).Length, match.Damage(1, 5).Length));
        }

        [Fact]
        public void A_blocked_bolt_is_no_charge()
        {
            var match = Mira(SpecId.Battlemage, red: KiteKit.Practice).Put(4, 4_000).Put(5, 4_000, 1_500);
            Bolts(match, 3, i => { if (i == 1) match[4].Guard = new GuardWindow(match.World.Tick + 30, Direction.From(new Vec2(-1, 0))); });
            Assert.Contains(match.Events, e => e.Kind == SimEventKind.Blocked);
            Assert.Equal(2, match.Damage(1, 4).Length);
            Assert.Empty(match.Damage(1, 5));
        }

        [Fact]
        public void A_swap_leaves_a_burst_and_Backdraft_slows()
        {
            foreach (var upgrade in new[] { UpgradeId.Overload, UpgradeId.Backdraft })
            {
                var match = Mira(SpecId.Battlemage, upgrade).Put(4, 1_500).Put(5, 2_100).Send(1, Verb.CastE, y: 5_000).Until(20).Send(1, Verb.CastE, x: 1).Until(22);
                Assert.Equal(new Vec2(0, 5_000), match[1].Position);
                Assert.Equal((20, match.On(4, 100, HitKind.Magic)), Assert.Single(match.Damage(1, 4)));
                Assert.Empty(match.Damage(1, 5));
                Assert.Equal(upgrade == UpgradeId.Backdraft, match[4].Has(StatusKind.Slow));
            }
            // Nobody else's does.
            Assert.Empty(new SpecMatch(MiraKit.Practice).Put(1, 0).Put(4, 1_500).Send(1, Verb.CastE, y: 5_000).Until(20).Send(1, Verb.CastE, x: 1).Until(22).Damage(1, 4));
        }

        [Theory]
        [InlineData(UpgradeId.Overload, 60, 1)]
        [InlineData(UpgradeId.Overload, 61, 0)]
        [InlineData(UpgradeId.Backdraft, 20, 0)]
        public void Overload_goes_through_a_guard(UpgradeId upgrade, int wait, int through)
        {
            var match = Mira(SpecId.Battlemage, upgrade, KiteKit.Practice).Put(4, 4_000).Send(1, Verb.CastE, x: -1).Until(20).Send(1, Verb.CastE, x: 1).Until(20 + wait);
            void Bolt()
            {
                Refill(match);
                match[4].Guard = new GuardWindow(match.World.Tick + 30, Direction.From(new Vec2(-1, 0)));
                match.Send(1, Verb.CastQ, x: 1).Until(match.World.Tick + 40);
            }
            Bolt();
            Assert.Equal(through, match.Damage(1, 4).Length);
            if (through == 1) Assert.Equal(match.On(4, 82, HitKind.Magic), match.Damage(1, 4)[0].Amount);
            Bolt(); // only the first
            Assert.Equal(through, match.Damage(1, 4).Length);
        }

        // ---- all of them

        /// <summary>In the middle of everything a copy goes on as the original, and every field that decides something is in the checksum.</summary>
        [Fact]
        public void A_copy_goes_on_alike()
        {
            foreach (var (spec, upgrade) in SpecTable.All.Where(s => s.Hero == StatTable.Vex || s.Hero == StatTable.Mira).SelectMany(s => new[] { (s.Id, s.LeftUpgrade), (s.Id, s.RightUpgrade) }))
            {
                var kit = SpecTable.Of(spec).Hero == StatTable.Vex ? VexKit.Practice : MiraKit.Practice;
                var match = new SpecMatch(kit, tick: 1).Put(1, 0).Put(2, 1_000, 1_000).Put(4, 2_000).Put(5, 3_500, 500).Take(1, spec, upgrade);
                void Play(SpecMatch m, int until)
                {
                    while (m.World.Tick < until)
                    {
                        int t = m.World.Tick;
                        if (t % 25 == 3) m.Send(1, Verb.CastQ, x: 1);
                        if (t % 25 == 14) m.Send(1, Verb.CastE, x: 1_000);
                        if (t == 95) m.Send(1, Verb.CastR, x: 1_000);
                        Refill(m);
                        m.Step();
                    }
                }
                for (int from = 20; from <= 120; from += 7)
                {
                    Play(match, from);
                    var copy = match.Copy();
                    Assert.Equal(Checksum(match.World), Checksum(copy.World));
                    var twin = match.Copy();
                    Play(copy, from + 60);
                    Play(twin, from + 60);
                    Assert.Equal(Checksum(twin.World), Checksum(copy.World));
                }
            }
        }

        /// <summary>From the choice on, in a recording of a whole field: played again it is the same to the last bit.</summary>
        [Fact]
        public void A_recording_plays_again()
        {
            int opens = ChoiceClock.OpenTick(ChoiceTier.Branch), counts = ChoiceClock.DeadlineTick(ChoiceTier.Branch);
            var map = new NamedMap("test-map", TestField.Map);
            var kits = new[] { VexKit.Practice, MiraKit.Practice, BraumKit.Practice };
            var simulation = new Simulation(5, kits.Concat(kits).ToArray(), map.Map);
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current, map: map);
            var random = new RandomStream(4, "specs");
            var world = simulation.World;
            var next = new int[6];
            int back = 0;
            for (int tick = 0; tick < counts + 1_500; tick++)
            {
                var orders = new List<StampedCommand>();
                for (int seat = 0; seat < 6; seat++)
                {
                    void Send(Verb verb, int target, Vec2 aim) => orders.Add(new StampedCommand(tick, new Command(seat, ++next[seat], 0, verb, target, aim.X, aim.Y)));
                    if (tick == opens + 10 * seat) Send(Verb.Choose, 1 + seat / 3, default);
                    if (tick % 5 != 0 || tick < counts - 400) continue;
                    if (random.Next(3) == 0) Send(Verb.AttackTarget, 1 + (seat / 3 * 3 + 3 + random.Next(3)) % 6, default);
                    else if (random.Next(3) == 0) Send(Verb.CastQ + random.Next(4), 0, new Vec2(random.Next(2_001) - 1_000, random.Next(2_001) - 1_000));
                    else Send(Verb.Move, 0, new Vec2(random.Next(6_000) - 3_000, random.Next(6_000) - 3_000));
                }
                recorder.Step(orders);
                if (world.Beacons.Any(b => b.OwnerId == 1)) back++;
            }
            Assert.Equal(new[] { SpecId.HitAndRun, SpecId.Battlemage, SpecId.Warrior, SpecId.Executioner, SpecId.Healer, SpecId.Vanguard }, world.Heroes.Select(h => h.Spec.Spec));
            Assert.True(back > 0, "He never leapt.");
            Assert.Equal(ReplayReadStatus.Ok, MatchReplayStatus(recorder, out var replay));
            var verdict = ReplayVerifier.Verify(replay, RulesVersion.Current, map);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }

        private static ReplayReadStatus MatchReplayStatus(ReplayRecorder recorder, out MatchReplay replay)
        {
            var status = MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var read, out _);
            replay = read!;
            return status;
        }
    }
}
