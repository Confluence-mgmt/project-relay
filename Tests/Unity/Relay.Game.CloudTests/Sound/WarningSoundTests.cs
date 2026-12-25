using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-148, only in the cloud: dangers are heard before they hit and only when they can be seen, and the match says what time it is.</summary>
    public class WarningSoundTests : SmithStage
    {
        private const int FoeBraum = 5, FoeKite = 6, RedUpperGate = 15, Most = 1_200;

        private static string[] Heard() => AudioSource.Played.Select(p => p.Clip.Substring(0, p.Clip.LastIndexOf('_'))).ToArray();
        private static string[] Signs() => Heard().Where(n => n.StartsWith("danger") || n == "low_health").ToArray();
        private static PlayedSound The(string name) => AudioSource.Played.Single(p => p.Clip.StartsWith(name + "_"));

        private void Begin(params HeroSnapshot[] places)
        {
            AudioSource.Played.Clear();
            Join();
            Put(places);
            Play(4_000, 4_010);
            AudioSource.Played.Clear();
        }

        private void Ultimate(int tick, int by = Foe, int at = 4_020)
        {
            if (tick == at) server.Happen(at, 50, by, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
        }

        // ---- an ultimate -------------------------------------------------------------------------------------------------------------------------

        /// <summary>Two pulses when he can take it, three when it may kill him. Both come before the dragon leaves.</summary>
        [TestCase(Most, "danger_aimed")]
        [TestCase(500, "danger_aimed")]
        [TestCase(400, "danger_deadly")]
        public void An_ultimate_at_me_is_heard_before_it_leaves(int health, string sign)
        {
            Begin(FakeServer.Hero(Me, 0, 0, hp: health), FakeServer.Hero(Foe, 8_000, 0, faceX: -1));
            AudioSource.Played.Clear(); // little health has a sign of its own
            Play(4_012, 4_060, tick => Ultimate(tick));
            CollectionAssert.AreEqual(new[] { sign }, Signs());
            Assert.Less(The(sign).At, The("r_kick").At - 0.2, "there is time to do something");
            Assert.Greater(The(sign).Side, 0.1f, "from the side it comes from");
            Assert.Greater(The(sign).Hertz, 20_000f, "and never dull");
        }

        [Test]
        public void An_ultimate_at_somebody_else_is_no_danger()
        {
            // Past me, away from me, too far, and one of ours.
            foreach (HeroSnapshot foe in new[] { FakeServer.Hero(Foe, 8_000, 3_000, faceX: -1), FakeServer.Hero(Foe, 8_000, 0), FakeServer.Hero(Foe, 19_000, 0, faceX: -1) })
            {
                Begin(FakeServer.Hero(Me, 0, 0), foe);
                Play(4_012, 4_060, tick => Ultimate(tick));
                CollectionAssert.IsEmpty(Signs());
                CollectionAssert.Contains(Heard(), "r_kick");
            }
            Begin(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(3, 8_000, 0, faceX: -1));
            Play(4_012, 4_060, tick => Ultimate(tick, 3));
            CollectionAssert.IsEmpty(Signs());
        }

        /// <summary>He looks at me until he fires, and then it goes the other way.</summary>
        [Test]
        public void Whoever_only_looked_at_me_is_no_danger()
        {
            Begin(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 8_000, 0, faceX: -1));
            Play(4_012, 4_060, tick =>
            {
                Ultimate(tick);
                if (tick == 4_022) Put(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 8_000, 0, faceX: 1));
            });
            CollectionAssert.IsEmpty(Signs());
            CollectionAssert.Contains(Heard(), "r_kick");
        }

        // A shot that has left, straight at me.
        private void Shoot(int by, AbilitySlot slot)
        {
            Begin(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(by, 9_000, 0, faceX: -1));
            Play(4_012, 4_034, tick => { if (tick == 4_020) server.Happen(tick, 50, by, 0, SimEventKind.CastReleased, (int)slot); });
        }

        [Test]
        public void Of_the_shots_in_the_air_only_an_enemys_ultimate_is_a_danger()
        {
            Shoot(FoeKite, AbilitySlot.R);
            CollectionAssert.AreEqual(new[] { "danger_aimed" }, Signs(), "his Rail");
            Shoot(FoeKite, AbilitySlot.Q);
            CollectionAssert.IsEmpty(Signs(), "his Thread");
            Shoot(3, AbilitySlot.R);
            CollectionAssert.IsEmpty(Signs(), "the Rail of our own Kite");
        }

        [Test]
        public void One_that_has_left_already_is_no_danger_behind_it()
        {
            Begin(FakeServer.Hero(Me, 0, 4_000), FakeServer.Hero(FoeKite, 9_000, 0, faceX: -1));
            // The aim takes 24 ticks, and it is still drawn for a moment when I step into the line.
            Play(4_012, 4_048, tick =>
            {
                Ultimate(tick, FoeKite);
                if (tick == 4_046) Put(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(FoeKite, 9_000, 0, faceX: -1));
            });
            Assert.IsTrue(screen.Session.Casts.Casts.Any(c => c.SourceId == FoeKite), "it is still drawn");
            CollectionAssert.IsEmpty(Signs());
        }

        [Test]
        public void A_wall_between_us_stops_it()
        {
            Begin();
            CastBook book = screen.Session.Casts;
            // Somewhere on this map: nine metres of open ground, and nine with a wall in the middle.
            MapPoint Find(bool isOpen)
            {
                for (int x = -60; x <= 50; x++)
                    for (int y = -34; y <= 34; y++)
                    {
                        float way = book.FreeWay(new MapPoint(x + 9f, y), new MapPoint(-1f, 0f), 9_000);
                        if (isOpen ? way >= 9f : way > 2f && way < 6f) return new MapPoint(x, y);
                    }
                throw new InvalidOperationException("There is no such place.");
            }
            foreach (bool isOpen in new[] { true, false })
            {
                MapPoint at = Find(isOpen);
                Begin(FakeServer.Hero(Me, (int)(at.X * 1_000), (int)(at.Y * 1_000)), FakeServer.Hero(FoeKite, (int)(at.X * 1_000) + 9_000, (int)(at.Y * 1_000), faceX: -1));
                book = screen.Session.Casts;
                Play(4_012, 4_040, tick => Ultimate(tick, FoeKite));
                CollectionAssert.AreEqual(isOpen ? new[] { "danger_aimed" } : new string[0], Signs(), $"open: {isOpen}, at {at}");
            }
        }

        [Test]
        public void Whoever_walks_into_it_is_told_once()
        {
            Begin(FakeServer.Hero(Me, 0, 3_500), FakeServer.Hero(FoeKite, 9_000, 0, faceX: -1));
            Play(4_012, 4_080, tick =>
            {
                Ultimate(tick, FoeKite);
                if (tick == 4_036) Put(FakeServer.Hero(Me, 0, 800), FakeServer.Hero(FoeKite, 9_000, 0, faceX: -1));
            });
            CollectionAssert.AreEqual(new[] { "danger_aimed" }, Signs());
            Assert.Less(The("danger_aimed").At, The("rail_shot").At);
        }

        [Test]
        public void One_in_the_air_is_a_danger_too()
        {
            Begin(FakeServer.Hero(Me, 0, 4_000), FakeServer.Hero(Foe, 13_000, 0, faceX: -1));
            Play(4_012, 4_070, tick =>
            {
                Ultimate(tick);
                if (tick == 4_032) server.Happen(4_032, 50, Foe, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
                if (tick == 4_040) Put(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 13_000, 0, faceX: -1));
            });
            CollectionAssert.AreEqual(new[] { "danger_aimed" }, Signs());
        }

        /// <summary>docs/MUST-HOLD.md, line 3, and SPEC 09: the server tells nothing of him, and nothing here makes a guess.</summary>
        [Test]
        public void Nothing_from_the_fog()
        {
            Begin(FakeServer.Hero(Me, 0, 0));
            six = six.Where(h => h.EntityId != Foe).ToArray();
            Play(4_012, 4_060, tick => Ultimate(tick));
            CollectionAssert.IsEmpty(Heard());

            // He begins in sight, aims elsewhere and steps into the fog. What he then does is not told, so it is not heard.
            Begin(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 8_000, 0));
            Play(4_012, 4_060, tick =>
            {
                Ultimate(tick);
                if (tick == 4_024) six = six.Where(h => h.EntityId != Foe).ToArray();
            });
            CollectionAssert.IsEmpty(Signs());
            CollectionAssert.DoesNotContain(Heard(), "r_kick");
        }

        [Test]
        public void A_seam_under_my_feet_is_a_danger()
        {
            Begin(FakeServer.Hero(Me, 0, 0));
            RampartSnapshot Seam(int x, Team team) => new RampartSnapshot(team, new Vec2(x, 0), FakeServer.Way(new Vec2(1, 0)), 5_000, 500, 4_037, 4_112);
            foreach (var (x, team, isDanger) in new[] { (800, Team.Red, true), (800, Team.Blue, false), (1_600, Team.Red, false) })
            {
                Begin(FakeServer.Hero(Me, 0, 0));
                server.Ramparts = new[] { Seam(x, team) };
                Play(4_020, 4_060);
                CollectionAssert.AreEqual(isDanger ? new[] { "danger_aimed" } : new string[0], Signs(), $"{x} {team}");
            }
        }

        [Test]
        public void A_wall_that_stands_already_is_no_danger()
        {
            Begin(FakeServer.Hero(Me, 0, 0));
            server.Ramparts = new[] { new RampartSnapshot(Team.Red, new Vec2(800, 0), FakeServer.Way(new Vec2(1, 0)), 5_000, 500, 4_013, 4_112) };
            Play(4_020, 4_060);
            CollectionAssert.IsEmpty(Signs());
        }

        // ---- a gate, and my own health --------------------------------------------------------------------------------------------------------------------

        private void GateAims(int tick, int target)
        {
            UnitSnapshot gate = FakeServer.Units().Units.Single(u => u.Id == RedUpperGate);
            server.Match = FakeServer.Units(others: new UnitSnapshot(RedUpperGate, UnitKind.Gate, Team.Red, gate.Position, gate.Facing, gate.Hp, target == 0 ? (UnitAttack?)null : new UnitAttack(target, tick + 9)));
        }

        [TestCase(Most, "danger_gate")]
        [TestCase(280, "danger_deadly")]
        public void A_gate_that_turns_on_me_is_heard_once(int health, string sign)
        {
            Vec2 gate = FakeServer.Units().Units.Single(u => u.Id == RedUpperGate).Position;
            Begin(FakeServer.Hero(Me, gate.X - 6_000, gate.Y, hp: health));
            // First a minion of ours, then me, three shots.
            Play(4_012, 4_130, tick => GateAims(tick, tick % 30 >= 20 ? 0 : tick < 4_050 ? 2 : Me));
            CollectionAssert.AreEqual(new[] { sign }, Signs());
            // It takes somebody else, and then me again.
            Play(4_132, 4_150, tick => GateAims(tick, 2));
            Play(4_152, 4_160, tick => GateAims(tick, Me));
            CollectionAssert.AreEqual(new[] { sign, sign }, Signs());
        }

        [Test]
        public void Little_health_is_said_once_until_there_is_enough_again()
        {
            Begin(FakeServer.Hero(Me, 0, 0));
            int tick = 4_012;
            foreach (int health in new[] { 400, 310, 290, 200, 310, 290, 500, 290 })
            {
                Put(FakeServer.Hero(Me, 0, 0, hp: health));
                Play(tick, tick + 6);
                tick += 8;
            }
            CollectionAssert.AreEqual(new[] { "low_health", "low_health" }, Signs());
            // The dead are in no danger.
            Put(FakeServer.Hero(Me, 0, 0, hp: 0), FakeServer.Hero(Foe, 8_000, 0, faceX: -1));
            AudioSource.Played.Clear();
            Play(tick, tick + 40, t => Ultimate(t, at: tick + 10));
            CollectionAssert.IsEmpty(Signs());
        }

        /// <summary>In the thickest fight there is a voice for it, and the great blows do not push it down.</summary>
        [Test]
        public void A_danger_is_above_the_fight()
        {
            var player = new SoundPlayer(new GameObject("Test").transform);
            player.Update(1, 1 / 60.0);
            foreach (Sound great in new[] { Sound.RKick, Sound.RHit, Sound.QLast, Sound.Perfect })
                for (int i = 0; i < 3; i++) player.Play(great);
            player.Update(1.001, 1 / 60.0);
            Assert.AreEqual(SoundTable.AtOnce, player.Count);
            AudioSource.Played.Clear();
            player.Play(Sound.DangerGate);
            player.Update(1.05, 1 / 60.0);
            Assert.AreEqual(Math.Pow(10, SoundTable.Sounds[(int)Sound.DangerGate].Volume / 20), The("danger_gate").Source.volume, 0.001);
        }

        // ---- a crit, an item ------------------------------------------------------------------------------------------------------------------------------------

        [TestCase(true)]
        [TestCase(false)]
        public void A_crit_bites_on_top_of_its_blow(bool hasBody)
        {
            if (hasBody) screen.ShowBodiesOf(HeroView.IsJinwoo);
            Begin(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 1_500, 0));
            screen.Sounds.IsCrit = e => e.Kind == SimEventKind.Damage && e.Amount == 200;
            Play(4_012, 4_060, tick =>
            {
                if (tick == 4_020) server.Happen(tick, 50, Me, Foe, SimEventKind.Damage, 100);
                if (tick == 4_040) server.Happen(tick, 51, Me, Foe, SimEventKind.Damage, 200);
            });
            CollectionAssert.AreEqual(new[] { "basic_hit", "basic_hit", "crit" }, Heard());
            Assert.AreEqual(AudioSource.Played[1].At, The("crit").At);
        }

        [Test]
        public void An_item_that_works_has_a_sign_and_none_from_the_fog()
        {
            Begin(FakeServer.Hero(Me, 0, 0));
            six = six.Where(h => h.EntityId != Foe).ToArray();
            Play(4_012, 4_020);
            screen.Sounds.Worked(Foe);
            Engine.Frame();
            CollectionAssert.IsEmpty(Heard());
            screen.Sounds.Worked(Me);
            Engine.Frame();
            CollectionAssert.AreEqual(new[] { "item_sign" }, Heard());
        }

        // ---- the clock ------------------------------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void The_first_wave_has_a_horn_and_the_second_has_none()
        {
            AudioSource.Played.Clear();
            Join();
            Play(0, 40);
            CollectionAssert.AreEqual(new[] { "horn_wave" }, Heard());
            Play(740, 760);
            CollectionAssert.AreEqual(new[] { "horn_wave" }, Heard());
            // Whoever comes back in the middle hears nothing of it.
            Begin();
            CollectionAssert.IsEmpty(Heard());
        }

        [Test]
        public void Rams_and_overtime_are_said()
        {
            int rams = 10 * 60 * Simulation.TicksPerSecond;
            Assert.AreEqual(1, WaveSchedule.At(rams)?.Rams);
            AudioSource.Played.Clear();
            Join();
            Play(rams - 10, rams + 10);
            CollectionAssert.AreEqual(new[] { "horn_rams" }, Heard());
            // The wave after it has none, but the Smith sends one. It is gone from the snapshot when it leaves.
            int next = rams + 25 * Simulation.TicksPerSecond;
            Assert.AreEqual(0, WaveSchedule.At(next)?.Rams);
            Play(next - 10, next + 10, tick => server.Smith = tick < next ? Smith(blue: new SmithRamsSnapshot(SmithLane.Upper, next, 1), isHere: false) : null);
            CollectionAssert.AreEqual(new[] { "horn_rams", "horn_rams" }, Heard());
            Play(MatchClock.OvertimeTick - 6, MatchClock.OvertimeTick + 10);
            CollectionAssert.AreEqual(new[] { "horn_rams", "horn_rams", "overtime" }, Heard());
        }

        [Test]
        public void The_way_home_is_heard()
        {
            Begin(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 5_000, 0));
            Play(4_012, 4_060, tick =>
            {
                if (tick == 4_020) server.Announce(tick, MatchEventKind.RecallStarted, Me, amount: 4_170);
                if (tick == 4_030) server.Announce(tick, MatchEventKind.RecallEnded, Me, amount: 0);
                if (tick == 4_040) server.Announce(tick, MatchEventKind.RecallStarted, Foe, amount: 4_190);
                if (tick == 4_050) server.Announce(tick, MatchEventKind.RecallEnded, Me, amount: 1);
            });
            CollectionAssert.AreEqual(new[] { "recall", "recall_broken", "recall", "recall_home" }, Heard());
            Assert.Greater(AudioSource.Played[2].Side, 0.05f, "he stands there");

            // Of one who is not in sight nothing is heard, even if a word of it should come.
            six = six.Where(h => h.EntityId != Foe).ToArray();
            Play(4_062, 4_070);
            AudioSource.Played.Clear();
            Play(4_072, 4_080, tick => { if (tick == 4_074) server.Announce(tick, MatchEventKind.RecallStarted, Foe, amount: 4_224); });
            CollectionAssert.IsEmpty(Heard());
        }

        [Test]
        public void A_ping_of_ours_is_heard_once()
        {
            Begin(FakeServer.Hero(Me, 0, 0));
            SmithClaimSnapshot Claim(int hero, SmithLane? lane) => new SmithClaimSnapshot(hero, 4_010, lane);
            Play(4_012, 4_060, tick => server.Smith = Smith(2, claims: tick < 4_020 ? new[] { Claim(Friend, null) } : tick < 4_030 ? new[] { Claim(Friend, SmithLane.Upper) }
                : tick < 4_040 ? new[] { Claim(Friend, SmithLane.Lower) } : new[] { Claim(Friend, SmithLane.Lower), Claim(Foe, SmithLane.Upper) }));
            CollectionAssert.AreEqual(new[] { "ping", "ping" }, Heard());
        }

        /// <summary>New memory in every frame would make the game stutter.</summary>
        [Test]
        public void Watching_for_danger_makes_nothing_new()
        {
            Begin(FakeServer.Hero(Me, 0, 0, hp: 200), FakeServer.Hero(Foe, 8_000, 0, faceX: -1), FakeServer.Hero(FoeKite, 0, 8_000, faceX: 0, faceY: -1));
            server.Ramparts = new[] { new RampartSnapshot(Team.Red, new Vec2(800, 0), FakeServer.Way(new Vec2(1, 0)), 5_000, 500, 4_060, 4_112) };
            server.Smith = Smith(2, claims: new SmithClaimSnapshot(Friend, 4_010, SmithLane.Upper));
            Play(4_012, 4_030, tick =>
            {
                GateAims(tick, Me);
                Ultimate(tick, Foe, 4_022);
                if (tick == 4_022) server.Happen(tick, 51, FoeKite, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
            });
            Assert.GreaterOrEqual(Signs().Length, 4);
            Assert.Greater(screen.Session.Casts.Casts.Count, 0);
            var book = new SoundBook(new SoundPlayer(new GameObject("Test").transform));
            List<HeroPose> poses = screen.Poses.ToList();
            double seconds = 0;
            for (int i = 0; i < 400; i++) book.Follow(screen.Session, null, poses, screen.Match, seconds += 1 / 60.0, 1 / 60.0);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) book.Follow(screen.Session, null, poses, screen.Match, seconds += 1 / 60.0, 1 / 60.0);
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, bytes);
        }
    }
}
