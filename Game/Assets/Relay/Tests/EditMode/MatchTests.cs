using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Content;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game.Tests
{
    /// <summary>What a whole match has on the screen besides a duel, without a scene.</summary>
    public class MatchTests
    {
        private const int Me = 1, Foe = 4, Fang = 21, Shell = 22, Ember = 23, RedUpperGate = 15;
        private static readonly Direction East = Direction.From(new Vec2(1, 0));

        private static SnapshotMessage View(int tick, params UnitSnapshot[] others) =>
            new SnapshotMessage(tick, 0, FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 5_000, 0)), FakeServer.Own(), FakeServer.Units(others: others));

        private static List<HeroPose> Heroes(SnapshotMessage view)
        {
            var poses = new List<HeroPose>();
            Interpolation.At(new[] { view }, view.Tick, poses);
            return poses;
        }

        private static List<UnitPose> Units(double tick, params SnapshotMessage[] recent)
        {
            var poses = new List<UnitPose>();
            DrawnUnits.At(recent, tick, poses);
            return poses;
        }

        [Test]
        public void Units_walk_between_two_snapshots_and_jump_when_they_come_back()
        {
            SnapshotMessage a = View(100, FakeServer.Camp(Fang, 1_000, 0), FakeServer.Minion(101, Team.Red, 4_000, 0), FakeServer.Minion(103, Team.Blue, 0, 0)),
                b = View(102, FakeServer.Camp(Fang, 9_000, 0), FakeServer.Minion(101, Team.Red, 3_800, 0, hp: 50));
            List<UnitPose> half = Units(101, a, b);
            Assert.AreEqual(8, half.Count);
            Assert.IsTrue(DrawnUnits.TryFind(half, 101, out UnitPose minion));
            Assert.AreEqual(3.9f, minion.Position.X, 0.001f);
            Assert.AreEqual(50, minion.Hp, "HP is the newest word");
            Assert.IsTrue(DrawnUnits.TryFind(half, Fang, out UnitPose camp));
            Assert.AreEqual(1f, camp.Position.X, 0.001f, "too far to have walked");
            Assert.IsFalse(DrawnUnits.TryFind(half, 103, out _), "out of sight");
            Assert.IsEmpty(Units(5, FakeServer.View(5, FakeServer.Six())), "a duel has none");
        }

        [Test]
        public void The_picture_and_the_rules_have_the_same_structures()
        {
            CollectionAssert.AreEqual(MatchMaps.FullCrossroads.Map.Field.Structures.Select(s => s.Place), new MapShapes().Structures.Select(s => s.Center));
            var shapes = new MapShapes();
            MapPoint gate = MapPoint.From(shapes.Structures[RedUpperGate - EntityIds.FirstStructure].Center);
            Assert.IsFalse(shapes.IsOpen(gate));
            shapes.Fall(RedUpperGate - EntityIds.FirstStructure);
            Assert.IsTrue(shapes.IsOpen(gate));
            shapes.StandAll();
            Assert.IsFalse(shapes.IsOpen(gate));
        }

        /// <summary>The shot leaves on the tick the snapshot named, follows its target and is gone when it is there.</summary>
        [Test]
        public void A_shot_leaves_on_its_tick_and_follows()
        {
            var fights = new UnitFights();
            var attack = new UnitAttack(Me, 106);
            SnapshotMessage before = View(102, FakeServer.Minion(101, Team.Red, 4_000, 0, UnitKind.RangedMinion, attack: attack));
            Update(fights, before, 105.9);
            Assert.IsEmpty(fights.Shots);
            Update(fights, before, 106.1);
            UnitShot shot = fights.Shots.Single();
            Assert.AreEqual((101, Me), (shot.OwnerId, shot.TargetId));
            Assert.Less(fights.SinceBlow(101, 106.1), 1);

            SnapshotMessage after = View(108, FakeServer.Minion(101, Team.Red, 4_000, 0, UnitKind.RangedMinion));
            Update(fights, after, 109);
            Assert.Less(fights.Shots.Single().Place.X, 3f);
            Assert.Less(fights.Shots.Single().Way.X, -0.99f);
            for (double now = 109; now < 116; now += 0.5) Update(fights, after, now);
            Assert.IsEmpty(fights.Shots);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void An_attack_that_ends_before_its_tick_does_nothing(bool dies)
        {
            var fights = new UnitFights();
            Update(fights, View(102, FakeServer.Minion(101, Team.Red, 4_000, 0, UnitKind.RangedMinion, attack: new UnitAttack(Me, 106))), 103);
            SnapshotMessage next = View(104, FakeServer.Minion(101, Team.Red, 4_000, 0, UnitKind.RangedMinion, hp: dies ? 0 : (int?)null));
            for (double now = 104; now < 112; now += 0.5) Update(fights, next, now);
            Assert.IsEmpty(fights.Shots);
            Assert.Greater(fights.SinceBlow(101, 112), 100);
        }

        /// <summary>A late picture: the snapshot after the blow comes before the picture is there. It is shown all the same, and once.</summary>
        [Test]
        public void A_blow_is_shown_once_even_when_the_picture_is_late()
        {
            var fights = new UnitFights();
            Update(fights, View(102, FakeServer.Minion(RedUpperGateMinion, Team.Red, 4_000, 0, attack: new UnitAttack(Me, 103))), 102.5);
            SnapshotMessage next = View(104, FakeServer.Minion(RedUpperGateMinion, Team.Red, 4_000, 0));
            Update(fights, next, 102.8);
            Assert.Greater(fights.SinceBlow(RedUpperGateMinion, 102.8), 100);
            Update(fights, next, 103.2);
            Assert.AreEqual(0.2, fights.SinceBlow(RedUpperGateMinion, 103.2), 0.001);
            Update(fights, View(106, FakeServer.Minion(RedUpperGateMinion, Team.Red, 4_000, 0)), 106);
            Assert.AreEqual(3, fights.SinceBlow(RedUpperGateMinion, 106), 0.001);
        }

        private const int RedUpperGateMinion = 140;

        /// <summary>The camp of the bolt has no windup in the snapshots, so the event tells. It flies on along where the camp looks.</summary>
        [Test]
        public void The_bolt_of_a_camp_flies_straight()
        {
            var fights = new UnitFights();
            SnapshotMessage view = View(100, FakeServer.Camp(Ember, 0, 10_000, CampMode.Fighting));
            var started = new CombatEventMessage(100, 1, 1, Ember, Foe, SimEventKind.AttackStarted, 0, SimEventFlags.None);
            fights.Hear(started, view);
            int tell = CampNumbers.Of(CampKind.Ember).TellTicks;
            Update(fights, view, 100 + tell);
            Assert.IsEmpty(fights.Shots, "no snapshot knows yet where it was aimed");
            view = View(102 + tell, FakeServer.Camp(Ember, 0, 10_000, CampMode.Fighting));
            Update(fights, view, 102 + tell);
            Update(fights, view, 105 + tell);
            UnitShot bolt = fights.Shots.Single();
            Assert.AreEqual(EntityIds.None, bolt.TargetId);
            Assert.AreEqual(5 * 12f / 30f, bolt.Place.X, 0.01f);
            Assert.AreEqual(10f, bolt.Place.Y, 0.001f);
            for (double now = 105; now < 130 + tell; now++) Update(fights, view, now);
            Assert.IsEmpty(fights.Shots, "no further than it reaches");

            // Out of sight before anybody could tell: no bolt, not even later.
            fights.Hear(new CombatEventMessage(140, 3, 3, Ember, Foe, SimEventKind.AttackStarted, 0, SimEventFlags.None), view);
            Update(fights, View(142 + tell), 142 + tell);
            Update(fights, View(144 + tell, FakeServer.Camp(Ember, 0, 10_000, CampMode.Fighting)), 144 + tell);
            Assert.IsEmpty(fights.Shots);

            var slam = new CombatEventMessage(130, 2, 2, Shell, 0, SimEventKind.AttackStarted, 0, SimEventFlags.None);
            fights.Hear(slam, View(130, FakeServer.Camp(Shell, 0, 0, CampMode.Fighting)));
            Update(fights, View(130, FakeServer.Camp(Shell, 0, 0, CampMode.Fighting)), 160);
            Assert.IsEmpty(fights.Shots);
        }

        /// <summary>
        /// The hero runs past and the camp turns with him. The server aims on the tick of the event, so the bolt flies along the facing after it, however old the
        /// picture of the camp is.
        /// </summary>
        [Test]
        public void The_bolt_of_a_turning_camp_goes_where_the_server_aims()
        {
            var fights = new UnitFights();
            // On tick t he stands at this place, 3.5 m away and with 4.8 m a second.
            Vec2 Runner(int tick) => new Vec2(-1_600 + 160 * (tick - 90), 3_500);
            SnapshotMessage After(int tick)
            {
                Vec2 aim = Runner(tick - 1);
                var camp = new UnitSnapshot(Ember, UnitKind.Camp, null, default, Direction.From(aim), 2_000, null, CampKind.Ember, CampMode.Fighting);
                return new SnapshotMessage(tick, 0, FakeServer.Six(FakeServer.Hero(Me, aim.X, aim.Y)), FakeServer.Own(), FakeServer.Units(others: camp));
            }
            const int shot = 101;
            int started = shot - CampNumbers.Of(CampKind.Ember).TellTicks;
            var recent = new List<SnapshotMessage>();
            for (int tick = started / 2 * 2 - 6; tick <= 108; tick += 2)
            {
                recent.Add(After(tick));
                if (tick == (started + 2) / 2 * 2) fights.Hear(new CombatEventMessage(started, 1, 1, Ember, Me, SimEventKind.AttackStarted, 0, SimEventFlags.None), recent[recent.Count - 2]);
                var units = new List<UnitPose>();
                DrawnUnits.At(recent, tick - ServerClock.DelayTicks, units);
                // Nobody drawn near it, so that it flies on.
                fights.Update(recent[recent.Count - 1], units, new List<HeroPose>(), tick);
            }
            UnitShot bolt = fights.Shots.Single();
            MapPoint aimed = MapPoint.From(Runner(shot)).Normalized();
            Assert.AreEqual(aimed.X, bolt.Way.X, 0.02f);
            Assert.AreEqual(aimed.Y, bolt.Way.Y, 0.02f);
            Assert.AreEqual((108 - shot) * 12f / 30f, bolt.Place.Length, 0.01f, "as far as it has flown at the server");
        }

        private static void Update(UnitFights fights, SnapshotMessage view, double now) => fights.Update(view, Units(view.Tick, view), Heroes(view), now);

        [Test]
        public void A_click_finds_units_but_no_friends_and_nobody_who_goes_home()
        {
            SnapshotMessage view = View(100, FakeServer.Camp(Fang, 0, 10_000, CampMode.Fighting), FakeServer.Camp(Shell, 0, 20_000, CampMode.Returning),
                FakeServer.Minion(101, Team.Red, 10_000, 0), FakeServer.Minion(102, Team.Blue, 12_000, 0), FakeServer.Minion(103, Team.Red, 14_000, 0, hp: 0),
                FakeServer.Minion(104, Team.Red, 5_300, 0));
            List<UnitPose> units = Units(100, view);
            int At(float x, float y) => DuelInput.EnemyAt(Heroes(view), Team.Blue, new MapPoint(x, y), units);
            Assert.AreEqual(101, At(10f, 0f));
            Assert.AreEqual(101, At(10.4f, 0.1f), "a little beside it");
            Assert.AreEqual(EntityIds.None, At(12f, 0f), "a friend");
            Assert.AreEqual(EntityIds.None, At(14f, 0f), "a dead one");
            Assert.AreEqual(Fang, At(0f, 10f));
            Assert.AreEqual(EntityIds.None, At(0f, 20f), "nothing hurts it now");
            Assert.AreEqual(RedUpperGate, At(46f, 26f));
            Assert.AreEqual(RedUpperGate, At(47.8f, 26f), "as wide as it is");
            Assert.AreEqual(EntityIds.None, At(49f, 26f));
            Assert.AreEqual(EntityIds.None, At(-46f, 26f), "the own gate");
            Assert.AreEqual(Foe, At(5f, 0f), "the nearer of a hero and a minion");
            Assert.AreEqual(104, At(5.4f, 0f), "the nearer of a hero and a minion");
        }

        [Test]
        public void The_numbers_come_from_snapshots_and_the_news_in_order()
        {
            var panel = new MatchPanel();
            SnapshotMessage At(int tick, int gold, params UnitSnapshot[] others) => new SnapshotMessage(tick, 0,
                FakeServer.Six().Select(h => h.EntityId == Me ? new HeroSnapshot(Me, Team.Blue, default, East, 1_240, 1_240, null, level: 2) : h).ToArray(), FakeServer.Own(me => me.Gain(10_050)),
                FakeServer.Units(gold, new[] { new CampTimerSnapshot(Fang, CampTimerKind.Standing, 0) }, new[] { new HeroReturn(Me, 400), new HeroReturn(Foe, 340) }, others));
            panel.Read(At(300, 260), Me, 301, 10);
            Assert.AreEqual((260, 2, 40), (panel.Gold, panel.Level, panel.LevelMissing));
            Assert.AreEqual(4, panel.OwnReturn);
            Assert.AreEqual((2, 2), (panel.GatesOf(Team.Blue), panel.GatesOf(Team.Red)));
            Assert.IsEmpty(panel.News);

            int number = 0;
            void Tell(MatchEventKind kind, int unit, int other = 0, int amount = 0) => panel.Hear(new AnnouncementMessage(300, ++number, kind, unit, other, null, null, amount), Me, 10);
            Tell(MatchEventKind.HeroFell, Foe, amount: 540);
            Tell(MatchEventKind.GoldEarned, Me, Foe, 120);
            Tell(MatchEventKind.GoldEarned, Me, 101, 20);
            Tell(MatchEventKind.LevelReached, Me, amount: 2);
            Tell(MatchEventKind.SlamStarted, Shell);
            SnapshotMessage broken = At(302, 260, new UnitSnapshot(RedUpperGate, UnitKind.Gate, Team.Red, new Vec2(46_000, 26_000), East, 0));
            panel.Read(broken, Me, 303, 10);
            CollectionAssert.AreEqual(new[] { "RED 1 has fallen, back in 8 s", "YOU are level 2 now", "Their upper gate has fallen" }, panel.News.Select(n => n.Text));
            Assert.AreEqual(140, panel.Gain);
            Assert.AreEqual(260, panel.Gold, "never added up here");
            CollectionAssert.AreEqual(new[] { RedUpperGate }, panel.Fallen);
            Assert.AreEqual((2, 1), (panel.GatesOf(Team.Blue), panel.GatesOf(Team.Red)));

            panel.Read(broken, Me, 303, 10.1);
            Assert.AreEqual(3, panel.News.Count, "once");
            panel.Read(broken, Me, 600, 30);
            Assert.IsEmpty(panel.News);
            Assert.AreEqual(0, panel.Gain);

            // Whoever comes later sees that it is gone, and hears no old news.
            var late = new MatchPanel();
            late.Read(broken, Me, 303, 10);
            Assert.IsEmpty(late.News);
            CollectionAssert.AreEqual(new[] { RedUpperGate }, late.Fallen);
        }

        [Test]
        public void What_ended_the_recall()
        {
            var show = new RecallShow();
            int number = 0;
            string End(int tick, int amount = 0, int hero = Me)
            {
                show.Hear(new AnnouncementMessage(tick, ++number, MatchEventKind.RecallEnded, hero, EntityIds.None, null, new Vec2(0, 0), amount), Me);
                bool isSaid = show.TryTakeEnd(out string line);
                Assert.AreEqual(line != null, isSaid);
                Assert.IsFalse(show.TryTakeEnd(out _), "once");
                return line;
            }
            void Happen(int tick, SimEventKind kind, int source, int target, int amount = 10) =>
                show.Hear(new CombatEventMessage(tick, ++number, 1, source, target, kind, amount, SimEventFlags.None), Me);

            Assert.AreEqual("You are home.", End(250, 1));
            Assert.IsNull(End(250, 0, hero: 2), "a friend's");
            Assert.AreEqual("Recall stopped.", End(260));

            Happen(300, SimEventKind.Damage, Foe, Me);
            Assert.AreEqual("RED 1 hit you. Recall stopped.", End(300));
            Happen(310, SimEventKind.ShieldDamaged, EntityIds.None, Me);
            Assert.AreEqual("Somebody hit you. Recall stopped.", End(310));
            Happen(320, SimEventKind.Damage, 101, Me);
            show.Ordered(Verb.Move);
            Assert.AreEqual("You moved. Recall stopped.", End(321), "the blow was before");
            Happen(330, SimEventKind.Blocked, Foe, Me);
            Happen(330, SimEventKind.Damage, Me, Foe);
            show.Ordered(Verb.AttackTarget);
            Assert.AreEqual("You attacked. Recall stopped.", End(330), "nothing got through to him");

            // A skill that is refused ends nothing.
            show.Ordered(Verb.CastQ);
            Assert.AreEqual("You attacked. Recall stopped.", End(340));
            Happen(350, SimEventKind.CastStarted, Me, EntityIds.None, (int)AbilitySlot.E);
            Assert.AreEqual("You used a skill. Recall stopped.", End(350));
            show.Ordered(Verb.Recall);
            Assert.AreEqual("Recall stopped.", End(360));
            show.Ordered(Verb.Stop);
            Assert.AreEqual("Recall stopped.", End(370));

            // Whoever watches somebody vanish hears that he is no longer there. One that was stopped is still in sight.
            Assert.AreEqual("RED 1 has gone home", Line(Foe, 1));
            Assert.IsNull(Line(Foe, 0));
            Assert.IsNull(Line(Me, 1));
            string Line(int hero, int amount) => MatchText.Of(new AnnouncementMessage(400, 1, MatchEventKind.RecallEnded, hero, EntityIds.None, null, new Vec2(0, 0), amount), Me);
        }

        [Test]
        public void A_line_is_only_written_when_its_number_changes()
        {
            var kept = new KeptText();
            string first = kept.Of(12, n => $"{n} gold");
            Assert.AreEqual("12 gold", first);
            Assert.AreSame(first, kept.Of(12, n => $"{n} gold"));
            Assert.AreEqual("13 gold", kept.Of(13, n => $"{n} gold"));
        }

        /// <summary>A gate that falls opens another set of ways. All 16 are there before the match, and none is made in it.</summary>
        [Test]
        public void The_ways_of_a_whole_match_are_made_before_it()
        {
            int made = 0;
            MatchMap New() => new MatchMap(CrossroadsMap.Sight, 4, radius => CrossroadsMap.Grid(radius, FallenGates.None), fallen =>
            {
                made++;
                return CrossroadsMap.Ground((FallenGates)fallen);
            }, JinwooKit.Hero.RadiusMm);
            DuelRules.Of(false, New());
            Assert.AreEqual(0, made, "in a duel no gate falls");
            Assert.IsNotNull(DuelRules.Of(false, New().With(MatchMaps.FullCrossroads.Map.Field)).Map);
            Assert.AreEqual(15, made);
        }

        /// <summary>The names have to fit the ids, for both sides.</summary>
        [Test]
        public void Everybody_is_called_by_the_right_name()
        {
            MatchField field = MatchMaps.FullCrossroads.Map.Field;
            for (int i = 0; i < field.Structures.Count; i++)
            {
                StructurePlace place = field.Structures[i];
                string which = place.Kind == UnitKind.Core ? "core" : place.Lane == SmithLane.Upper ? "upper gate" : "lower gate";
                Assert.AreEqual($"{(place.Team == Team.Blue ? "our" : "their")} {which}", MatchText.NameOf(EntityIds.FirstStructure + i, Me));
                Assert.AreEqual($"{(place.Team == Team.Red ? "our" : "their")} {which}", MatchText.NameOf(EntityIds.FirstStructure + i, Foe));
            }
            for (int i = 0; i < field.Camps.Count; i++)
                Assert.AreEqual($"{(field.Camps[i].Home.X < 0 ? "our" : "their")} {field.Camps[i].Kind}", MatchText.NameOf(EntityIds.FirstCamp + i, Me));
            Assert.AreEqual("RED 1", MatchText.NameOf(Foe, Me));
        }
    }
}
