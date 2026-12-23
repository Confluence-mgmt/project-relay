using Relay.Sim;
using Relay.Sim.Tests.Camps;
using Relay.Sim.Tests.Combat;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.Projectiles;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Heroes.Kite
{
    /// <summary>Kite as a player has the hero. All numbers here come from SPEC sections 08, 11, 14, 37 and 38.</summary>
    public class KiteTests
    {
        private static readonly int[] AllSeats = { 0, 1, 2, 3, 4, 5 };

        /// <summary>Lasts through everything here. Its basics do 100 and need 6 ticks, and it can guard like Jinwoo.</summary>
        private static readonly HeroDef Tough = new HeroDef(100_000, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0), w: JinwooKit.Hero.W);

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        /// <summary>Kite at zero, with Rail from the start.</summary>
        private static PracticeMatch Match(params Vec2[] enemies) => new PracticeMatch(KiteKit.Practice, Tough, enemies);

        [Fact]
        public void Numbers_of_sections_11_and_14()
        {
            HeroDef kite = KiteKit.Hero;
            Assert.Equal((830, 5_400, 500), (kite.MaxHp, kite.SpeedMmPerSec, kite.RadiusMm));
            // 0.85 s and 0.20 s, rounded up to ticks.
            Assert.Equal((76, 7_000, 26, 6, 22_000), (kite.Basic.Damage, kite.Basic.RangeMm, kite.Basic.PeriodTicks, kite.Basic.WindupTicks, kite.Basic.ProjectileSpeedMmPerSec));
            Assert.Equal(new[] { 180, 330, 300, 1_500 }, new[] { kite.Q!, kite.W!, kite.E!, kite.R! }.Select(a => a.CooldownTicks));
            Assert.Equal(new[] { 1, 1, 1, 3 }, new[] { kite.Q!, kite.W!, kite.E!, kite.R! }.Select(a => a.FromLevel));

            // A practice match only has the ultimate earlier.
            HeroDef practice = KiteKit.Practice;
            Assert.Equal(1, practice.R!.FromLevel);
            Assert.Equal((kite.Basic.Damage, kite.Q!.Shot, kite.R!.Shot), (practice.Basic.Damage, practice.Q!.Shot, practice.R.Shot));
        }

        [Fact]
        public void Thread()
        {
            // It leaves on 6, flies 2/3 m a tick, and touches 1 m before the middle of a hero. Only its side touches the third one.
            var match = Match(At(3_000, 0), At(6_000, 0), At(9_000, 900));
            match.At(0, Verb.CastQ, 1_000).Until(30);
            Assert.Equal(new[] { 6 }, match.TicksOf(SimEventKind.CastReleased));
            Assert.Equal(new[] { (8, 145) }, match.LossesOf(match.World.Heroes[3]));
            Assert.Equal(new[] { (13, 95) }, match.LossesOf(match.World.Heroes[4]));
            Assert.Equal(new[] { (18, 95) }, match.LossesOf(match.World.Heroes[5]));

            // Its middle flies 10 m. With a wall in the way it ends there.
            Assert.Equal(new[] { (20, 145) }, First(Match(At(11_000, 0))));
            Assert.Empty(First(Match(At(11_001, 0))));
            foreach (var (wall, hits) in new[] { (4_000, 1), (60_000, 2) })
            {
                var range = new ShootingRange(new Walls(wall));
                range.Place(3, 3_000, 0);
                range.Place(4, 6_000, 0);
                range.Fire(0, default, At(1, 0), KiteKit.Hero.Q!.Shot!.Value);
                range.Finish();
                Assert.Equal(new[] { 145, 95 }.Take(hits), range.Hits.Select(h => h.Hit.BaseDamage));
            }

            // Two next to each other are touched at the same moment. Only one of them is the first.
            var pair = Match(At(5_000, 400), At(5_000, -400), At(30_000, 0)).At(0, Verb.CastQ, 1_000).Until(30);
            Assert.Equal(145 + 95, pair.World.Heroes.Skip(3).Sum(h => 100_000 - h.Hp));

            // Whoever guards is safe, the others are not. He still was the first.
            foreach (int guard in new[] { 3, 4 })
            {
                var blocked = Match(At(3_000, 0), At(6_000, 0), At(9_000, 0)).At(0, Verb.CastQ, 1_000)
                    .At(guard == 3 ? 5 : 10, Verb.CastW, -1_000, seat: guard).Until(30);
                Assert.Equal(guard == 3 ? 145 : 95, Assert.Single(blocked.Events, e => e.Kind == SimEventKind.Blocked).Amount);
                Assert.Equal(new[] { 145, 95, 95 }.Select((d, i) => i == guard - 3 ? 0 : d), blocked.World.Heroes.Skip(3).Select(h => 100_000 - h.Hp));
            }

            // Standard recovery: Kite stands until 11 and acts again on 12. The cooldown counts from the press.
            var busy = Match(At(3_000, 0)).At(0, Verb.AttackTarget, target: 4).At(0, Verb.CastQ, 1_000).Until(18);
            Assert.Equal(new[] { 12 }, busy.TicksOf(SimEventKind.AttackStarted));
            Assert.Equal((0, 180), (busy[AbilitySlot.Q].Charges, busy[AbilitySlot.Q].NextChargeTick));

            static (int, int)[] First(PracticeMatch match) => match.At(0, Verb.CastQ, 1_000).Until(30).LossesOf(match.Enemy);
        }

        [Fact]
        public void Thread_goes_through_minions_and_camps()
        {
            var battle = new UnitBattle(hero: KiteKit.Practice).Place(0, 0, 0).Place(3, 9_000, 0);
            int friend = battle.Minion(Team.Blue, 1_500, 0), first = battle.Minion(Team.Red, 3_000, 0), second = battle.Minion(Team.Red, 6_000, 0);
            battle.Send(0, Verb.CastQ, x: 1_000).Until(30);
            Assert.Equal(new[] { (first, 145), (second, 95), (4, 81) }, battle.Hits.Select(h => (h.Target, h.Amount)));
            Assert.Equal(360, battle.HpOf(friend));

            // One that it kills is a target like any other.
            battle = new UnitBattle(hero: KiteKit.Practice).Place(0, 0, 0).Place(3, 9_000, 0);
            int weak = battle.Minion(Team.Red, 3_000, 0);
            battle.Until(1);
            battle.World.Minions[0].State = battle.World.Minions[0].State.Hit(0, 300).Next;
            battle.Send(0, Verb.CastQ, x: 1_000).Until(31);
            Assert.Equal(new[] { (weak, 60), (4, 81) }, battle.Hits.Select(h => (h.Target, h.Amount)));

            var camps = NextToFang(4_000);
            camps.Order(1, Verb.CastQ, x: 1_000).Until(330);
            Assert.Equal((CampMatch.Fang, 145), camps.Events.Where(e => e.Kind == SimEventKind.Damage).Select(e => (e.TargetId, e.Amount)).Single());
        }

        [Fact]
        public void A_shot_never_hits_a_gate_or_core()
        {
            // Right through both, and the hero behind is the first target. On open ground, so nothing but the rule is in the way.
            foreach (int id in new[] { TestField.RedUpperGate, TestField.RedCore })
                foreach (var verb in new[] { Verb.CastQ, Verb.CastR })
                {
                    var battle = new UnitBattle(hero: KiteKit.Practice);
                    Assert.True(battle.World.TryFind(id, out var structure));
                    battle.Place(0, structure.Place.X - 4_500, structure.Place.Y).Place(3, structure.Place.X + 4_500, structure.Place.Y).Place(4, 0, -30_000);
                    battle.Send(0, verb, x: 1_000).Until(60);
                    Assert.Equal(new[] { (4, verb == Verb.CastQ ? 123 : 263) }, battle.Hits.Select(h => (h.Target, h.Amount)));
                    Assert.Equal(structure.Hp, battle.HpOf(id));
                }
        }

        [Fact]
        public void The_share_against_camps_counts_for_shots()
        {
            HeroDef k = KiteKit.Hero;
            var half = new HeroDef(k.MaxHp, k.SpeedMmPerSec, k.RadiusMm, k.Basic,
                q: new AbilityDef(180, 12, shot: new ShotDef(6, 145, 1_000, 10_000, 20_000, pierces: true, 0, laterDamage: 95, hitsMinionsAndCamps: true, campBp: 5_000)));
            var camps = NextToFang(4_000, half);
            camps.Order(1, Verb.CastQ, x: 1_000).Until(330);
            Assert.Equal((CampMatch.Fang, 73), camps.Events.Where(e => e.Kind == SimEventKind.Damage && e.SourceId == 2).Select(e => (e.TargetId, e.Amount)).Single());
            // Nobody else has that share.
            var hero = new PracticeMatch(half, Tough, At(4_000, 0)).At(0, Verb.CastQ, 1_000).Until(30);
            Assert.Equal(145, Assert.Single(hero.LossesOf(hero.Enemy)).Amount);
        }

        [Fact]
        public void A_walking_minion_or_camp_is_met_on_its_way()
        {
            // On the tick 4 after the release the arrow flies from 2,667 to 3,333 mm. Its edge would then be 50 mm short of the target. If that one
            // steps 100 mm nearer on this tick it is hit on it, otherwise one tick later.
            foreach (bool isCamp in new[] { false, true })
                foreach (var (step, isHitOn, isBeside) in new[] { (At(0, 0), 5, false), (At(-100, 0), 4, false), (At(100, 0), 5, false), (At(0, 100), 4, true) })
                {
                    var battle = new UnitBattle(hero: KiteKit.Practice);
                    int id = isCamp ? CampMatch.Fang : battle.Minion(Team.Red, 0, 0);
                    battle.Until(301);
                    if (isCamp) battle.World.Camps[0].Place += At(500, 0); // so that he shoots from inside its ring
                    Assert.True(battle.World.TryFind(id, out var unit));
                    int touch = 500 + unit.RadiusMm;
                    if (!isBeside) battle.Place(0, unit.Place.X - (3_333 + touch + 50), unit.Place.Y);
                    // 200 mm ahead of the arrow and 2 mm clear of its edge, on its way out of the line: for a minion that is 828 mm beside it. The arrow
                    // touches it early in the tick, and where it ends the arrow would have missed.
                    else battle.Place(0, unit.Place.X - (2_667 + 200), unit.Place.Y - ((int)Math.Sqrt(touch * touch - 200 * 200) + 2));
                    const int release = 301 + 6;
                    battle.Units.At(release + 4, _ => Move(step));
                    battle.Send(0, Verb.CastQ, x: 1_000).Until(330);
                    Assert.Equal(new[] { (id, release + isHitOn) }, battle.Hits.Where(h => h.Kind == SimEventKind.Damage).Select(h => (h.Target, h.Tick)));

                    void Move(Vec2 by)
                    {
                        if (isCamp) battle.World.Camps[0].Place += by;
                        else battle.World.Minions[0].Place += by;
                    }
                }
        }

        [Fact]
        public void Turn_during_a_basic_keeps_the_longer_reach() // ruling R75
        {
            // 8 m away after the vault. The attack starts on 13, Turn ends it on 16, and the next one after the spin has the same reach. The arrow uses it up.
            var match = Match(At(11_800, 0)).At(0, Verb.CastE, 1_000).At(0, Verb.AttackTarget, target: 4).At(16, Verb.CastW, 1_000).Until(32);
            Assert.Equal(new[] { 16 }, match.TicksOf(SimEventKind.AttackCancelled));
            Assert.NotNull(match.Hero.NextBasic);
            Assert.Equal(new[] { 13, 31 }, match.TicksOf(SimEventKind.AttackStarted));
            Assert.Equal(At(3_800, 0), match.Until(38).Hero.Position);
            Assert.Null(match.Hero.NextBasic);
            Assert.Single(match.World.FollowingShots);
        }

        [Fact]
        public void Turn()
        {
            // The enemy strikes on 6. On the 29 ticks from 7 to 35 Kite is 25% faster: 225 mm instead of 180.
            var match = Match(At(1_500, 0)).At(0, Verb.AttackTarget, target: 1, seat: 3).At(3, Verb.CastW, 1_000).Until(7);
            Assert.Equal((830, null, new SpeedBuff(2_500, 36)), (match.Hero.Hp, match.Hero.Guard, match.Hero.SpeedBuff!.Value));
            Assert.Null(match.Hero.DamageBuff);
            Assert.Equal((6, 100), match.Events.Where(e => e.Kind == SimEventKind.Blocked).Select(e => (e.Tick, e.Amount)).Single());

            match.At(7, Verb.Stop, seat: 3).At(7, Verb.Move, 0, -30_000).Until(36);
            Assert.Equal(At(0, -29 * 225), match.Hero.Position);
            Assert.Equal(At(0, -29 * 225 - 180), match.Until(37).Hero.Position);
            Assert.Null(match.Hero.SpeedBuff);
            Assert.Equal((0, 333), (match[AbilitySlot.W].Charges, match[AbilitySlot.W].NextChargeTick));

            // One hit only: the second lands, on the same tick and later in the same spin. Kite is fast all the same.
            foreach (int later in new[] { 0, 8 })
            {
                var two = Match(At(1_500, 0), At(1_300, 1_200)).At(0, Verb.AttackTarget, target: 1, seat: 3).At(later, Verb.AttackTarget, target: 1, seat: 4)
                    .At(3 + later, Verb.CastW, 1_000);
                if (later > 0) two = Match(At(1_500, 0), At(1_300, 1_200)).At(0, Verb.AttackTarget, target: 1, seat: 3).At(3, Verb.CastW, 1_000).At(later, Verb.AttackTarget, target: 1, seat: 4);
                two.Until(17);
                Assert.Equal(new[] { (6 + later, 85) }, two.LossesOf(two.Hero)); // 100 against 18 armor
                Assert.NotNull(two.Hero.SpeedBuff);
            }

            // It needs no timing: every hit in the 15 ticks slides off, from any side, and the one before or after them does not.
            foreach (int press in new[] { -9, -8, 0, 6, 7 })
                foreach (int side in new[] { 1_000, -1_000 })
                {
                    var one = new PracticeMatch(KiteKit.Practice, Tough, At(1_500, 0));
                    int hitOn = 6 + Math.Max(0, -press), pressOn = Math.Max(0, press);
                    if (pressOn < hitOn - 6) one.At(pressOn, Verb.CastW, side).At(hitOn - 6, Verb.AttackTarget, target: 1, seat: 3);
                    else one.At(hitOn - 6, Verb.AttackTarget, target: 1, seat: 3).At(pressOn, Verb.CastW, side);
                    one.Until(hitOn + 2);
                    bool isIn = hitOn >= pressOn && hitOn < pressOn + 15;
                    Assert.Equal((press, isIn ? 830 : 745, isIn), (press, one.Hero.Hp, one.Hero.SpeedBuff.HasValue));
                }

            // Without a hit there is no speed.
            Assert.Null(Match().At(0, Verb.CastW, 1_000).Until(20).Hero.SpeedBuff);

            // It cancels Kite's own basic, and she shoots and vaults again on the tick after the spin.
            var cancels = Match(At(5_000, 0)).At(0, Verb.AttackTarget, target: 4).At(4, Verb.CastW, 1_000).At(5, Verb.AttackTarget, target: 4).Until(20);
            Assert.Equal(new[] { 4 }, cancels.TicksOf(SimEventKind.AttackCancelled));
            Assert.Equal(new[] { 0, 19 }, cancels.TicksOf(SimEventKind.AttackStarted));
            Assert.Equal(new[] { 0, 15 }, Match(At(5_000, 0)).At(0, Verb.CastW, 1_000).At(3, Verb.CastE, -1_000).Until(20).TicksOf(SimEventKind.CastStarted));
        }

        /// <summary>A minion's blow uses it up too, but brings no speed (ruling R74). What cannot be blocked comes through and leaves it as it is.</summary>
        [Fact]
        public void Turn_against_others_than_heroes()
        {
            var battle = new UnitBattle(hero: KiteKit.Practice).Place(0, 0, 0);
            int minion = battle.Minion(Team.Red, 1_000, 0);
            foreach (var (tick, source, canBeBlocked) in new[] { (2, 4, false), (4, minion, true), (6, minion, true) })
                battle.Units.At(tick, t => t.Hits.Add(new PendingHit(90 + tick, source, 1, 20, canBeBlocked: canBeBlocked, toSource: At(-1_000, 0))));
            battle.Send(0, Verb.CastW, x: 1_000).Until(10);
            Assert.Equal(new[] { (SimEventKind.Damage, 2), (SimEventKind.Blocked, 4), (SimEventKind.Damage, 6) }, battle.Hits.Select(h => (h.Kind, h.Tick)));
            Assert.Null(battle.World.Heroes[0].SpeedBuff);
        }

        /// <summary>She walks north and points west: she looks west from the tick of the press to the last one of the spin, at her full speed, and then north again (ruling R109).</summary>
        [Fact]
        public void Turn_follows_the_cursor()
        {
            var match = Match(At(60_000, 0)).At(0, Verb.Move, 0, 30_000).Until(5);
            Direction west = Direction.From(At(-1, 0)), north = Direction.From(At(0, 1));
            Assert.Equal(north, match.Hero.Facing);
            match.At(5, Verb.CastW, -7_000);
            for (int tick = 5; tick < 20; tick++)
            {
                match.Until(tick + 1);
                Assert.Equal((tick, west, At(0, 180 * (tick + 1))), (tick, match.Hero.Facing, match.Hero.Position));
                Assert.Equal(west, match.Hero.Cast!.Value.Aim);
                Assert.Equal(tick < 19, match.Hero.Guard.HasValue && match.World.Tick < match.Hero.Guard.Value.EndTick);
            }
            Assert.Equal((north, null), (match.Until(21).Hero.Facing, match.Hero.Cast));

            // Another click in the middle turns her steps and not her.
            match = Match(At(60_000, 0)).At(0, Verb.CastW, 0, 1_000).At(4, Verb.Move, 9_000).Until(10);
            Assert.Equal((north, At(6 * 180, 0)), (match.Hero.Facing, match.Hero.Position));
        }

        [Fact]
        public void Vault()
        {
            // 3.8 m on the ticks 0 to 7, also when the cursor is nearer, then the standard recovery.
            var match = Match(At(11_800, 0));
            match.At(0, Verb.CastE, 500).At(0, Verb.AttackTarget, target: 4).Until(8);
            Assert.Equal(At(3_800, 0), match.Hero.Position);

            // Exactly 8 m away. The attack starts at once, and the next one only at 7 m.
            Assert.Empty(match.Until(13).TicksOf(SimEventKind.AttackStarted));
            match.Until(20);
            Assert.Equal(new[] { 13 }, match.TicksOf(SimEventKind.AttackStarted));
            Assert.Null(match.Hero.NextBasic);
            match.Until(60);
            Assert.Equal(76, match.LossesOf(match.Enemy)[0].Amount);
            Assert.InRange(match.Hero.Position.X, 4_800, 4_980);
            Assert.Equal((0, 300), (match[AbilitySlot.E].Charges, match[AbilitySlot.E].NextChargeTick));

            // One millimetre more is out of reach. Kite walks first.
            var far = Match(At(11_801, 0)).At(0, Verb.CastE, 500).At(0, Verb.AttackTarget, target: 4);
            Assert.Equal(new[] { 14 }, far.Until(20).TicksOf(SimEventKind.AttackStarted));

            // Within 2 s after the landing. An attack that began in time still goes off.
            foreach (var (press, starts) in new[] { (67, true), (68, false) })
            {
                var late = Match(At(11_800, 0)).At(0, Verb.CastE, 1_000).At(press, Verb.AttackTarget, target: 4).Until(press + 1);
                Assert.Equal(starts ? new[] { press } : Array.Empty<int>(), late.TicksOf(SimEventKind.AttackStarted));
                Assert.Equal(starts ? 1 : 0, late.Until(press + 7).World.FollowingShots.Length);
            }

            // Only a release uses it up.
            var twice = Match(At(11_800, 0)).At(0, Verb.CastE, 1_000).At(13, Verb.AttackTarget, target: 4).At(16, Verb.Stop).At(30, Verb.AttackTarget, target: 4).Until(31);
            Assert.Equal(new[] { 13, 30 }, twice.TicksOf(SimEventKind.AttackStarted));

            // Away from the enemy as well as toward him.
            Assert.Equal(At(-3_800, 0), Match(At(4_000, 0)).At(0, Verb.CastE, -9_000).Until(8).Hero.Position);
        }

        [Fact]
        public void Rail()
        {
            // Kite stands and aims for 24 ticks. Then 2/3 m a tick, and only the first one is hit.
            var match = Match(At(10_000, 0), At(12_000, 0)).At(0, Verb.CastR, 1_000).At(1, Verb.Move, 0, 9_000).Until(30);
            Assert.Equal(new[] { 24 }, match.TicksOf(SimEventKind.CastReleased));
            Assert.Equal(At(0, 0), match.Hero.Position);
            Assert.Equal(At(0, 180), match.Until(31).Hero.Position);
            match.Until(60);
            Assert.Equal(new[] { (37, 310) }, match.LossesOf(match.Enemy));
            Assert.Empty(match.LossesOf(match.World.Heroes[4]));
            Assert.Equal((0, 1_500), (match[AbilitySlot.R].Charges, match[AbilitySlot.R].NextChargeTick));

            // Its middle flies 14 m, and it is half a metre wide to either side.
            foreach (var (place, isHit) in new[] { (At(15_000, 0), true), (At(15_001, 0), false), (At(8_000, 1_000), true), (At(8_000, 1_001), false) })
                Assert.Equal(isHit ? 1 : 0, Match(place).At(0, Verb.CastR, 1_000).Until(60).TicksOf(SimEventKind.Damage).Length);

            // A minion or a camp in the way takes it.
            var battle = new UnitBattle(hero: KiteKit.Practice).Place(0, 0, 0).Place(3, 9_000, 0);
            battle.Minion(Team.Blue, 2_000, 0);
            int minion = battle.Minion(Team.Red, 4_000, 0);
            battle.Send(0, Verb.CastR, x: 1_000).Until(60);
            Assert.Equal(new[] { (minion, 310) }, battle.Hits.Select(h => (h.Target, h.Amount)));
            var camps = NextToFang(4_000, KiteKit.Practice);
            camps.Order(1, Verb.CastR, x: 1_000).Until(360);
            Assert.Equal((CampMatch.Fang, 310), camps.Events.Where(e => e.Kind == SimEventKind.Damage && e.SourceId == 2).Select(e => (e.TargetId, e.Amount)).Single());

            // A guard blocks it, and a stun before the shot ends it.
            var blocked = Match(At(8_000, 0)).At(0, Verb.CastR, 1_000).At(32, Verb.CastW, -1_000, seat: 3).Until(60);
            Assert.Equal((34, 310), blocked.Events.Where(e => e.Kind == SimEventKind.Blocked).Select(e => (e.Tick, e.Amount)).Single());
            Assert.Empty(blocked.LossesOf(blocked.Enemy));
            var stunned = Match(At(8_000, 0)).At(0, Verb.CastR, 1_000).Until(23);
            stunned.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 40) };
            Assert.Empty(stunned.Until(60).LossesOf(stunned.Enemy));
            Assert.Equal(new[] { 23 }, stunned.TicksOf(SimEventKind.CastCancelled));
        }

        /// <summary>One of each on each side. Nobody comes back from death here, so two of the three have the HP to last to the end.</summary>
        private static Simulation LongMatch()
        {
            var team = new[] { With(KiteKit.Practice, 200_000), With(BraumKit.Practice, 200_000), With(JinwooKit.Practice, 8_000) };
            return new Simulation(2026, team.Concat(team).ToArray());

            static HeroDef With(HeroDef h, int maxHp) => new HeroDef(maxHp, h.SpeedMmPerSec, h.RadiusMm, h.Basic, h.Q, h.W, h.E, h.R);
        }

        [Fact]
        public void Random_play_replays()
        {
            const int ticks = 10_000;
            var simulation = LongMatch();
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current);
            var events = new List<SimEvent>();
            var original = new List<ulong>();
            int fast = 0, afterVault = 0;
            foreach (var arrived in CommandScript.RandomWithCasts(6, ticks, AllSeats))
            {
                var waiting = simulation.World.Heroes.Select(h => h.NextBasic.HasValue).ToArray();
                events.AddRange(recorder.Step(arrived).Events);
                original.Add(TestWorlds.Checksum(simulation.World));
                fast += simulation.World.Heroes.Count(h => h.SpeedBuff.HasValue);
                afterVault += simulation.World.FollowingShots.Count(s => s.StartTick == simulation.World.Tick - 1 && waiting[s.OwnerId - 1]);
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

            // It was worth playing: both Kites used and hit with everything, blocked, and shot after a vault. With other rules another seed may be needed.
            foreach (int kite in new[] { 1, 4 })
            {
                foreach (var slot in Enum.GetValues<AbilitySlot>())
                    Assert.Contains(events, e => e.Kind == SimEventKind.CastStarted && e.SourceId == kite && e.Amount == (int)slot);
                foreach (int damage in new[] { 76, 145, 95, 310 })
                    Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.SourceId == kite && e.Amount == damage);
                Assert.Contains(events, e => e.Kind == SimEventKind.Blocked && e.TargetId == kite);
            }
            Assert.True(fast > 0 && afterVault > 0, $"Fast on {fast} ticks, {afterVault} shots after a vault.");
            Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.Tick > ticks - 300);

            // The same on every computer. It changes only together with RulesVersion.
            Assert.Equal("2983ef2761d496b7", original[^1].ToString("x16"));
        }

        [Fact]
        public void Random_play_stays_mirrored()
        {
            int fast = 0, pierced = 0;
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
                    AssertMirrored(match.World, mirror.World);
                    Assert.Equal(SimulationTests.Outcomes(a, id => id), SimulationTests.Outcomes(b, CommandScript.MirroredId));
                }

                // Red does exactly what blue does, swapped, in one match.
                var blue = CommandScript.RandomWithCasts(seed, ticks, 0, 1, 2);
                var red = CommandScript.Mirrored(blue);
                var even = LongMatch();
                for (int i = 0; i < ticks; i++)
                {
                    var tick = even.Step(blue[i].Concat(red[i]).ToList());
                    fast += even.World.Heroes.Count(h => h.SpeedBuff.HasValue);
                    pierced += tick.Events.Count(e => e.Kind == SimEventKind.Damage && e.Amount == 95);
                    AssertMirrored(even.World, even.World);
                }
            }
            Assert.True(fast > 0 && pierced >= 10, $"Fast on {fast} ticks, {pierced} later targets.");

            static void AssertMirrored(WorldState world, WorldState mirror)
            {
                SimulationTests.AssertMirrored(world, mirror);
                foreach (var hero in world.Heroes)
                {
                    var other = mirror.Heroes[CommandScript.MirroredSeat(hero.Seat)];
                    Assert.Equal((hero.SpeedBuff, hero.NextBasic), (other.SpeedBuff, other.NextBasic));
                }
            }
        }

        /// <summary>On tick 301, when the camps are there. Kite of seat 1 stands this far west of the first one.</summary>
        private static CampMatch NextToFang(int distanceMm, HeroDef? kite = null)
        {
            var match = new CampMatch(kite ?? KiteKit.Hero);
            Vec2 home = match.Of(CampMatch.Fang).State.Home;
            return match.Place(1, home.X - distanceMm, home.Y).Until(301);
        }
    }
}
