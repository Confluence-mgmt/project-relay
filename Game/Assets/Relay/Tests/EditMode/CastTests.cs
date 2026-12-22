using System.Linq;
using NUnit.Framework;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game.Tests
{
    public class CastTests
    {
        private const int Me = 1, Foe = 4;

        private static SnapshotMessage View(int tick, int faceX = 1, int faceY = 0) =>
            new SnapshotMessage(tick, 0, new[] { FakeServer.Hero(Me, 0, 0, faceX: faceX, faceY: faceY), FakeServer.Hero(Foe, 5_000, 0) });

        private static CombatEventMessage Event(int tick, int castId, int source, int target, SimEventKind kind, int amount = 0, bool isLethal = false) =>
            new CombatEventMessage(tick, 1, castId, source, target, kind, amount, isLethal ? SimEventFlags.Lethal : SimEventFlags.None);

        [Test]
        public void A_cast_shows_until_it_is_over()
        {
            foreach (AbilitySlot slot in new[] { AbilitySlot.Q, AbilitySlot.W, AbilitySlot.E, AbilitySlot.R })
            {
                var book = new CastBook(_ => true);
                book.Hear(Event(100, 5, Me, 0, SimEventKind.CastStarted, (int)slot), View(100));
                book.Update(View(100), 100);
                Assert.AreEqual(slot, book.Casts.Single().Slot);
                int end = 100 + CastBook.ShownTicks(slot);
                book.Update(View(end - 1), end - 0.5);
                Assert.AreEqual(1, book.Casts.Count, $"{slot}");
                book.Update(View(end), end);
                Assert.IsEmpty(book.Casts, $"{slot}");
            }
        }

        [Test]
        public void A_guard_keeps_its_direction_when_the_hero_turns()
        {
            var book = new CastBook(_ => true);
            // The event is here before the snapshot that knows about the turn.
            book.Hear(Event(100, 5, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W), View(100, 1, 0));
            book.Update(View(102, 0, 1), 101);
            Assert.AreEqual(1f, book.Casts.Single().Facing.Y, 0.001f);
            book.Update(View(104, -1, 0), 103);
            Assert.AreEqual(1f, book.Casts.Single().Facing.Y, 0.001f);
        }

        [Test]
        public void A_stun_ends_a_cast_and_a_cancel_a_windup()
        {
            var book = new CastBook(_ => true);
            book.Hear(Event(100, 5, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q), View(100));
            book.Hear(Event(100, 6, Foe, Me, SimEventKind.AttackStarted), View(100));
            Assert.AreEqual(106, book.Windups.Single().ReleaseTick);
            book.Hear(Event(104, 5, Me, 0, SimEventKind.CastCancelled, (int)AbilitySlot.Q), View(104));
            book.Hear(Event(104, 6, Foe, Me, SimEventKind.AttackCancelled), View(104));
            Assert.IsEmpty(book.Casts);
            Assert.IsEmpty(book.Windups);
        }

        /// <summary>The server sends no cancel for a hero that is killed while it winds up.</summary>
        [Test]
        public void Death_ends_windup_and_cast_but_not_the_dragon()
        {
            foreach (SimEventKind kind in new[] { SimEventKind.Damage, SimEventKind.Executed })
            {
                var book = new CastBook(_ => true);
                book.Hear(Event(90, 4, Foe, 0, SimEventKind.CastReleased, (int)AbilitySlot.R), View(90));
                book.Hear(Event(91, 5, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q), View(91));
                book.Hear(Event(92, 6, Foe, Me, SimEventKind.AttackStarted), View(92));
                book.Hear(Event(93, 7, Me, Foe, SimEventKind.AttackStarted), View(93));
                book.Hear(Event(94, 8, Me, Foe, kind, 50, isLethal: true), View(94));
                Assert.AreEqual(Me, book.Windups.Single().SourceId);
                Assert.IsEmpty(book.Casts);
                Assert.AreEqual(1, book.Shots.Count);
            }
        }

        [Test]
        public void The_dragon_flies_as_the_rules_say_and_ends_where_the_server_says()
        {
            var book = new CastBook(_ => true);
            book.Hear(Event(127, 5, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R), View(126));
            ShotShow shot = book.Shots.Single();
            Assert.AreEqual(18f, shot.PositionAt(157).X, 0.001f);
            Assert.AreEqual(127 + 25, shot.EndTick, 0.01, "15 m at 18 m/s");
            book.Hear(Event(133, 5, Me, Foe, SimEventKind.Blocked, 300), View(132));
            Assert.AreEqual(134, shot.EndTick);
            Assert.AreEqual("BLOCKED 300", book.Notes.Single().Text);

            // Its picture stops at a wall.
            book = new CastBook(place => place.X < 6f);
            book.Hear(Event(127, 5, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R), View(126));
            Assert.AreEqual(127 + 10, book.Shots.Single().EndTick, 0.2);
        }

        [Test]
        public void A_caster_that_is_not_seen_is_not_drawn()
        {
            var book = new CastBook(_ => true);
            var onlyMe = new SnapshotMessage(100, 0, new[] { FakeServer.Hero(Me, 0, 0) });
            foreach (SnapshotMessage view in new[] { null, onlyMe })
            {
                book.Hear(Event(100, 5, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.R), view);
                book.Hear(Event(127, 5, Foe, 0, SimEventKind.CastReleased, (int)AbilitySlot.R), view);
                book.Update(view, 127);
                Assert.IsEmpty(book.Casts);
                Assert.IsEmpty(book.Shots);
            }
        }
    }
}
