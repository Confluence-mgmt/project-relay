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
    public class HudTests
    {
        private const int Me = 1, Foe = 4;

        /// <summary>docs/MUST-HOLD.md, line 3. An event says that something hit. Only a snapshot says what HP is left.</summary>
        [Test]
        public void Hp_is_server_state()
        {
            var server = new FakeServer();
            using var session = new DuelSession(() => server, FakeServer.MatchId, 0, _ => true, null);
            var bars = new List<HeroBar>();
            server.GiveSeat(0);
            server.Show(10, FakeServer.Six());
            Assert.AreEqual(1_200, HpOf(Foe));

            // A blow that takes everything, as far as the event says.
            server.Happen(11, 7, Me, Foe, SimEventKind.Damage, 1_200, isLethal: true);
            Assert.AreEqual(1_200, HpOf(Foe));
            Assert.AreEqual("-1200", session.Casts.Notes.Single().Text);
            Assert.IsNull(session.Client.State.Result);

            // The number of the snapshot counts, whatever the events added up to.
            server.Show(12, FakeServer.Six(FakeServer.Hero(Foe, 5_000, 0, hp: 777)));
            Assert.AreEqual(777, HpOf(Foe));
            // An older one that comes late changes nothing.
            server.Show(11, FakeServer.Six());
            Assert.AreEqual(777, HpOf(Foe));

            // Nobody that the server did not tell about has a bar.
            HeroBar.Read(FakeServer.View(14, FakeServer.Hero(Foe, 0, 0, hp: 5)), bars);
            Assert.AreEqual(5, bars.Single().Hp);
            Assert.IsFalse(HeroBar.TryFind(bars, Me, out _));
            HeroBar.Read(null, bars);
            Assert.IsEmpty(bars);

            int HpOf(int id)
            {
                session.Update(0);
                while (session.Client.State.TryTakeEvent(out var e)) session.Casts.Hear(e, session.Client.State.Newest);
                HeroBar.Read(session.Client.State.Newest, bars);
                Assert.IsTrue(HeroBar.TryFind(bars, id, out var bar));
                Assert.AreEqual(1_200, bar.MaxHp);
                return bar.Hp;
            }
        }

        /// <summary>docs/MUST-HOLD.md, line 3. Pressing, casting and waiting change nothing: only what the server says about the hero does.</summary>
        [Test]
        public void Cooldowns_are_server_state()
        {
            var server = new FakeServer();
            using var session = new DuelSession(() => server, FakeServer.MatchId, 0, _ => true, null);
            OwnPanel panel = session.Own;
            server.GiveSeat(0);
            server.Show(100, FakeServer.Six());
            Look(100);
            Assert.AreEqual(4, panel.Buttons.Count);
            Assert.IsTrue(panel.Buttons.All(b => b.IsReady && !b.IsHeld && b.WaitSeconds == 0));
            Assert.AreEqual(2, panel.Buttons[(int)AbilitySlot.E].Charges);

            // The event of the cast is faster than the snapshot. It starts no cooldown.
            server.Happen(101, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            Look(101);
            Assert.IsTrue(panel.Buttons[(int)AbilitySlot.Q].IsReady);

            // Q runs, one Phantom Step is used, R waits for its level, and there are two shields, one of them over.
            server.Mine = FakeServer.Own(me =>
            {
                me.Cast = new ActiveCast(7, AbilitySlot.Q, 101, me.Facing);
                me.Abilities[(int)AbilitySlot.Q] = new AbilityState(0, 311, 101);
                me.Abilities[(int)AbilitySlot.E] = new AbilityState(1, 220, 99);
                me.Abilities[(int)AbilitySlot.R] = default;
                me.Shields = new[] { new Shield(70, 102), new Shield(150, 200) };
                me.DamageBuff = new DamageBuff(3_000, 252);
            });
            server.ShowChanges(102, FakeServer.Six());
            Look(102);
            SkillButton q = panel.Buttons[0], w = panel.Buttons[1], e = panel.Buttons[2], r = panel.Buttons[3];
            Assert.AreEqual((0, false, true, false), (q.Charges, q.IsReady, q.IsRunning, q.IsHeld));
            Assert.AreEqual(209 / 30.0, q.WaitSeconds, 0.001);
            Assert.AreEqual(209 / 210f, q.WaitPart, 0.001f);
            Assert.AreEqual("7", DuelText.Wait(q.WaitSeconds));
            Assert.IsTrue(w.IsReady && w.IsHeld, "Q is in the way.");
            Assert.AreEqual((1, 2, true), (e.Charges, e.MaxCharges, e.IsReady));
            Assert.AreEqual(118 / 30.0, e.ChargeSeconds, 0.001);
            Assert.IsTrue(r.IsLocked && !r.IsReady);
            Assert.AreEqual((0, 0d), (r.Charges, r.WaitSeconds), "No clock opens it.");
            Assert.AreEqual(150, panel.Shield);
            Assert.AreEqual("+30% DAMAGE 5", panel.Effects.Single());

            // The number runs on between two snapshots, but only a snapshot can say that it is over.
            Look(105);
            Assert.AreEqual(206 / 30.0, panel.Buttons[0].WaitSeconds, 0.001);
            Look(400);
            Assert.IsFalse(panel.Buttons[0].IsReady);
            Assert.AreEqual("0.1", DuelText.Wait(panel.Buttons[0].WaitSeconds));
            server.ShowChanges(311, FakeServer.Six());
            Look(311);
            Assert.IsTrue(panel.Buttons[0].IsReady, "A cast on this tick works.");

            // A stun holds everything, a root only E, and so does death.
            server.Mine = FakeServer.Own(me => me.Statuses = new[] { new Status(StatusKind.Root, Foe, 0, 330) });
            server.ShowChanges(312, FakeServer.Six());
            Look(312);
            CollectionAssert.AreEqual(new[] { false, false, true, false }, panel.Buttons.Select(b => b.IsHeld));
            Assert.AreEqual("ROOTED 0.6", panel.Effects.Single());
            server.Mine = FakeServer.Own(me => me.Statuses = new[] { new Status(StatusKind.Stun, Foe, 0, 330) });
            server.ShowChanges(314, FakeServer.Six());
            Look(314);
            Assert.IsTrue(panel.Buttons.All(b => b.IsHeld));
            server.Mine = FakeServer.Own();
            server.ShowChanges(332, FakeServer.Six(FakeServer.Hero(Me, 0, 0, hp: 0)));
            Look(332);
            Assert.IsTrue(!panel.IsAlive && panel.Buttons.All(b => b.IsHeld));

            void Look(double now)
            {
                session.Update(0);
                while (session.Client.State.TryTakeEvent(out var happened)) session.Casts.Hear(happened, session.Client.State.Newest);
                panel.Read(session.Client.State.Newest, session.Client.HeroId, now);
            }
        }

        [TestCase(0.02, "0.1")]
        [TestCase(0.5, "0.5")]
        [TestCase(1.0, "1.0")]
        [TestCase(1.01, "2")]
        [TestCase(7.0, "7")]
        [TestCase(59.5, "1:00")]
        [TestCase(88.2, "1:29")]
        public void Seconds_are_rounded_up(double seconds, string text) => Assert.AreEqual(text, DuelText.Wait(seconds));

        /// <summary>Ruling R38: players click all the time, and a click takes no skill away.</summary>
        [Test]
        public void A_waiting_skill_survives_clicks()
        {
            SnapshotMessage fine = Read(5), later = Read(6);
            var waiting = new WaitingSkill();
            Press();
            waiting.Order(Verb.Move, later, null, 0.1);
            waiting.Order(Verb.AttackTarget, later, null, 0.1);
            waiting.Order(Verb.Recall, later, null, 0.1);
            waiting.Refused(new OrderRefusedMessage(7, OrderRefusal.NoSuchTarget));
            waiting.Refused(new OrderRefusedMessage(5, OrderRefusal.Busy)); // about something from before
            waiting.Started(AbilitySlot.Q);
            waiting.Update(fine, Me, 0.2);
            Assert.AreEqual(AbilitySlot.W, waiting.Slot);

            waiting.Order(Verb.CastE, later, null, 0.2);
            Assert.AreEqual(AbilitySlot.E, waiting.Slot, "Another skill takes its place.");
            waiting.Started(AbilitySlot.E);
            Assert.IsNull(waiting.Slot);

            Press();
            waiting.Order(Verb.Stop, fine, null, 0);
            Assert.IsNull(waiting.Slot);
            Press();
            waiting.Order(Verb.Hold, fine, null, 0);
            Assert.IsNull(waiting.Slot);
            Press();
            waiting.Refused(new OrderRefusedMessage(6, OrderRefusal.Busy));
            Assert.IsNull(waiting.Slot);
            Press();
            waiting.Refused(new OrderRefusedMessage(6, OrderRefusal.NoRoom));
            Assert.IsNull(waiting.Slot, "A wall that has no room does not wait for any.");
            Press();
            waiting.Update(new SnapshotMessage(10, 0, FakeServer.Six(), FakeServer.Own(me => me.Statuses = new[] { new Status(StatusKind.Stun, Foe, 0, 20) })), Me, 0);
            Assert.IsNull(waiting.Slot);
            Press();
            waiting.Update(FakeServer.View(10, FakeServer.Six(FakeServer.Hero(Me, 0, 0, hp: 0))), Me, 0);
            Assert.IsNull(waiting.Slot);
            Press();
            waiting.Update(fine, Me, WaitingSkill.LongestSeconds + 0.1);
            Assert.IsNull(waiting.Slot, "No answer at all.");

            void Press()
            {
                waiting.Order(Verb.CastW, fine, null, 0);
                Assert.AreEqual(AbilitySlot.W, waiting.Slot);
            }

            SnapshotMessage Read(int lastSequence) => new SnapshotMessage(10, lastSequence, FakeServer.Six(), FakeServer.Own());
        }

        /// <summary>What the server refuses no sign may promise. Through his own cast it keeps a skill however long that takes, through all else for four ticks.</summary>
        [Test]
        public void Only_a_skill_that_can_come_is_waited_for()
        {
            const int now = 100;
            // Q runs until 107, or until 104.
            Assert.IsTrue(Waits(Verb.CastW, h => h.Cast = new ActiveCast(1, AbilitySlot.Q, 50, h.Facing)));
            Assert.IsTrue(Waits(Verb.CastW, h => h.Cast = new ActiveCast(1, AbilitySlot.Q, 99, h.Facing)));
            Assert.IsTrue(Waits(Verb.CastW, h => h.Cast = new ActiveCast(1, AbilitySlot.Q, 47, h.Facing)));
            Assert.IsTrue(Waits(Verb.CastW, h => { }), "ready");
            // On cooldown, also when it is nearly over: a charge that is not there is refused at once.
            Assert.IsFalse(Waits(Verb.CastQ, h => h.Abilities[0] = new AbilityState(0, 300, 90)));
            Assert.IsFalse(Waits(Verb.CastQ, h => h.Abilities[0] = new AbilityState(0, 102, 90)));
            // Behind a cast it is enough that the charge is back in time.
            Assert.IsTrue(Waits(Verb.CastW, h => { h.Cast = new ActiveCast(1, AbilitySlot.Q, 47, h.Facing); h.Abilities[1] = new AbilityState(0, 104, 0); }));
            Assert.IsFalse(Waits(Verb.CastW, h => { h.Cast = new ActiveCast(1, AbilitySlot.Q, 47, h.Facing); h.Abilities[1] = new AbilityState(0, 105, 0); }));
            // Between two Phantom Steps (ruling R20).
            Assert.IsFalse(Waits(Verb.CastE, h => h.Abilities[2] = new AbilityState(1, 300, 105)));
            Assert.IsTrue(Waits(Verb.CastE, h => h.Abilities[2] = new AbilityState(1, 300, 104)));
            // Not open yet is no waiting, also behind a cast.
            Assert.IsFalse(Waits(Verb.CastR, h => h.Abilities[3] = default));
            Assert.IsFalse(Waits(Verb.CastR, h => { h.Cast = new ActiveCast(1, AbilitySlot.Q, 47, h.Facing); h.Abilities[3] = default; }));
            // The end of a stun or a root (ruling R73).
            Assert.IsFalse(Waits(Verb.CastW, h => h.Statuses = new[] { new Status(StatusKind.Stun, Foe, 0, 105) }));
            Assert.IsTrue(Waits(Verb.CastW, h => h.Statuses = new[] { new Status(StatusKind.Stun, Foe, 0, 104) }));
            Assert.IsFalse(Waits(Verb.CastE, h => h.Statuses = new[] { new Status(StatusKind.Root, Foe, 0, 105) }));
            Assert.IsTrue(Waits(Verb.CastE, h => h.Statuses = new[] { new Status(StatusKind.Root, Foe, 0, 104) }));
            Assert.IsTrue(Waits(Verb.CastW, h => h.Statuses = new[] { new Status(StatusKind.Root, Foe, 0, 200) }), "A root holds only E.");

            // A skill that is refused takes nothing away, and its refusal is not about the one that waits.
            var both = new WaitingSkill();
            SnapshotMessage punching = new SnapshotMessage(now, 0, FakeServer.Six(), FakeServer.Own(h =>
            {
                h.Cast = new ActiveCast(1, AbilitySlot.Q, 99, h.Facing);
                h.Abilities[0] = new AbilityState(0, 300, 99);
            }));
            both.Order(Verb.CastE, punching, null, 0);
            both.Order(Verb.CastQ, punching, null, 0);
            Assert.AreEqual(AbilitySlot.E, both.Slot);
            both.Refused(new OrderRefusedMessage(2, OrderRefusal.NotReady));
            Assert.AreEqual(AbilitySlot.E, both.Slot);
            both.Refused(new OrderRefusedMessage(3, OrderRefusal.Disabled));
            Assert.IsNull(both.Slot);

            // A new stun takes away what waits for the end of the old one.
            var waiting = new WaitingSkill();
            waiting.Order(Verb.CastW, Stunned(104), null, 0);
            waiting.Update(Stunned(104), Me, 0);
            Assert.AreEqual(AbilitySlot.W, waiting.Slot);
            waiting.Update(Stunned(130), Me, 0);
            Assert.IsNull(waiting.Slot);

            bool Waits(Verb verb, Action<HeroState> state)
            {
                var pressed = new WaitingSkill();
                SnapshotMessage newest = new SnapshotMessage(now, 0, FakeServer.Six(), FakeServer.Own(state));
                pressed.Order(verb, newest, null, 0);
                pressed.Update(newest, Me, 0);
                return pressed.Slot.HasValue;
            }

            SnapshotMessage Stunned(int end) => new SnapshotMessage(now, 0, FakeServer.Six(), FakeServer.Own(h => h.Statuses = new[] { new Status(StatusKind.Stun, Foe, 0, end) }));
        }

        [Test]
        public void Everybody_has_a_name()
        {
            Assert.AreEqual("YOU", DuelText.NameOf(4, Team.Red, true));
            CollectionAssert.AreEqual(new[] { "BLUE 1", "BLUE 2", "BLUE 3", "RED 1", "RED 2", "RED 3" },
                FakeServer.Six().Select(h => DuelText.NameOf(h.EntityId, h.Team, false)));
        }

        [Test]
        public void The_winner_is_who_the_server_says()
        {
            var blue = new FinishMessage(1, MatchOutcome.BlueWins, FinishReason.HeroDefeated, 1_950, 1);
            Assert.AreEqual("BLUE WINS", DuelText.Winner(blue));
            Assert.AreEqual("VICTORY", DuelText.Title(blue, Team.Blue));
            Assert.AreEqual("DEFEAT", DuelText.Title(blue, Team.Red));
            StringAssert.Contains("01:05", DuelText.Ending(blue));
            var red = new FinishMessage(1, MatchOutcome.RedWins, FinishReason.HeroDefeated, 1, 1);
            Assert.AreEqual("RED WINS", DuelText.Winner(red));
            Assert.AreEqual("VICTORY", DuelText.Title(red, Team.Red));
            Assert.AreEqual("DEFEAT", DuelText.Title(red, Team.Blue));
        }
    }
}
