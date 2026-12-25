using Relay.Sim;
using Relay.Sim.Tests.Combat;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.Replay;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Heroes.Mira
{
    /// <summary>Mira as a player has the hero. All numbers here come from SPEC sections 11, 15, 37 and 38 and from docs/design/STATS.md.</summary>
    public class MiraTests
    {
        private static readonly int[] AllSeats = { 0, 1, 2, 3, 4, 5 };

        /// <summary>Lasts through everything here, has no armor, and its basics do 100 after 6 ticks.</summary>
        private static readonly HeroDef Tough = new HeroDef(100_000, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0), q: Stun(), w: JinwooKit.Hero.W);

        private static AbilityDef Stun(StatusKind kind = StatusKind.Stun) =>
            new AbilityDef(30, 6, strikes: new StrikeDef(0, 1, 0, 1, 9_000, 180, new HitStatus(kind, 0, 60)));

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        /// <summary>Mira at zero with all four buttons, and two more of them at their spawns.</summary>
        private static PracticeMatch Match(params Vec2[] enemies) => new PracticeMatch(MiraKit.Practice, Tough, enemies);

        private static PracticeMatch Hurt(PracticeMatch match, int seat, int hp, int x, int y)
        {
            match.World.Heroes[seat].Position = At(x, y);
            match.World.Heroes[seat].Hp = hp;
            return match;
        }

        private static (int Tick, int Target, int Amount)[] HealsOf(PracticeMatch match) =>
            match.Events.Where(e => e.Kind == SimEventKind.HealthGained).Select(e => (e.Tick, e.TargetId, e.Amount)).ToArray();

        [Fact]
        public void Numbers_of_sections_11_and_15()
        {
            HeroDef mira = MiraKit.Hero;
            Assert.Equal((900, 5_200, 500), (mira.MaxHp, mira.SpeedMmPerSec, mira.RadiusMm));
            Assert.Equal((72, 5_500, 28, 6, 19_000), (mira.Basic.Damage, mira.Basic.RangeMm, mira.Basic.PeriodTicks, mira.Basic.WindupTicks, mira.Basic.ProjectileSpeedMmPerSec));
            Assert.Equal(new[] { 150, 330, 360, 1_800 }, new[] { mira.Q!, mira.W!, mira.E!, mira.R! }.Select(a => a.CooldownTicks));
            Assert.Equal(new[] { 1, 1, 1, 3 }, new[] { mira.Q!, mira.W!, mira.E!, mira.R! }.Select(a => a.FromLevel));
            Assert.Equal(1, MiraKit.Practice.R!.FromLevel);
            Assert.Equal((mira.Q!.Shot, mira.R!.Resonance), (MiraKit.Practice.Q!.Shot, MiraKit.Practice.R.Resonance));
        }

        [Fact]
        public void Two_places_say_what_she_heals_and_they_agree()
        {
            foreach (var wrong in new[] { 44, 46 })
                Assert.Throws<ArgumentException>(() => HeroDef.With(StatTable.Mira, 500, 19_000,
                    q: new AbilityDef(150, 12, shot: new ShotDef(6, 140, 1_000, 8_000, 20_000, true, 0, amount: AmountId.MiraBolt, heal: wrong, healAmount: AmountId.MiraBoltHeal))));
            // A damage is no heal, whatever its number.
            Assert.Throws<ArgumentException>(() => HeroDef.With(StatTable.Mira, 500, 19_000, w: new AbilityDef(330, 0, guard: new GuardDef(6, 60, heal: 75, healAmount: AmountId.MiraField))));
        }

        [Fact]
        public void Pulse()
        {
            // It leaves on 6 and flies 2/3 m a tick. Everyone in the way takes the same, and the first friend is healed, who does not stop it.
            var match = Hurt(Hurt(Match(At(3_000, 0), At(7_000, 0)), 1, 500, 5_000, 0), 2, 500, 6_000, 300);
            match.World.Heroes[0].Hp = 500;
            match.At(0, Verb.CastQ, 1_000).Until(30);
            Assert.Equal(new[] { (8, 140) }, match.LossesOf(match.World.Heroes[3]));
            Assert.Equal(new[] { (14, 140) }, match.LossesOf(match.World.Heroes[4]));
            Assert.Equal(new[] { (11, 2, 45) }, HealsOf(match));
            Assert.Equal(500, match.Hero.Hp);

            // 8 m, and then it is over.
            foreach (var (x, hits) in new[] { (9_000, 1), (9_001, 0) })
            {
                var far = Match(At(x, 0)).At(0, Verb.CastQ, 1_000).Until(30);
                Assert.Equal(hits, far.LossesOf(far.Enemy).Length);
            }

            // One heal for each bolt, never above full health, and a full friend is met all the same.
            var full = Hurt(Hurt(Match(), 1, 890, 3_000, 0), 2, 500, 6_000, 0).At(0, Verb.CastQ, 1_000).Until(30);
            Assert.Equal(new[] { (8, 2, 10) }, HealsOf(full));
            Assert.Empty(HealsOf(Hurt(Hurt(Match(), 1, 900, 3_000, 0), 2, 500, 6_000, 0).At(0, Verb.CastQ, 1_000).Until(30)));

            // Nobody comes back to life by it.
            var dead = Hurt(Match(), 1, 0, 3_000, 0).At(0, Verb.CastQ, 1_000).Until(30);
            Assert.Equal((0, 0), (HealsOf(dead).Length, dead.World.Heroes[1].Hp));
        }

        [Fact]
        public void Two_friends_at_once_and_a_wall()
        {
            // The same moment: the lower seat, and only he.
            var pair = Hurt(Hurt(Match(), 1, 500, 4_000, 400), 2, 500, 4_000, -400).At(0, Verb.CastQ, 1_000).Until(30);
            Assert.Equal(new[] { (10, 2, 45) }, HealsOf(pair));

            // A wall between them stops the bolt before it heals.
            // Right behind it he would be touched on the very tick on which it ends.
            foreach (var (wall, friend, heals) in new[] { (0, 3_000, 0), (0, 1_000, 0), (9_999, 3_000, 1), (9_999, 1_000, 1) })
            {
                var room = Room(wall, At(-3_000, 0));
                room.World.Heroes[1].Position = At(friend, 0);
                room.World.Heroes[1].Hp = 500;
                int healed = 0;
                for (int i = 0; i < 30; i++) healed += Step(room, i == 0 ? Verb.CastQ : null, 1_000).Events.Count(e => e.Kind == SimEventKind.HealthGained);
                Assert.Equal(heals, healed);
            }
        }

        /// <summary>Six Miras in a room of 16 by 12 metres with a wall across it, the first one where the test wants her and the others along the north side.</summary>
        private static Simulation Room(int wall, Vec2 place)
        {
            var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray());
            for (int i = 1; i < 6; i++) world.Heroes[i].Position = At(-7_000 + 1_200 * i, 5_000);
            world.Heroes[0].Position = place;
            return new Simulation(world, RoomMap(wall));
        }

        private static TickData Step(Simulation match, Verb? verb = null, int x = 0) =>
            match.Step(verb.HasValue ? new[] { new StampedCommand(match.World.Tick, new Command(0, match.World.Tick + 1, 0, verb.Value, 0, x, 0)) } : Array.Empty<StampedCommand>());

        private static MatchMap RoomMap(int wall)
        {
            const int width = 64, height = 48;
            var ground = new bool[width * height];
            for (int cell = 0; cell < ground.Length; cell++) ground[cell] = Math.Abs(cell % width * 250 - 7_875 - wall) >= 200;
            return new MatchMap(new SightMap(Array.Empty<MapRect>(), Array.Empty<MapRect>()), new[] { new NavGrid(At(-8_000, -6_000), width, height, ground, 500) });
        }

        [Fact]
        public void The_bolt_hits_minions_and_heals_no_minion()
        {
            var battle = new UnitBattle(hero: MiraKit.Practice).Place(0, 0, 0);
            int friend = battle.Minion(Team.Blue, 1_500, 0), foe = battle.Minion(Team.Red, 3_000, 0);
            battle.Until(1);
            battle.World.Minions[0].State = battle.World.Minions[0].State.Hit(0, 100).Next;
            int before = battle.HpOf(friend);
            battle.Send(0, Verb.CastQ, x: 1_000).Until(31);
            Assert.Equal(new[] { (foe, 140) }, battle.Hits.Select(h => (h.Target, h.Amount)));
            Assert.Equal(before, battle.HpOf(friend));
            Assert.DoesNotContain(battle.Events, e => e.Kind == SimEventKind.HealthGained);
        }

        [Fact]
        public void Mend()
        {
            // The enemy strikes on 6. She takes nothing and is healed on the same tick.
            var match = Match(At(1_500, 0));
            match.Hero.Hp = 400;
            match.At(0, Verb.AttackTarget, target: 1, seat: 3).At(3, Verb.CastW, 1_000).Until(7);
            Assert.Equal((470, null), (match.Hero.Hp, match.Hero.Guard));
            Assert.Equal(new[] { (6, 1, 70) }, HealsOf(match));
            Assert.Null(match.Hero.Cast);

            // Nothing to block, or from behind, or only a minion: no heal.
            var idle = Match();
            idle.Hero.Hp = 400;
            Assert.Equal(400, idle.At(0, Verb.CastW, 1_000).Until(20).Hero.Hp);
            var behind = Match(At(1_500, 0));
            behind.Hero.Hp = 400;
            Assert.Empty(HealsOf(behind.At(0, Verb.AttackTarget, target: 1, seat: 3).At(3, Verb.CastW, -1_000).Until(7)));

            // With two blows on one tick she blocks one, and the other counts before the heal: whoever dies of it is not healed.
            var two = Match(At(1_500, 0), At(1_300, 1_200));
            two.Hero.Hp = 83; // 100 against 20 armor
            two.At(0, Verb.AttackTarget, target: 1, seat: 3).At(0, Verb.AttackTarget, target: 1, seat: 4).At(3, Verb.CastW, 1_000).Until(7);
            Assert.False(two.Hero.IsAlive);
            Assert.Empty(HealsOf(two));
        }

        [Fact]
        public void A_blocked_minion_heals_nothing()
        {
            var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray());
            var hero = world.Heroes[0];
            hero.Hp = 400;
            foreach (var (source, hp) in new[] { (EntityIds.FirstMinion, 400), (4, 470) })
            {
                hero.Guard = new GuardWindow(10, Direction.From(At(1, 0)));
                var tick = new TickData();
                tick.Hits.Add(new PendingHit(1, source, 1, 50, toSource: At(1, 0)));
                new CombatStage().ResolveHits(world, tick);
                Assert.Equal((hp, null), (hero.Hp, hero.Guard));
                Assert.Contains(tick.Events, e => e.Kind == SimEventKind.Blocked);
            }
        }

        /// <summary>The Smith's strike is worth a block as the blow of a hero is. What a block has thrown back is not.</summary>
        [Fact]
        public void Mend_against_the_Smith()
        {
            foreach (var (wave, hp) in new[] { (WaveKind.Strike, 470), (WaveKind.Return, 400) })
            {
                var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray());
                var hero = world.Heroes[0];
                hero.Hp = 400;
                hero.Guard = new GuardWindow(10, Direction.From(At(1, 0)));
                var tick = new TickData();
                tick.Hits.Add(new PendingHit(1, wave == WaveKind.Strike ? EntityIds.Smith : 4, 1, 180, toSource: At(1, 0), wave: wave));
                new CombatStage().ResolveHits(world, tick);
                Assert.Contains(tick.Events, e => e.Kind == SimEventKind.Blocked);
                Assert.Equal((hp, null), (hero.Hp, hero.Guard));
            }
        }

        [Fact]
        public void Beacon_and_the_jump()
        {
            // Where she points, at most 5 m away. It stands from 7 on.
            var match = Match().At(0, Verb.CastE, 3_000, 4_000).Until(1);
            Assert.Equal((At(3_000, 4_000), 6, 126, 1), (match.World.Beacons[0].Place, match.World.Beacons[0].RiseTick, match.World.Beacons[0].EndTick, match.World.Beacons[0].OwnerId));
            Assert.Equal(new[] { 6 }, match.Until(12).TicksOf(SimEventKind.CastReleased));

            // The second press on the same button. She is there on that tick, the cooldown goes on from the first press.
            match.At(20, Verb.CastE, -1_000).Until(21);
            Assert.Equal(At(3_000, 4_000), match.Hero.Position);
            Assert.Null(match.Hero.Cast);
            Assert.Empty(match.World.Beacons);
            Assert.Equal((0, 360, 20), (match[AbilitySlot.E].Charges, match[AbilitySlot.E].NextChargeTick, match[AbilitySlot.E].NextCastTick));
            // No way back, and nothing new before the cooldown is over.
            match.At(22, Verb.CastE, -1_000).At(355, Verb.CastE, -1_000).Until(356);
            Assert.Equal(new[] { CastRefusalReason.NotReady, CastRefusalReason.NotReady }, match.Refusals.Select(r => r.Reason));
            Assert.Equal(At(3_000, 4_000), match.Hero.Position);
            Assert.Single(match.At(360, Verb.CastE, -1_000).Until(361).World.Beacons);

            Assert.Equal(At(0, 5_000), Match().At(0, Verb.CastE, 0, 5_001).Until(1).World.Beacons[0].Place);
            Assert.Equal(At(0, 0), Match().At(0, Verb.CastE, 0, 0).Until(1).World.Beacons[0].Place);
        }

        [Fact]
        public void The_beacon_is_there_for_four_seconds()
        {
            foreach (var (press, jumps) in new[] { (125, true), (126, false) })
            {
                var match = Match().At(0, Verb.CastE, 3_000).At(press, Verb.CastE).Until(press + 1);
                Assert.Equal(jumps ? At(3_000, 0) : default, match.Hero.Position);
                Assert.Equal(jumps ? 0 : 1, match.Refusals.Count);
                Assert.Empty(match.World.Beacons);
            }
        }

        [Fact]
        public void The_jump_waits_for_her_own_cast_and_not_for_the_cooldown()
        {
            // Q holds her until 32, and the press on 21 waits for that.
            var match = Match().At(0, Verb.CastE, 3_000).At(20, Verb.CastQ, 0, 1_000).At(21, Verb.CastE).Until(32);
            Assert.Equal(default, match.Hero.Position);
            Assert.Equal(At(3_000, 0), match.Until(33).Hero.Position);
            Assert.Empty(match.Refusals);

            // The beacon is gone before she is free. The press is refused on that tick, and it does not set up a new one when the cooldown is over.
            var late = Match().At(0, Verb.CastE, 3_000).At(120, Verb.CastQ, 0, 1_000).At(121, Verb.CastE).Until(400);
            Assert.Equal(default, late.Hero.Position);
            Assert.Equal(new[] { (126, CastRefusalReason.NotReady) }, late.Refusals);
            Assert.Empty(late.World.Beacons);
            Assert.Equal(2, late.TicksOf(SimEventKind.CastStarted).Length);
        }

        /// <summary>The beacon stands on 7 and she is free on 12. A second press at any time before that jumps on 12, also on the tick of the first one (ruling R138).</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(6)]
        [InlineData(7)]
        [InlineData(11)]
        public void A_quick_double_press_jumps_when_she_is_free(int second)
        {
            var match = Match().At(0, Verb.CastE, 3_000).At(second, Verb.CastE, -1_000).Until(12);
            Assert.Equal(default, match.Hero.Position);
            Assert.Equal(At(3_000, 0), match.Until(13).Hero.Position);
            Assert.Empty(match.Refusals);
            Assert.Empty(match.World.Beacons);
            Assert.Equal(new[] { 0, 12 }, match.TicksOf(SimEventKind.CastStarted));
        }

        /// <summary>The stun takes the beacon that is only announced, and with it the press that waits for it. Nothing comes of that press later, not even a new beacon.</summary>
        [Fact]
        public void A_stun_that_takes_the_beacon_ends_the_waiting()
        {
            var match = Match(At(2_000, 0)).At(0, Verb.CastE, 0, 3_000).At(2, Verb.CastE).At(4, Verb.CastQ, -1_000, seat: 3).Until(4);
            Assert.True(match.Hero.BufferedCast.HasValue);
            match.Until(400);
            Assert.Equal(CastRefusalReason.Disabled, Assert.Single(match.Refusals).Reason);
            Assert.Equal(default, match.Hero.Position);
            Assert.Empty(match.World.Beacons);
            Assert.Equal(new[] { 0 }, match.TicksOf(SimEventKind.CastStarted));
        }

        /// <summary>A root that lasts longer than her cast forbids the jump, as it forbids every E. The beacon itself stands.</summary>
        [Fact]
        public void A_root_ends_the_waiting_too()
        {
            var match = new PracticeMatch(MiraKit.Practice, new HeroDef(100_000, 5_500, 500, Tough.Basic, q: Stun(StatusKind.Root)), At(2_000, 0));
            match.At(0, Verb.CastE, 0, 3_000).At(2, Verb.CastE).At(4, Verb.CastQ, -1_000, seat: 3).Until(30);
            Assert.Equal(CastRefusalReason.Disabled, Assert.Single(match.Refusals).Reason);
            Assert.Equal(default, match.Hero.Position);
            Assert.Single(match.World.Beacons); // a root does not end her cast
        }

        [Theory]
        [InlineData(StatusKind.Stun)]
        [InlineData(StatusKind.Root)]
        public void Whoever_is_held_does_not_jump(StatusKind kind)
        {
            var match = new PracticeMatch(MiraKit.Practice, new HeroDef(100_000, 5_500, 500, Tough.Basic, q: Stun(kind)), At(2_000, 0));
            match.At(0, Verb.CastE, 0, 3_000).At(15, Verb.CastQ, -1_000, seat: 3).At(20, Verb.CastE).Until(21);
            Assert.Equal(default, match.Hero.Position);
            Assert.Equal(new[] { CastRefusalReason.Disabled }, match.Refusals.Select(r => r.Reason));
            Assert.Single(match.World.Beacons); // nothing was used up
            Assert.Equal(At(0, 3_000), match.At(75, Verb.CastE).Until(76).Hero.Position);
        }

        [Fact]
        public void A_stun_takes_away_what_is_only_announced()
        {
            foreach (var button in new[] { Verb.CastE, Verb.CastR })
                foreach (var (stun, isThere) in new[] { (3, false), (7, true) })
                {
                    var match = Match(At(2_000, 0)).At(0, button, 0, 3_000).At(stun, Verb.CastQ, -1_000, seat: 3).Until(stun + 3);
                    Assert.Equal(isThere ? 1 : 0, match.World.Beacons.Length + match.World.Resonances.Length);
                    Assert.Equal(isThere ? 0 : 1, match.TicksOf(SimEventKind.CastCancelled).Length);
                }
        }

        [Fact]
        public void Her_death_clears_what_she_laid()
        {
            var match = Match().At(0, Verb.CastE, 0, 3_000).At(12, Verb.CastR, 0, 3_000).Until(20);
            Assert.Equal((1, 1), (match.World.Beacons.Length, match.World.Resonances.Length));
            match.Hero.Hp = 0;
            match.Until(21);
            Assert.Equal((0, 0), (match.World.Beacons.Length, match.World.Resonances.Length));
        }

        [Fact]
        public void Nobody_else_uses_it()
        {
            var match = Match().At(0, Verb.CastE, 3_000).At(20, Verb.CastE, 0, 2_000, seat: 1).Until(21);
            Assert.Equal(default, match.Hero.Position);
            Assert.Equal(2, match.World.Beacons.Length); // the second Mira has set up her own
            Assert.Equal(At(-68_000, 0), match.World.Heroes[1].Position);
        }

        [Fact]
        public void What_she_was_doing_when_she_jumps()
        {
            // A walk is over, an attack goes on, and a blow that has not landed is gone without a price.
            var walk = Match().At(0, Verb.CastE, 3_000).At(12, Verb.Move, 0, 20_000).At(20, Verb.CastE).Until(40);
            Assert.Equal((At(3_000, 0), OrderKind.None), (walk.Hero.Position, walk.Hero.Order));

            var attack = Match(At(5_000, 0)).At(0, Verb.CastE, 0, 2_000).At(12, Verb.AttackTarget, target: 4).At(15, Verb.CastE).Until(16);
            Assert.Equal(new[] { 15 }, attack.TicksOf(SimEventKind.AttackCancelled));
            Assert.Equal((At(0, 2_000), OrderKind.Attack), (attack.Hero.Position, attack.Hero.Order));
            Assert.Equal(new[] { 12, 15 }, attack.TicksOf(SimEventKind.AttackStarted));
        }

        [Fact]
        public void No_shot_hits_her_on_a_way_she_never_made()
        {
            // An arrow that flies across the middle of her way on the tick of the jump.
            var archer = new HeroDef(1_000, 5_000, 500, Tough.Basic, q: KiteKit.Practice.Q);
            var match = new PracticeMatch(MiraKit.Practice, archer, At(2_500, -6_000));
            match.At(0, Verb.CastE, 5_000).At(5, Verb.CastQ, 0, 1_000, seat: 3);
            // It leaves on 11 and is on the line at 20.
            match.At(20, Verb.CastE).Until(40);
            Assert.Equal(At(5_000, 0), match.Hero.Position);
            Assert.Empty(match.LossesOf(match.Hero));
        }

        [Fact]
        public void Somebody_stands_on_it()
        {
            // The nearest free place, on the side she comes from. He is not moved.
            var match = Match(At(3_000, 0)).At(0, Verb.CastE, 3_000).At(20, Verb.CastE).Until(21);
            Assert.Equal(At(2_000, 0), match.Hero.Position);
            Assert.Equal(At(3_000, 0), match.Enemy.Position);

            // So many that no place is free: she comes all the same, and the bodies push apart.
            var crowd = Match(At(3_000, 0), At(2_100, 900), At(2_100, -900));
            crowd.World.Heroes[1].Position = At(3_900, 900);
            crowd.World.Heroes[2].Position = At(3_900, -900);
            crowd.At(0, Verb.CastE, 3_000).At(20, Verb.CastE).Until(60);
            Assert.True(Ranges.InRange(crowd.Hero.Position, At(3_000, 0), 1_600), $"{crowd.Hero.Position}");
            foreach (var other in crowd.World.Heroes.Skip(1))
                Assert.False(Ranges.InRange(crowd.Hero.Position, other.Position, 980), $"{other.EntityId}");
        }

        [Fact]
        public void Over_a_wall_but_not_into_it()
        {
            // From 2 m before it. Behind it is open ground, in it is none: then the beacon comes nearer to her until she fits.
            foreach (var (aim, least, most) in new[] { (3_500, 1_500, 1_500), (2_000, -1_000, -600) })
            {
                var match = Room(0, At(-2_000, 0));
                Step(match, Verb.CastE, aim);
                Vec2 place = match.World.Beacons[0].Place;
                Assert.InRange(place.X, least, most);
                while (match.World.Tick < 20) Step(match);
                Step(match, Verb.CastE);
                Assert.Equal(place, match.World.Heroes[0].Position);
            }
        }

        /// <summary>A wall of the others that her team sees keeps the beacon on her side of it. One that nobody sees changes nothing, or the place would betray it.</summary>
        [Fact]
        public void A_hidden_wall_does_not_change_the_place()
        {
            foreach (bool isHidden in new[] { true, false })
            {
                var sight = new SightMap(isHidden ? new[] { new MapRect(At(2_000, -30_000), At(2_100, 30_000)) } : Array.Empty<MapRect>(), Array.Empty<MapRect>());
                var grid = new NavGrid(At(-72_000, -40_000), 576, 320, Enumerable.Repeat(true, 576 * 320).ToArray(), 500);
                var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray());
                for (int seat = 1; seat < 6; seat++) world.Heroes[seat].Position = At(60_000, seat * 1_300);
                world.Heroes[0].Position = default;
                var match = new Simulation(world, new MatchMap(sight, new[] { grid }));
                world.SetRamparts(new[] { new Rampart(Team.Red, 0, 0, At(5_000, 0), Direction.From(At(1, 0)), 5_000, 500, -1, 500) });
                Assert.Equal(isHidden, !TeamSight.Sees(world, sight, Team.Blue, world.Ramparts[0]));
                Step(match, Verb.CastE, 5_000);
                Assert.Equal(isHidden, world.Beacons[0].Place == At(5_000, 0));
            }
        }

        [Fact]
        public void Resonance_beats_three_times()
        {
            // At 7 m. Cast on 0, there on 6, beats on 36, 66 and 96. The edge counts, a millimetre more does not.
            var match = Hurt(Match(At(7_000, 0), At(7_000, 3_000), At(7_000, -3_001)), 1, 300, 6_000, 0);
            match.At(0, Verb.CastR, 9_000).Until(1);
            Assert.Equal((At(7_000, 0), 97), (match.World.Resonances[0].Place, match.World.Resonances[0].EndTick));
            match.Until(130);
            foreach (int seat in new[] { 3, 4 }) Assert.Equal(new[] { (36, 75), (66, 75), (96, 75) }, match.LossesOf(match.World.Heroes[seat]));
            Assert.Empty(match.LossesOf(match.World.Heroes[5]));
            Assert.Equal(new[] { (36, 2, 45), (66, 2, 45), (96, 2, 45) }, HealsOf(match));
            Assert.Empty(match.World.Resonances);

            // It counts who stands in it on the beat, and she is one of her friends.
            var self = Match(At(2_000, 0));
            self.Hero.Hp = 500;
            self.At(0, Verb.CastR, 1).At(40, Verb.Move, 0, 20_000).At(40, Verb.Move, 20_000, 0, seat: 3).Until(130);
            Assert.Equal(new[] { (36, 1, 45) }, HealsOf(self));
            Assert.Equal(new[] { (36, 75) }, self.LossesOf(self.Enemy));
        }

        [Fact]
        public void No_guard_stops_a_beat_and_no_gate_feels_it()
        {
            var match = Match(At(2_000, 0)).At(0, Verb.CastR, 2_000).At(30, Verb.CastW, -1_000, seat: 3).Until(40);
            Assert.Equal(new[] { (36, 75) }, match.LossesOf(match.Enemy));

            var battle = new UnitBattle(hero: MiraKit.Practice);
            Assert.True(battle.World.TryFind(TestField.RedUpperGate, out var gate));
            battle.Place(0, gate.Place.X - 6_000, gate.Place.Y);
            int foe = battle.Minion(Team.Red, gate.Place.X - 2_500, gate.Place.Y), friend = battle.Minion(Team.Blue, gate.Place.X - 2_500, gate.Place.Y + 900);
            battle.Send(0, Verb.CastR, x: 5_000).Until(40);
            Assert.Equal(new[] { (foe, 36, 75) }, battle.Hits.Select(h => (h.Target, h.Tick, h.Amount)));
            Assert.Equal((gate.Hp, 360), (battle.HpOf(gate.Id), battle.HpOf(friend)));
        }

        [Fact]
        public void Her_heals_and_damage_grow_with_her_level()
        {
            var match = Hurt(Match(At(3_000, 0)), 1, 200, 5_000, 0);
            match.Hero.RaiseTo(6);
            match.At(0, Verb.CastQ, 1_000).At(20, Verb.CastR, 3_000).Until(60);
            // 4% of the first value a level, and the ultimate 12% more at 6: 140 + 28, 45 + 9, 75 + 15 + 9, 45 + 9 + 5.4.
            Assert.Equal(new[] { (8, 168), (56, 99) }, match.LossesOf(match.Enemy));
            Assert.Equal(new[] { 54, 59 }, HealsOf(match).Where(h => h.Target == 2).Select(h => h.Amount));
        }

        /// <summary>She heals the friend who then kills: no share of the gold for that. When the same bolt has also hurt the victim, there is one.</summary>
        [Fact]
        public void A_heal_is_no_part_in_a_kill()
        {
            foreach (bool alsoHits in new[] { false, true })
            {
                var idle = new IdleStages();
                var world = new WorldState(1, Enumerable.Repeat(MiraKit.Practice, 6).ToArray());
                var match = new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Ending = idle }, field: TestField.Crossroads);
                (world.Heroes[0].Position, world.Heroes[1].Position, world.Heroes[3].Position) = (At(-4_000, 0), default, At(4_000, alsoHits ? 0 : 3_000));
                world.Heroes[1].Hp = 500;
                var done = new List<TickData>();
                while (world.Tick < 60)
                {
                    if (world.Tick == 20) world.Heroes[3].Hp = 1;
                    done.Add(match.Step(world.Tick switch
                    {
                        0 => new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastQ, 0, 1_000, 0)) },
                        21 => new[] { new StampedCommand(21, new Command(1, 1, 0, Verb.AttackTarget, 4, 0, 0)) },
                        _ => Array.Empty<StampedCommand>(),
                    }));
                }
                Assert.False(world.Heroes[3].IsAlive);
                Assert.Contains(done.SelectMany(t => t.Events), e => e.Kind == SimEventKind.HealthGained && e.SourceId == 1 && e.TargetId == 2);
                var paid = done.SelectMany(t => t.Announcements).Where(a => a.Kind == MatchEventKind.GoldEarned && a.OtherId == 4).Select(a => a.UnitId).Distinct().OrderBy(id => id);
                Assert.Equal(alsoHits ? new[] { 1, 2 } : new[] { 2 }, paid);
            }
        }

        [Fact]
        public void A_heal_ends_no_recall_and_a_jump_does()
        {
            var battle = new UnitBattle(hero: MiraKit.Practice).Place(0, 0, 0).Place(1, 3_000, 0);
            battle.World.Heroes[1].Hp = 500;
            battle.Send(0, Verb.CastE, y: 3_000).Until(12).Send(1, Verb.Recall).Until(20).Send(0, Verb.CastQ, x: 1_000).Until(60);
            Assert.Equal(545, battle.World.Heroes[1].Hp);
            Assert.Equal(12, battle.World.Heroes[1].RecallStartTick);

            battle.Send(0, Verb.Recall).Until(70);
            Assert.Equal(60, battle.World.Heroes[0].RecallStartTick);
            battle.Send(0, Verb.CastE).Until(72);
            Assert.Equal((At(0, 3_000), (int?)null), (battle.World.Heroes[0].Position, battle.World.Heroes[0].RecallStartTick));
        }

        /// <summary>One of her on each side, with friends who can be healed. Nobody comes back from death here, so all have the HP to last.</summary>
        private static Simulation LongMatch()
        {
            var team = new[] { With(MiraKit.Practice, 60_000), With(BraumKit.Practice, 60_000), With(KiteKit.Practice, 60_000) };
            return new Simulation(2026, team.Concat(team).ToArray());

            static HeroDef With(HeroDef h, int maxHp) => new HeroDef(maxHp, h.SpeedMmPerSec, h.RadiusMm, h.Basic, h.Q, h.W, h.E, h.R);
        }

        [Fact]
        public void Random_play_replays()
        {
            const int ticks = 6_000;
            var simulation = LongMatch();
            var recorder = new ReplayRecorder(simulation, RulesVersion.Current);
            var events = new List<SimEvent>();
            var original = new List<ulong>();
            int jumps = 0;
            foreach (var arrived in CommandScript.RandomWithCasts(5, ticks, AllSeats))
            {
                var places = simulation.World.Heroes.Select(h => h.Position).ToArray();
                events.AddRange(recorder.Step(arrived).Events);
                original.Add(TestWorlds.Checksum(simulation.World));
                jumps += simulation.World.Heroes.Count(h => h.Seat % 3 == 0 && !Ranges.InRange(places[h.Seat], h.Position, TickData.TeleportMm));
            }
            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(recorder.ToReplay().ToBytes(), out var replay, out _));
            var player = new ReplayPlayer(replay!);
            var played = new List<ulong>();
            while (!player.IsAtEnd)
            {
                player.Step();
                played.Add(TestWorlds.Checksum(player.World));
            }
            ChecksumLog.AssertSame(original, played);

            Assert.True(jumps > 5, $"{jumps} jumps");
            foreach (int amount in new[] { 45, 70 }) Assert.Contains(events, e => e.Kind == SimEventKind.HealthGained && e.Amount == amount);
            foreach (int amount in new[] { 140, 75 }) Assert.Contains(events, e => e.Kind == SimEventKind.Damage && e.SourceId % 3 == 1 && e.Amount == amount);

            // The same on every computer. It changes only together with RulesVersion.
            Assert.Equal("3a54bad04b3d70fd", original[^1].ToString("x16"));
        }

        [Fact]
        public void Random_play_stays_mirrored()
        {
            int heals = 0, jumps = 0;
            for (ulong seed = 1; seed <= 8; seed++)
            {
                const int ticks = 3_000;
                var script = CommandScript.RandomWithCasts(seed, ticks, AllSeats);
                var swapped = CommandScript.Mirrored(script);
                Simulation match = LongMatch(), mirror = LongMatch();
                for (int i = 0; i < ticks; i++)
                {
                    var places = match.World.Heroes.Select(h => h.Position).ToArray();
                    var a = match.Step(script[i]);
                    var b = mirror.Step(swapped[i]);
                    SimulationTests.AssertMirrored(match.World, mirror.World);
                    Assert.Equal(SimulationTests.Outcomes(a, id => id), SimulationTests.Outcomes(b, CommandScript.MirroredId));
                    heals += a.Events.Count(e => e.Kind == SimEventKind.HealthGained);
                    jumps += match.World.Heroes.Count(h => !Ranges.InRange(places[h.Seat], h.Position, TickData.TeleportMm));
                }
            }
            Assert.True(heals > 50 && jumps > 10, $"{heals} heals, {jumps} jumps");
        }
    }
}
