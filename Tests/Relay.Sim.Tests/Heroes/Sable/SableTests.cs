using Relay.Sim.Tests.Camps;
using Relay.Sim.Tests.Combat;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Heroes.Sable
{
    /// <summary>Sable as a player has the hero. All numbers here come from SPEC sections 11, 15, 37 and 38. Her health and growth are those of STATS.md.</summary>
    public class SableTests
    {
        private const int Press = 10;

        private static readonly int[] AllSeats = { 0, 1, 2, 3, 4, 5 };

        /// <summary>Lasts through everything here, has no armor, and can guard like Jinwoo.</summary>
        private static readonly HeroDef Tough = new HeroDef(100_000, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0), w: JinwooKit.Hero.W);

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        /// <summary>Sable at zero, with Eclipse from the start.</summary>
        private static PracticeMatch Match(params Vec2[] enemies) => new PracticeMatch(SableKit.Practice, Tough, enemies);

        [Fact]
        public void Numbers_of_sections_11_and_15()
        {
            HeroDef sable = SableKit.Hero;
            Assert.Equal((865, 5_100, 500), (sable.MaxHp, sable.SpeedMmPerSec, sable.RadiusMm));
            // 1.05 s and 0.23 s, the last rounded up to ticks.
            Assert.Equal((68, 6_000, 31, 7, 18_000), (sable.Basic.Damage, sable.Basic.RangeMm, sable.Basic.PeriodTicks, sable.Basic.WindupTicks, sable.Basic.ProjectileSpeedMmPerSec));
            Assert.Equal(new[] { 180, 360, 330, 1_800 }, new[] { sable.Q!, sable.W!, sable.E!, sable.R! }.Select(a => a.CooldownTicks));
            Assert.Equal(new[] { 12, 0, 12, 12 }, new[] { sable.Q!, sable.W!, sable.E!, sable.R! }.Select(a => a.ControlTick));
            Assert.Equal(new[] { 1, 1, 1, 3 }, new[] { sable.Q!, sable.W!, sable.E!, sable.R! }.Select(a => a.FromLevel));
            Assert.Equal((AmountId.SableQ, AmountId.SableR, AmountId.SableShield), (sable.Q!.Area!.Value.Amount, sable.R!.Area!.Value.Amount, sable.W!.Guard!.Value.Shield!.Value.AmountId));

            // A practice match only has the ultimate earlier.
            Assert.Equal(1, SableKit.Practice.R!.FromLevel);
            Assert.Equal((sable.Q.Area, sable.E!.Area, sable.R.Area), (SableKit.Practice.Q!.Area, SableKit.Practice.E!.Area, SableKit.Practice.R.Area));
        }

        [Fact]
        public void Fracture()
        {
            // 0.55 s after the press the strip breaks: 8 m by 1.6 m from her feet, for whoever has his middle in it.
            Assert.Equal(new[] { (Press + 17, 165) }, Lost(At(8_000, 0)));
            Assert.Empty(Lost(At(8_001, 0)));
            Assert.Equal(new[] { (Press + 17, 165) }, Lost(At(4_000, 800)));
            Assert.Empty(Lost(At(4_000, -801)));
            Assert.Empty(Lost(At(-600, 0)));

            // Everyone in it, and it lies there from the press on, whatever she does next.
            var all = Match(At(2_000, 0), At(5_000, 500), At(7_000, -700)).At(Press, Verb.CastQ, 1_000);
            var strip = Assert.Single(all.Until(Press + 1).World.GroundAreas);
            Assert.Equal((At(0, 0), Direction.From(At(1, 0)), Press, 1), (strip.Place, strip.Aim, strip.StartTick, strip.OwnerId));
            all.At(Press + 1, Verb.Move, -5_000).Until(Press + 40);
            Assert.All(all.World.Heroes.Skip(3), h => Assert.Equal(new[] { (Press + 17, 165) }, all.LossesOf(h)));
            Assert.Empty(all.World.GroundAreas);
            Assert.Equal(new[] { Press + 6 }, all.TicksOf(SimEventKind.CastReleased));
            Assert.Equal((0, Press + 180), (all[AbilitySlot.Q].Charges, all[AbilitySlot.Q].NextChargeTick));

            // She stands until 11 and walks on 12, five ticks before it breaks.
            var walker = Match(At(20_000, 0)).At(0, Verb.Move, -9_000).At(Press, Verb.CastQ, 1_000).Until(Press + 12);
            Vec2 stood = walker.Hero.Position;
            Assert.Equal(stood, Match(At(20_000, 0)).At(0, Verb.Move, -9_000).At(Press, Verb.CastQ, 1_000).Until(Press + 1).Hero.Position);
            Assert.NotEqual(stood, walker.Until(Press + 13).Hero.Position);

            // Who walks off it in time is not hurt: what counts is where he is when it breaks.
            var away = Match(At(4_000, 700)).At(Press, Verb.CastQ, 1_000).At(Press + 12, Verb.Move, 4_000, 5_000, seat: 3).Until(60);
            Assert.Empty(away.LossesOf(away.Enemy));

            static (int, int)[] Lost(Vec2 enemy)
            {
                var match = Match(enemy).At(Press, Verb.CastQ, 1_000).Until(60);
                return match.LossesOf(match.Enemy);
            }
        }

        [Fact]
        public void Glyph()
        {
            // 2.5 m around a place at most 7 m away, for 3 s from the end of the windup. The place is where she points.
            Assert.Equal(At(3_000, 4_000), PlaceFor(3_000, 4_000));
            Assert.Equal(At(7_000, 0), PlaceFor(20_000, 0));
            Assert.Equal(At(0, 0), PlaceFor(0, 0));

            var match = Match(At(7_500, 0), At(7_501, 0)).At(Press, Verb.CastE, 5_000);
            Assert.False(match.Until(Press + 6).Enemy.Has(StatusKind.Slow));
            Assert.Equal(3_000, Assert.Single(match.Until(Press + 7).Enemy.Statuses).AmountBp);
            Assert.Equal(3_850, HeroEffects.WalkingSpeed(match.Enemy));
            Assert.False(match.World.Heroes[4].Has(StatusKind.Slow));
            Assert.True(match.Until(Press + 6 + 90).Enemy.Has(StatusKind.Slow));
            Assert.Empty(match.World.GroundAreas);
            Assert.True(match.Until(Press + 6 + 91).Enemy.Has(StatusKind.Slow)); // on its last tick for the step of the next
            Assert.False(match.Until(Press + 6 + 92).Enemy.Has(StatusKind.Slow));

            // Nobody is hurt, her own team walks as always, and it is told once.
            Assert.Empty(match.LossesOf(match.Enemy));
            Assert.Equal(new[] { Press + 6 }, match.TicksOf(SimEventKind.StatusApplied));
            Assert.False(match.Hero.Has(StatusKind.Slow));

            // In and out again: it slows only inside.
            var runner = Match(At(5_000, 6_000)).At(0, Verb.CastE, 5_000).At(1, Verb.Move, 5_000, -8_000, seat: 3);
            bool wasInside = false;
            int slowed = 0;
            while (runner.Enemy.Position.Y > -5_000)
            {
                runner.Until(runner.World.Tick + 1);
                bool isInside = Math.Abs(runner.Enemy.Position.Y) <= 2_500 && runner.World.Tick > 6 && runner.World.Tick <= 6 + 90;
                // The step out of it is still a slow one.
                Assert.Equal(isInside || wasInside, runner.Enemy.Has(StatusKind.Slow));
                wasInside = isInside;
                if (isInside) slowed++;
            }
            Assert.InRange(slowed, 35, 45); // 5 m at 3.85 m/s

            static Vec2 PlaceFor(int x, int y) => Assert.Single(Match().At(Press, Verb.CastE, x, y).Until(Press + 1).World.GroundAreas).Place;
        }

        [Fact]
        public void Eclipse()
        {
            // 4 m around a place at most 9 m away. The warning is 0.9 s, the stun 0.6 s.
            var match = Match(At(13_000, 0), At(13_001, 0), At(9_000, 3_000)).At(Press, Verb.CastR, 30_000).Until(Press + 28);
            Assert.Equal(new[] { (Press + 27, 260) }, match.LossesOf(match.Enemy));
            Assert.Empty(match.LossesOf(match.World.Heroes[4]));
            Assert.Equal(new[] { (Press + 27, 260) }, match.LossesOf(match.World.Heroes[5]));
            Assert.True(match.Until(Press + 27 + 18).Enemy.Has(StatusKind.Stun));
            Assert.False(match.Until(Press + 27 + 19).Enemy.Has(StatusKind.Stun));
            Assert.Equal((0, Press + 1_800), (match[AbilitySlot.R].Charges, match[AbilitySlot.R].NextChargeTick));

            // The middle does not move with him: who starts to walk at once from it is out.
            var away = Match(At(6_000, 0)).At(Press, Verb.CastR, 6_000).At(Press + 1, Verb.Move, 20_000, seat: 3).Until(60);
            Assert.Empty(away.LossesOf(away.Enemy));

            // For the match it comes with level 3.
            var young = new PracticeMatch(SableKit.Hero, Tough, At(6_000, 0)).At(0, Verb.CastR, 6_000).Until(2);
            Assert.Equal(CastRefusalReason.NotReady, Assert.Single(young.Refusals).Reason);
        }

        [Fact]
        public void No_guard_stops_the_ground()
        {
            foreach (var (verb, damage, tick) in new[] { (Verb.CastQ, 165, 17), (Verb.CastR, 260, 27) })
            {
                var match = Match(At(4_000, 0)).At(Press, verb, 4_000).At(Press + tick - 5, Verb.CastW, -1_000, seat: 3).Until(60);
                Assert.Empty(match.TicksOf(SimEventKind.Blocked));
                Assert.Equal(new[] { (Press + tick, damage) }, match.LossesOf(match.Enemy));
            }

            // Braum's shield takes half of it, when it looks at Sable: she stands in the west, wherever the middle of her circle is.
            int Taken(int look)
            {
                var braum = new PracticeMatch(SableKit.Practice, BraumKit.Practice, At(4_000, 0)).At(Press, Verb.CastR, 6_000);
                if (look != 0) braum.At(Press + 5, Verb.CastW, look, seat: 3);
                braum.Until(60);
                return Assert.Single(braum.LossesOf(braum.Enemy)).Amount;
            }
            int whole = Taken(0);
            Assert.InRange(whole, 150, 259); // less his magic resist
            Assert.Equal(whole, Taken(1_000));
            Assert.InRange(Taken(-1_000), whole / 2 - 1, whole / 2 + 1);
        }

        [Fact]
        public void What_ends_it_early()
        {
            // A stun in the windup takes it away and gives nothing back. One after it comes too late, and her death never does.
            foreach (var (verb, damage) in new[] { (Verb.CastQ, 165), (Verb.CastR, 260) })
            {
                Assert.Empty(Lost(verb, m => m.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 40) }, Press + 5, out var stunned));
                Assert.Empty(stunned.World.GroundAreas);
                Assert.Single(stunned.TicksOf(SimEventKind.CastCancelled));
                Assert.Equal(0, stunned[AbilitySlots.Of(verb)!.Value].Charges);
                Assert.Equal(damage, Assert.Single(Lost(verb, m => m.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 40) }, Press + 7, out _)).Amount);
                Assert.Empty(Lost(verb, m => m.Hero.Hp = 0, Press + 10, out _));
            }
            // Stunned on the last tick before it would begin, a Glyph never does. It is gone from the ground at once.
            var stopped = Match(At(5_000, 0)).At(Press, Verb.CastE, 5_000).Until(Press + 6);
            stopped.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 40) };
            Assert.Empty(stopped.Until(Press + 7).World.GroundAreas);
            Assert.Empty(stopped.Enemy.Statuses);

            var glyph = Match(At(5_000, 0)).At(Press, Verb.CastE, 5_000).Until(Press + 30);
            glyph.Hero.Hp = 0;
            Assert.Empty(glyph.Until(Press + 31).World.GroundAreas);
            Assert.False(glyph.Until(Press + 33).Enemy.Has(StatusKind.Slow));

            static (int Tick, int Amount)[] Lost(Verb verb, Action<PracticeMatch> change, int tick, out PracticeMatch match)
            {
                match = Match(At(5_000, 0)).At(Press, verb, 5_000).Until(tick);
                change(match);
                match.Until(60);
                return match.LossesOf(match.Enemy);
            }
        }

        [Fact]
        public void The_damage_is_that_of_the_moment_she_lets_go()
        {
            foreach (var (buffed, damage) in new[] { (Press + 6, 165 * 14 / 10), (Press + 7, 165) })
            {
                var match = Match(At(5_000, 0)).At(Press, Verb.CastQ, 1_000).Until(buffed);
                match.Hero.DamageBuff = new DamageBuff(4_000, 200);
                match.Until(60);
                Assert.Equal(damage, Assert.Single(match.LossesOf(match.Enemy)).Amount);
            }
        }

        [Fact]
        public void Ward()
        {
            // The blow lands on 6. A window of 6 ticks, and the shield of a block for 2 s.
            foreach (var (press, isBlocked) in new[] { (0, false), (1, true), (6, true), (7, false) })
            {
                var match = Match(At(1_500, 0)).At(0, Verb.AttackTarget, target: 1, seat: 3).At(press, Verb.CastW, 1_000).Until(8);
                Assert.Equal(isBlocked, match.LossesOf(match.Hero).Length == 0);
                Assert.Equal(isBlocked ? new[] { 90 } : Array.Empty<int>(), match.Hero.Shields.Select(s => s.Amount));
                if (!isBlocked) continue;
                Assert.Equal(66, match.Hero.Shields[0].EndTick);
                var gained = Assert.Single(match.Events, e => e.Kind == SimEventKind.ShieldGained);
                Assert.Equal((1, 1, 90), (gained.SourceId, gained.TargetId, gained.Amount));
            }

            // From behind it stops nothing.
            var turned = Match(At(1_500, 0)).At(0, Verb.AttackTarget, target: 1, seat: 3).At(3, Verb.CastW, -1_000).Until(8);
            Assert.Empty(turned.Hero.Shields);
            Assert.Equal((0, 3 + 360), (turned[AbilitySlot.W].Charges, turned[AbilitySlot.W].NextChargeTick));

            // What it holds goes first: his blow does 85 against her armor.
            var hit = Match(At(1_500, 0), At(0, 1_500)).At(0, Verb.AttackTarget, target: 1, seat: 3).At(1, Verb.CastW, 1_000).At(10, Verb.AttackTarget, target: 1, seat: 4).Until(20);
            Assert.Equal(new[] { 5 }, hit.Hero.Shields.Select(s => s.Amount));
            Assert.Equal(85, Assert.Single(hit.Events, e => e.Kind == SimEventKind.ShieldDamaged).Amount);
            Assert.Equal(hit.Hero.MaxHp, hit.Hero.Hp);
        }

        [Fact]
        public void Her_ability_power_makes_them_stronger()
        {
            var match = Match(At(5_000, 0));
            match.Hero.RaiseTo(10);
            var sheet = match.Hero.Sheet!;
            Assert.Equal(sheet.AmountOf(StatTable.Sable.Ability(AmountId.SableShield)), match.Hero.AmountOf(AmountId.SableShield, 90));
            int shield = match.Hero.AmountOf(AmountId.SableShield, 90);
            Assert.True(shield > 90);
            var ward = Match(At(1_500, 0));
            ward.Hero.RaiseTo(10);
            ward.At(0, Verb.AttackTarget, target: 1, seat: 3).At(1, Verb.CastW, 1_000).Until(8);
            Assert.Equal(shield, Assert.Single(ward.Hero.Shields).Amount);
            match.At(0, Verb.CastQ, 1_000).Until(30);
            Assert.Equal(match.Hero.DamageOf(AmountId.SableQ, 165).Damage, Assert.Single(match.LossesOf(match.Enemy)).Amount);
            Assert.Equal(HitKind.Magic, match.Hero.DamageOf(AmountId.SableQ, 165).Kind);

            // Magic resist, not armor.
            var kite = new PracticeMatch(SableKit.Practice, KiteKit.Practice, At(5_000, 0)).At(0, Verb.CastQ, 1_000).Until(30);
            int resist = kite.Enemy.ResistTo(HitKind.Magic);
            Assert.NotEqual(resist, kite.Enemy.ResistTo(HitKind.Physical));
            Assert.Equal(StatFormulas.Damage(165, DamageFormula.FullBp, DamageFormula.FullBp, resist), Assert.Single(kite.LossesOf(kite.Enemy)).Amount);
        }

        [Fact]
        public void Minions_and_camps_feel_it_and_gates_do_not()
        {
            var battle = new UnitBattle(hero: SableKit.Practice).Place(0, 0, 0).Place(3, 30_000, 0);
            int friend = battle.Minion(Team.Blue, 1_500, 0), near = battle.Minion(Team.Red, 3_000, 0), far = battle.Minion(Team.Red, 6_000, 0);
            battle.Send(0, Verb.CastQ, x: 1_000).Until(30);
            Assert.Equal(new[] { (near, 165), (far, 165) }, battle.Hits.Where(h => h.Amount == 165).Select(h => (h.Target, h.Amount)));
            Assert.Equal(360, battle.HpOf(friend));

            foreach (var verb in new[] { Verb.CastQ, Verb.CastR })
            {
                var siege = new UnitBattle(hero: SableKit.Practice);
                Assert.True(siege.World.TryFind(TestField.RedUpperGate, out var gate));
                siege.Place(0, gate.Place.X - 4_500, gate.Place.Y).Place(3, gate.Place.X + 2_500, gate.Place.Y).Place(4, 0, -30_000);
                siege.Send(0, verb, x: 6_000).Until(60);
                Assert.Equal(4, Assert.Single(siege.Hits, h => h.Target < 10 && h.Target > 3).Target);
                Assert.Equal(gate.Hp, siege.HpOf(TestField.RedUpperGate));
            }

            var camps = new CampMatch(SableKit.Hero);
            Vec2 home = camps.Of(CampMatch.Fang).State.Home;
            camps.Place(1, home.X - 4_000, home.Y).Until(301).Order(1, Verb.CastQ, x: 1_000).Until(330);
            Assert.Equal((CampMatch.Fang, 165), camps.Events.Where(e => e.Kind == SimEventKind.Damage && e.SourceId == 2).Select(e => (e.TargetId, e.Amount)).Single());
        }

        [Fact]
        public void On_the_edge_of_the_map_it_comes_nearer()
        {
            var match = Match();
            match.Hero.Position = At(0, 38_000);
            var area = Assert.Single(match.At(0, Verb.CastR, 0, 9_000).Until(1).World.GroundAreas);
            Assert.True(Crossroads.Contains(area.Place));
            Assert.True(area.Place.Y > 38_000);
        }

        [Fact]
        public void Basics()
        {
            // 18 m/s: 600 mm a tick. It leaves on 7 and has 5 m to the side of the target.
            var match = Match(At(5_500, 0)).At(0, Verb.AttackTarget, target: 4).Until(40);
            Assert.Equal(new[] { 0, 31 }, match.TicksOf(SimEventKind.AttackStarted));
            Assert.Equal(new[] { (7 + 8, 68) }, match.LossesOf(match.Enemy));
        }

        [Fact]
        public void Random_play_replays()
        {
            const int ticks = 10_000;
            var simulation = LongMatch();
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current);
            var events = new List<SimEvent>();
            var original = new List<ulong>();
            int slowed = 0;
            foreach (var arrived in CommandScript.RandomWithCasts(12, ticks, AllSeats))
            {
                events.AddRange(recorder.Step(arrived).Events);
                original.Add(TestWorlds.Checksum(simulation.World));
                slowed += simulation.World.Heroes.Count(h => h.Has(StatusKind.Slow));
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

            // It was worth playing: both used and hit with everything. With other rules another seed may be needed.
            foreach (int sable in new[] { 1, 4 })
            {
                foreach (var slot in Enum.GetValues<AbilitySlot>())
                    Assert.Contains(events, e => e.Kind == SimEventKind.CastStarted && e.SourceId == sable && e.Amount == (int)slot);
                foreach (int damage in new[] { 68, 165, 260 })
                    Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.SourceId == sable && e.Amount == damage);
                Assert.Contains(events, e => e.Kind == SimEventKind.ShieldGained && e.SourceId == sable && e.Amount == 90);
            }
            Assert.True(slowed > 0);
            Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.Tick > ticks - 300);

            // The same on every computer. It changes only together with RulesVersion.
            Assert.Equal("ef4f3b0f03605b76", original[^1].ToString("x16"));
        }

        [Fact]
        public void Random_play_stays_mirrored()
        {
            int slowed = 0, broken = 0;
            for (ulong seed = 1; seed <= 12; seed++)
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
                    AssertSameGround(match.World, mirror.World);
                    Assert.Equal(SimulationTests.Outcomes(a, id => id), SimulationTests.Outcomes(b, CommandScript.MirroredId));
                    slowed += match.World.Heroes.Count(h => h.Has(StatusKind.Slow));
                    broken += a.Events.Count(e => e.Kind == SimEventKind.Damage && e.Amount == 165);
                }
            }
            Assert.True(slowed > 0 && broken > 0, $"Slow on {slowed} ticks, {broken} strips that hit.");

            static void AssertSameGround(WorldState world, WorldState mirror)
            {
                static IEnumerable<(Vec2, int, int)> Of(WorldState w, bool isTurned) =>
                    w.GroundAreas.Select(a => (isTurned ? new Vec2(-a.Place.X, a.Place.Y) : a.Place, a.StartTick, a.Def.RadiusMm)).OrderBy(a => (a.StartTick, a.Item1.X, a.Item1.Y));
                Assert.Equal(Of(world, false), Of(mirror, true));
            }
        }

        /// <summary>One of each on each side, and Jinwoo is the one who dies: nobody comes back here.</summary>
        private static Simulation LongMatch()
        {
            var team = new[] { With(SableKit.Practice, 200_000), With(BraumKit.Practice, 200_000), With(JinwooKit.Practice, 8_000) };
            return new Simulation(2026, team.Concat(team).ToArray());

            static HeroDef With(HeroDef h, int maxHp) => new HeroDef(maxHp, h.SpeedMmPerSec, h.RadiusMm, h.Basic, h.Q, h.W, h.E, h.R);
        }
    }
}
