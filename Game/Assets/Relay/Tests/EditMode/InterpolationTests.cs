using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game.Tests
{
    public class InterpolationTests
    {
        private const int Foe = 4;
        private const int MmPerTick = 180;

        private readonly List<HeroPose> poses = new List<HeroPose>();

        private static SnapshotMessage Walk(int tick) => FakeServer.View(tick, FakeServer.Six(FakeServer.Hero(Foe, tick * MmPerTick, 0)));

        /// <summary>A hero that walks evenly on the server, seen at 60 pictures a second, with uneven arrival and one lost snapshot.</summary>
        [Test]
        public void Two_snapshots_behind()
        {
            Assert.AreEqual(4, ServerClock.DelayTicks);
            var clock = new ServerClock();
            var recent = new List<SnapshotMessage>();
            double? last = null;
            int sent = 0;
            for (int frame = 0; frame < 300; frame++)
            {
                double seconds = frame / 60.0;
                // Every second tick, and each up to 10 ms late.
                while ((sent + 2) / 30.0 + sent % 3 * 0.005 <= seconds)
                {
                    sent += 2;
                    if (sent == 100) continue; // lost
                    recent.Add(Walk(sent));
                    if (recent.Count > 8) recent.RemoveAt(0);
                }
                if (recent.Count == 0) continue;

                clock.Advance(1 / 60.0, recent.Last().Tick);
                Interpolation.At(recent, clock.Shown, poses);
                Assert.IsTrue(Interpolation.TryFind(poses, Foe, out HeroPose foe));
                double shownTick = foe.Position.X * 1000 / MmPerTick;
                Assert.LessOrEqual(shownTick, recent.Last().Tick + 0.01, "It never guesses.");
                if (frame < 60) continue;

                // Two snapshots behind the server, half a snapshot more or less.
                Assert.AreEqual(4, seconds * 30 - shownTick, 1, $"frame {frame}");
                // Half a tick for each picture, never a jump and never a stop.
                if (last.HasValue) Assert.AreEqual(0.5, shownTick - last.Value, 0.15, $"frame {frame}");
                last = shownTick;
            }
        }

        [Test]
        public void Between_two_snapshots_it_is_in_between()
        {
            var recent = new[] { Walk(10), Walk(12), Walk(16) };
            foreach (var (tick, expected) in new[] { (5.0, 10.0), (10.0, 10.0), (11.0, 11.0), (12.5, 12.5), (15.0, 15.0), (16.0, 16.0), (30.0, 16.0) })
            {
                Interpolation.At(recent, tick, poses);
                Assert.IsTrue(Interpolation.TryFind(poses, Foe, out HeroPose foe));
                Assert.AreEqual(expected * MmPerTick / 1000, foe.Position.X, 0.001, $"tick {tick}");
            }
        }

        /// <summary>The server may leave a hero out. Then nothing is drawn, nobody else takes his place, and nothing breaks.</summary>
        [Test]
        public void A_hero_that_is_not_sent_is_not_drawn()
        {
            HeroSnapshot me = FakeServer.Hero(1, 0, 0), foe = FakeServer.Hero(Foe, 9_000, 0);
            var recent = new[]
            {
                FakeServer.View(10, me, foe),
                FakeServer.View(12, me),
                FakeServer.View(14, foe, me),
                FakeServer.View(16),
            };
            foreach (var (tick, isMe, isFoe) in new[] { (11.0, true, true), (12.0, true, false), (13.9, true, false), (14.0, true, true), (16.0, false, false) })
            {
                Interpolation.At(recent, tick, poses);
                Assert.AreEqual(isMe, Interpolation.TryFind(poses, 1, out HeroPose own), $"me on {tick}");
                Assert.AreEqual(isFoe, Interpolation.TryFind(poses, Foe, out HeroPose other), $"foe on {tick}");
                if (isMe) Assert.AreEqual(0f, own.Position.X);
                if (isFoe) Assert.AreEqual(9f, other.Position.X, 0.001f);
            }
            Interpolation.At(Array.Empty<SnapshotMessage>(), 5, poses);
            Assert.IsEmpty(poses);
        }

        /// <summary>
        /// Hidden enemies are missing from a snapshot, or named as gone in a delta. The picture has him no longer than the server
        /// says, and when he steps out somewhere else he is there at once, also when the snapshots in between were lost.
        /// </summary>
        [Test]
        public void Gone_means_gone()
        {
            var server = new FakeServer();
            var client = new MatchClient(server, FakeServer.MatchId, 0);
            HeroSnapshot me = FakeServer.Hero(1, 0, 0);
            server.GiveSeat(0);
            server.Show(10, me, FakeServer.Hero(Foe, 5_000, 0));
            server.ShowChanges(12, me);
            server.ShowChanges(14, me);
            server.ShowChanges(16, me, FakeServer.Hero(Foe, 30_000, 9_000));
            server.ShowChanges(18, me, FakeServer.Hero(Foe, 30_300, 9_000));
            // Here some are lost in which he was hidden again.
            server.ShowChanges(26, me, FakeServer.Hero(Foe, -20_000, 0));
            client.Update(0);
            Assert.IsNull(client.State.Recent[1].Find(Foe), "The delta said that he is gone.");

            for (double tick = 10; tick < 27; tick += 0.25)
            {
                Interpolation.At(client.State.Recent, tick, poses);
                bool isThere = Interpolation.TryFind(poses, Foe, out HeroPose foe);
                Assert.AreEqual(tick < 12 || tick >= 16, isThere, $"tick {tick}");
                if (!isThere) continue;
                // Only between 16 and 18 did he walk. Never on the way from one place to the next.
                double expected = tick < 12 ? 5 : tick < 18 ? 30 + (tick - 16) * 0.15 : tick < 26 ? 30.3 : -20;
                Assert.AreEqual(expected, foe.Position.X, 0.001, $"tick {tick}");
            }
        }

        /// <summary>The same place for body, camera and casts. T-030 puts the predicted one in here.</summary>
        [Test]
        public void The_own_hero_is_drawn_once()
        {
            var server = new FakeServer();
            var client = new MatchClient(server, FakeServer.MatchId, 3);
            server.GiveSeat(3);
            server.Show(10, FakeServer.Six(FakeServer.Hero(Foe, 5_000, 0)));
            client.Update(0);
            var clock = new ServerClock();
            clock.Advance(0, 10);
            DrawnHeroes.At(client, clock, poses);
            Assert.AreEqual(6, poses.Count);
            Assert.AreEqual(5f, poses.Single(p => p.EntityId == client.HeroId).Position.X);
        }

        [Test]
        public void The_clock_waits_on_tick_0()
        {
            var clock = new ServerClock();
            for (int i = 0; i < 600; i++) clock.Advance(1 / 60.0, 0);
            Assert.AreEqual(0, clock.Now);
            // And it does not run away when the server is gone.
            for (int i = 0; i < 600; i++) clock.Advance(1 / 60.0, 2);
            Assert.LessOrEqual(clock.Now, 8);
        }

        [Test]
        public void An_about_turn_has_a_direction_at_every_moment()
        {
            var recent = new[]
            {
                FakeServer.View(2, FakeServer.Hero(Foe, 0, 0, faceX: 1)),
                FakeServer.View(4, FakeServer.Hero(Foe, 0, 0, faceX: -1)),
            };
            for (double tick = 2; tick <= 4; tick += 0.1)
            {
                Interpolation.At(recent, tick, poses);
                Assert.AreEqual(1f, poses.Single().Facing.Length, 0.001f);
            }
        }
    }
}
