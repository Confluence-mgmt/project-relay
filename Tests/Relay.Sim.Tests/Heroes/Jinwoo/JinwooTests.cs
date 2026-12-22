using Relay.Sim;
using Relay.Sim.Tests.Camps;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Heroes.Jinwoo
{
    /// <summary>Jinwoo as a player has him. All numbers here come from SPEC sections 08, 11, 12, 13 and 38.</summary>
    public class JinwooTests
    {
        private static readonly int[] AllSeats = { 0, 1, 2, 3, 4, 5 };

        private readonly ITestOutputHelper _output;

        public JinwooTests(ITestOutputHelper output) => _output = output;

        /// <summary>The training target of section 13: 1600 HP, and a recorded attack of 300. It can guard, but only when told to.</summary>
        private static readonly HeroDef Target = new HeroDef(1_600, 5_500, 500, new BasicAttackDef(300, 2_000, 30, 6, 0), w: JinwooKit.Hero.W);

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        [Fact]
        public void Numbers_of_sections_11_and_12()
        {
            // TestWorlds writes them out a second time.
            HeroDef expected = TestWorlds.JinwooWithAbilities();
            Assert.Equal(StartOf(expected), StartOf(JinwooKit.Practice));
            Assert.NotEqual(StartOf(expected), StartOf(JinwooKit.Hero));
            Assert.Equal(new[] { 0, 0, 0, 2_700 }, Enum.GetValues<AbilitySlot>().Select(s => JinwooKit.Hero.Ability(s)!.UnlockTick));

            static ulong StartOf(HeroDef def) => TestWorlds.Checksum(new WorldState(1, Enumerable.Repeat(def, 6).ToArray()));
        }

        [Fact]
        public void T07_reference_ledger()
        {
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(1_500, 0));

            // Three basics.
            match.At(0, Verb.AttackTarget, target: 4).Until(67);
            Assert.Equal(1_300, match.Enemy.Hp);

            // Q.
            match.At(67, Verb.Stop).At(67, Verb.CastQ, 1_000).Until(124);
            Assert.Equal(880, match.Enemy.Hp);

            // The target strikes on 136 and stops. The guard is up from 133 to 138.
            match.At(130, Verb.AttackTarget, target: 1, seat: 3).At(133, Verb.CastW, 1_000).At(137, Verb.Stop, seat: 3).Until(138);
            Assert.Equal((880, 1_200, 14_000), (match.Enemy.Hp, match.Hero.Hp, match.Hero.AttackerBp));
            var blocked = Assert.Single(match.Events, e => e.Kind == SimEventKind.Blocked);
            Assert.Equal((136, 300), (blocked.Tick, blocked.Amount));

            // Two punches with the bonus.
            match.At(140, Verb.AttackTarget, target: 4).At(177, Verb.Stop).Until(178);
            Assert.Equal(600, match.Enemy.Hp);

            // Out of the blast and back.
            match.At(180, Verb.CastE, -1_000).Until(187);
            Assert.Equal(At(-4_500, 0), match.Hero.Position);
            match.At(189, Verb.CastE, 1_000).Until(196);
            Assert.Equal(At(0, 0), match.Hero.Position);
            Assert.Equal((600, 0), (match.Enemy.Hp, match[AbilitySlot.E].Charges));

            // The last punch with the bonus.
            match.At(200, Verb.AttackTarget, target: 4).At(207, Verb.Stop).Until(208);
            Assert.Equal(460, match.Enemy.Hp);

            // The bonus lasts 210 ticks. Then the dragon: 300, and what is left is under 240.
            Assert.Equal(14_000, match.Until(346).Hero.AttackerBp);
            Assert.Equal(10_000, match.Until(347).Hero.AttackerBp);
            match.At(350, Verb.CastR, 1_000).Until(400);
            Assert.Equal(0, match.Enemy.Hp);

            int left = 1_600;
            Assert.Equal(new[] { 1_500, 1_400, 1_300, 1_245, 1_190, 1_135, 1_080, 880, 740, 600, 460, 160, 0 },
                match.LossesOf(match.Enemy).Select(loss => left -= loss.Amount));
            Assert.Equal((SimEventKind.Executed, 160, SimEventFlags.Lethal), (match.Events[^1].Kind, match.Events[^1].Amount, match.Events[^1].Flags));
            Assert.Equal(1_200, match.Hero.Hp);
            Assert.Empty(match.LossesOf(match.Hero));
            Assert.Empty(match.Refusals);
        }

        // The dragon leaves on tick 27 from 2 m, flies 0.6 m a tick, and touches at 1.25 + 0.5 m. So it needs 1.25 m, and lands on 29.
        [Theory]
        [InlineData(540, false, 240)]
        [InlineData(539, false, 0)]
        [InlineData(539, true, 539)]
        [InlineData(540, true, 540)]
        [InlineData(300, false, 0)]
        public void T08_execute_edge(int hp, bool guards, int left)
        {
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(5_000, 0));
            match.Enemy.Hp = hp;
            match.At(0, Verb.CastR, 1_000);
            if (guards) match.At(27, Verb.CastW, -1_000, seat: 3);
            match.Until(29);
            Assert.Equal(hp, match.Enemy.Hp);
            match.Until(120);

            Assert.Equal(left, match.Enemy.Hp);
            var expected = guards ? new (SimEventKind, int, SimEventFlags)[] { (SimEventKind.Blocked, 300, SimEventFlags.None) }
                : hp == 540 ? new[] { (SimEventKind.Damage, 300, SimEventFlags.None) }
                : hp == 539 ? new[] { (SimEventKind.Damage, 300, SimEventFlags.None), (SimEventKind.Executed, 239, SimEventFlags.Lethal) }
                : new[] { (SimEventKind.Damage, 300, SimEventFlags.Lethal) };
            var on = match.Events.Where(e => e.TargetId == 4).ToArray();
            Assert.Equal(expected, on.Select(e => (e.Kind, e.Amount, e.Flags)));
            Assert.All(on, e => Assert.Equal(29, e.Tick));
            Assert.Equal(At(5_000, 0), match.Enemy.Position);
            Assert.Empty(match.World.Projectiles);
        }

        [Fact]
        public void Hundred_fists_timing()
        {
            // Exactly 2.8 m, exactly 3.2 m (4 to 3 to 5 is 36.9 degrees), and one millimetre more to the side. He stands until the cross is out.
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(2_800, 0), At(2_560, 1_920), At(2_560, -1_921));
            match.At(0, Verb.CastQ, 1_000).At(49, Verb.CastE, 0, -1_000).At(53, Verb.CastE, 0, -1_000).Until(57);

            Assert.Equal(new[] { (5, 55), (14, 55), (23, 55), (32, 55), (48, 200) }, match.LossesOf(match.World.Heroes[3]));
            Assert.Equal(new[] { (48, 200) }, match.LossesOf(match.World.Heroes[4]));
            Assert.Empty(match.LossesOf(match.World.Heroes[5]));
            Assert.Equal(new[] { 5, 14, 23, 32, 48 }, match.TicksOf(SimEventKind.CastReleased));

            // Locked through 56. The dash kept in the last four ticks starts on 57.
            Assert.Equal(At(0, 0), match.Hero.Position);
            Assert.Equal(new[] { (49, CastRefusalReason.Busy) }, match.Refusals);
            Assert.Equal(At(0, -642), match.Until(58).Hero.Position);
            Assert.Equal((0, 210), (match[AbilitySlot.Q].Charges, match[AbilitySlot.Q].NextChargeTick));
        }

        [Fact]
        public void Dragon_kick_timing()
        {
            // Two in a row to the north. The dragon stops at the first.
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(0, 10_000), At(0, 12_000));
            match.At(0, Verb.CastR, 0, 1_000).At(5, Verb.Move, 9_000, 2_000).Until(6);
            Assert.Equal(At(0, 0), match.Hero.Position);
            Assert.Equal(At(0, 111), match.Until(7).Hero.Position);
            Assert.InRange(match.Until(23).Hero.Position.Y, 1_880, 1_890);
            Assert.Equal(At(0, 2_000), match.Until(24).Hero.Position);

            Assert.Empty(match.Until(27).World.Projectiles);
            var dragon = Assert.Single(match.Until(28).World.Projectiles);
            Assert.Equal((At(0, 2_000), 27), (dragon.Origin, dragon.StartTick));
            Assert.Equal(new[] { 27 }, match.TicksOf(SimEventKind.CastReleased));

            // It needs 6.25 m to touch, at 0.6 m a tick. The kick itself does no damage.
            Assert.Equal(At(0, 2_000), match.Until(45).Hero.Position);
            Assert.Equal(At(183, 2_000), match.Until(46).Hero.Position);
            Assert.Equal(new[] { (37, 300) }, match.LossesOf(match.World.Heroes[3]));
            Assert.Empty(match.LossesOf(match.World.Heroes[4]));
            Assert.Equal((0, 1_650), (match[AbilitySlot.R].Charges, match[AbilitySlot.R].NextChargeTick));
        }

        [Fact]
        public void Slide_stops_at_a_body() // ruling R70
        {
            // 1.5 m away: he comes half a metre near and no further, on the fifth step. The enemy stays, and the kick is as always.
            var match = new PracticeMatch(JinwooKit.Practice, Target, At(1_500, 0)).At(0, Verb.CastR, 1_000).Until(28);
            Assert.InRange(match.Hero.Position.X, 498, 501);
            Assert.InRange(match.Enemy.Position.X, 1_500, 1_501);
            Assert.Equal(new[] { (27, 300) }, match.LossesOf(match.Enemy));
            Assert.Equal(new[] { 27 }, match.TicksOf(SimEventKind.CastReleased)); // the body is no hit

            // Touching from the start he does not slide at all. Someone behind or beside him is not in the way, and at 3 m nobody is.
            Assert.Equal(0, new PracticeMatch(JinwooKit.Practice, Target, At(1_000, 0)).At(0, Verb.CastR, 1_000).Until(30).Hero.Position.X);
            foreach (var place in new[] { At(-1_000, 0), At(0, 1_000), At(3_000, 0) })
            {
                var free = new PracticeMatch(JinwooKit.Practice, Target, place).At(0, Verb.CastR, 1_000).Until(30);
                Assert.Equal((At(2_000, 0), place), (free.Hero.Position, free.Enemy.Position));
            }

            // An ally is a body too.
            var ally = new PracticeMatch(JinwooKit.Practice, Target, At(9_000, 0));
            ally.World.Heroes[1].Position = At(1_500, 0);
            Assert.InRange(ally.At(0, Verb.CastR, 1_000).Until(30).Hero.Position.X, 498, 501);
            Assert.InRange(ally.World.Heroes[1].Position.X, 1_500, 1_501);

            // Two who slide at each other from 3 m meet in the middle. One who dashes through in front of him is in the air and stops nobody.
            var both = new PracticeMatch(JinwooKit.Practice, JinwooKit.Practice, At(3_000, 0)).At(0, Verb.CastR, 1_000).At(0, Verb.CastR, -1_000, seat: 3).Until(26);
            Assert.InRange(both.Hero.Position.X, 998, 1_001);
            Assert.Equal(3_000, both.Hero.Position.X + both.Enemy.Position.X);
            var crossing = new PracticeMatch(JinwooKit.Practice, JinwooKit.Practice, At(2_000, -2_250)).At(0, Verb.CastR, 1_000).At(8, Verb.CastE, 0, 1_000, seat: 3).Until(26);
            Assert.Equal(At(2_000, 0), crossing.Hero.Position);
        }

        /// <summary>
        /// The first route of SPEC section 09 on the real map, against live camps: basics, and Hundred Fists whenever it is ready. The numbers of the
        /// camps are for a steady 100 damage a second. Within 10% of them he is neither faster nor slower than he should be.
        /// </summary>
        [Fact]
        public void First_route_times()
        {
            const int jungler = 1;
            var match = new CampMatch();
            match.Place(0, -68_000, 2_000).Place(jungler, -68_000, 0).Place(2, -68_000, -2_000);
            HeroState hero = match[jungler];
            int fists = 0;
            foreach (var (camp, attackSeconds, deadAt) in new[] { (CampMatch.Fang, 18, 28), (CampMatch.Shell, 20, 53), (CampMatch.Ember, 22, 80) })
            {
                Vec2 home = match.Of(camp).State.Home;
                match.Walk(jungler, home.X - 1_500, home.Y);
                while (match.Deaths.All(d => d.VictimId != camp))
                {
                    Assert.True(match.Tick < 3_600, $"Camp {camp} still has {match.Of(camp).State.Hp} HP.");
                    if (match.Of(camp).IsAlive)
                    {
                        if (hero.OrderTargetId != camp) match.Attack(jungler, camp);
                        Vec2 aim = match.Of(camp).Place - hero.Position;
                        AbilityState q = hero.Abilities[(int)AbilitySlot.Q];
                        bool isReady = q.Charges > 0 || q.NextChargeTick <= match.Tick;
                        if (isReady && !hero.Windup.HasValue && !hero.Cast.HasValue && aim.Length <= 2_800)
                        {
                            match.Order(jungler, Verb.CastQ, x: aim.X, y: aim.Y);
                            fists++;
                        }
                    }
                    match.Step();
                }
                var hits = match.Events.Where(e => e.TargetId == camp && e.Kind == SimEventKind.Damage).ToArray();
                double first = hits[0].Tick / 30.0, dead = hits[^1].Tick / 30.0;
                _output.WriteLine($"Camp {camp}: from {first:0.0} to {dead:0.0} s, that is {dead - first:0.0} of {attackSeconds}. He has {hero.Hp} HP.");
                Assert.InRange(dead, deadAt * 0.9, deadAt * 1.1);
                Assert.InRange(dead - first, attackSeconds * 0.9, attackSeconds * 1.1);
            }
            Assert.True(fists >= 6, $"Only {fists} times Q.");
        }

        [Fact]
        public void Ultimate_unlocks_at_ninety_seconds()
        {
            const int unlock = 90 * Simulation.TicksPerSecond;
            var match = new PracticeMatch(JinwooKit.Hero, Target);
            Assert.Equal((1, 0, unlock), (match[AbilitySlot.R].Charges, match[AbilitySlot.R].NextChargeTick, match[AbilitySlot.R].NextCastTick));

            // Not even kept for later when it is a little early, and also refused as not ready while Q runs.
            foreach (int tick in new[] { 0, unlock - 4, unlock - 1 }) match.At(tick, Verb.CastR, 1_000);
            match.At(unlock, Verb.CastR, 1_000).Until(unlock + 100);
            Assert.Equal(new[] { 0, unlock - 4, unlock - 1 }.Select(t => (t, CastRefusalReason.NotReady)), match.Refusals);
            Assert.Equal(new[] { unlock }, match.TicksOf(SimEventKind.CastStarted));
            Assert.Equal(unlock + 1_650, match[AbilitySlot.R].NextChargeTick);

            // Q gives control back on the unlock tick. An R pressed in its last ticks is still before the unlock.
            var during = new PracticeMatch(JinwooKit.Hero, Target);
            during.At(unlock - 57, Verb.CastQ, 1_000).At(unlock - 20, Verb.CastR, 1_000).At(unlock - 2, Verb.CastR, 1_000).Until(unlock + 10);
            Assert.Equal(new[] { unlock - 20, unlock - 2 }.Select(t => (t, CastRefusalReason.NotReady)), during.Refusals);
            Assert.Equal(new[] { unlock - 57 }, during.TicksOf(SimEventKind.CastStarted));

            // A practice match has it from the start, and nothing else is different.
            var practice = new PracticeMatch(JinwooKit.Practice, Target);
            Assert.Equal(new[] { 0 }, practice.At(0, Verb.CastR, 1_000).Until(1).TicksOf(SimEventKind.CastStarted));

            // Both kinds of match can be recorded, and the file knows which one it was.
            foreach (var (def, starts) in new[] { (JinwooKit.Hero, 0), (JinwooKit.Practice, 1) })
            {
                var recorder = new ReplayRecorder(new Simulation(1, Enumerable.Repeat(def, 6).ToArray()), RulesVersion.Current);
                recorder.Step(new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, 0, 1_000, 0)) });
                Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var replay, out _));
                Assert.Equal(starts, new ReplayPlayer(replay!).Step().Events.Count);
                Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(replay!, RulesVersion.Current).Outcome);
            }
        }

        // The first dash gives control back on 7, and the second may start on 9 (rulings R17 and R20).
        [Theory]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        public void Early_second_dash_beats_the_basic(int press)
        {
            // Without a second E the standing attack order starts a basic at once.
            var single = Dash();
            Assert.Equal(new[] { 7 }, single.Until(9).TicksOf(SimEventKind.AttackStarted));

            // The second one goes past the target, who then is attacked from the other side.
            var match = Dash().At(press, Verb.CastE, 1_000, 500);
            match.Until(9);
            Assert.Empty(match.TicksOf(SimEventKind.AttackStarted));
            match.Until(24);
            Assert.Equal(new[] { 0, 9 }, match.TicksOf(SimEventKind.CastStarted));
            Assert.Empty(match.Refusals);
            Assert.True(match.Hero.Position.X > match.Enemy.Position.X);
            Assert.Equal(OrderKind.Attack, match.Hero.Order);
            Assert.InRange(Assert.Single(match.Until(40).TicksOf(SimEventKind.AttackStarted)), 16, 30);

            static PracticeMatch Dash() => new PracticeMatch(JinwooKit.Hero, Target, new Vec2(5_800, 0))
                .At(0, Verb.AttackTarget, target: 4).At(0, Verb.CastE, 1_000);
        }

        /// <summary>
        /// Everyone is Jinwoo, but nobody comes back from death yet, so two on each team have the HP to last to the end.
        /// The third can die, and also be finished off by a dragon.
        /// </summary>
        private static Simulation LongMatch()
        {
            var team = new[] { With(JinwooKit.Practice, 8_000), With(JinwooKit.Hero, 200_000), With(JinwooKit.Practice, 200_000) };
            return new Simulation(2026, team.Concat(team).ToArray());

            static HeroDef With(HeroDef j, int maxHp) => new HeroDef(maxHp, j.SpeedMmPerSec, j.RadiusMm, j.Basic, j.Q, j.W, j.E, j.R);
        }

        [Fact]
        public void Random_play_replays()
        {
            const int ticks = 10_000;
            var simulation = LongMatch();
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current);
            var events = new List<SimEvent>();
            var refused = new List<CastRefusalReason>();
            var original = new List<ulong>();
            foreach (var arrived in CommandScript.RandomWithCasts(42, ticks, AllSeats))
            {
                var tick = recorder.Step(arrived);
                events.AddRange(tick.Events);
                refused.AddRange(tick.CastRefusals.Select(r => r.Reason));
                original.Add(TestWorlds.Checksum(simulation.World));
            }

            // Every tick, played again from the bytes of the file.
            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var replay, out _));
            var player = new ReplayPlayer(replay!);
            var played = new List<ulong>();
            while (!player.IsAtEnd)
            {
                player.Step();
                played.Add(TestWorlds.Checksum(player.World));
            }
            ChecksumLog.AssertSame(original, played);
            var verdict = ReplayVerifier.Verify(replay!, RulesVersion.Current);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);

            // It was worth playing: all that a Jinwoo can do was done, on every button, to the end. With other rules another seed may be needed for that.
            var notHis = new[] { SimEventKind.CastCancelled, SimEventKind.ShieldGained, SimEventKind.ShieldDamaged, SimEventKind.StatusApplied };
            foreach (var slot in Enum.GetValues<AbilitySlot>())
                Assert.InRange(events.Count(e => e.Kind == SimEventKind.CastStarted && e.Amount == (int)slot), 20, ticks);
            Assert.Equal(Enum.GetValues<SimEventKind>().Except(notHis), events.Select(e => e.Kind).Distinct().Order());
            Assert.Equal(new[] { CastRefusalReason.NotReady, CastRefusalReason.Busy }, refused.Distinct().Order());
            Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.Tick > ticks - 300);

            // The same on every computer. It changes only together with RulesVersion.
            Assert.Equal("81f68df7d6e74c10", original[^1].ToString("x16"));
        }

        [Fact]
        public void A_mirror_match_with_abilities_is_fair()
        {
            int blocked = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                const int ticks = 3_000;
                var script = CommandScript.RandomWithCasts(seed, ticks, AllSeats);
                var swapped = CommandScript.Mirrored(script);
                Simulation match = LongMatch(), mirror = LongMatch();
                for (int i = 0; i < ticks; i++)
                {
                    var a = match.Step(script[i]);
                    var b = mirror.Step(swapped[i]);
                    SimulationTests.AssertMirrored(match.World, mirror.World);
                    Assert.Equal(SimulationTests.Outcomes(a, id => id), SimulationTests.Outcomes(b, CommandScript.MirroredId));
                }

                // Red does exactly what blue does, swapped, in one match. Neither may get ahead.
                var blue = CommandScript.RandomWithCasts(seed, ticks, 0, 1, 2);
                var red = CommandScript.Mirrored(blue);
                var even = LongMatch();
                for (int i = 0; i < ticks; i++)
                {
                    var tick = even.Step(blue[i].Concat(red[i]).ToList());
                    blocked += tick.Events.Count(e => e.Kind == SimEventKind.Blocked);
                    SimulationTests.AssertMirrored(even.World, even.World);
                }
                Assert.Contains(even.World.Heroes, h => h.Hp < h.Def.MaxHp);
            }
            Assert.True(blocked >= 3, $"Only {blocked} hits were blocked.");
        }
    }
}
