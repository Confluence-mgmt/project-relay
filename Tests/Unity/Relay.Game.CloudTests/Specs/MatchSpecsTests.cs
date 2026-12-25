using System;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game.Tests
{
    /// <summary>T-130, only in the cloud: the window for the specs reads a real match, from packets and nothing else.</summary>
    public class MatchSpecsTests
    {
        private const int SpecOpen = 3_600, SpecEnd = 4_050, UpgradeOpen = 10_800, UpgradeEnd = 11_250;
        private static readonly ChoiceNode Left = new ChoiceNode(ChoiceSide.Left), Right = new ChoiceNode(ChoiceSide.Right);

        private FakeServer server;
        private DuelSession session;
        private MatchSpecs specs;
        private long now;

        [SetUp]
        public void Join()
        {
            server = new FakeServer { Match = FakeServer.Units() };
            session = new DuelSession(() => server, FakeServer.MatchId, 0, _ => true, DuelRules.Of(false));
            specs = new MatchSpecs(() => session.Client);
            session.Update(now = 0);
            server.GiveSeat(0, FakeServer.Three());
        }

        [TearDown]
        public void Leave() => session.Dispose();

        private void See(int tick, params ChoiceNode?[] nodes)
        {
            MatchSnapshot units = FakeServer.Units();
            server.Match = new MatchSnapshot(0, units.Phase, units.Timers, units.Returns, units.Units, specs: Enumerable.Range(0, 6).Select(seat => new SpecSnapshot(seat, seat < nodes.Length ? nodes[seat] : null)).ToArray());
            server.Show(tick, FakeServer.Six(FakeServer.Hero(1, 0, 0)));
            for (int i = 0; i < 4; i++) session.Update(now += 17);
        }

        [Test]
        public void Offered_picked_and_gone()
        {
            Assert.IsNull(specs.Offer);
            See(SpecOpen - 2);
            Assert.IsNull(specs.Offer);
            See(SpecOpen);
            SpecOffer offer = specs.Offer.Value;
            Assert.AreEqual((SpecId.IronBody, SpecId.KillingBlow, SpecEnd - SpecOpen, (ChoiceSide?)null), (offer.Left.Spec, offer.Right.Spec, offer.TicksLeft, offer.Picked));
            specs.Pick(ChoiceSide.Right);
            Assert.IsNull(specs.Offer.Value.Picked); // only the server's answer counts
            See(SpecOpen + 10, Right);
            Assert.AreEqual(ChoiceSide.Right, specs.Offer.Value.Picked);
            specs.Pick(ChoiceSide.Left); // it is final
            See(SpecEnd, Right, Left);
            Assert.IsNull(specs.Offer);

            See(UpgradeOpen, Right, Left);
            offer = specs.Offer.Value;
            Assert.AreEqual((UpgradeId.NoEscape, UpgradeId.Next, (ChoiceSide?)null), (offer.Left.Upgrade, offer.Right.Upgrade, offer.Picked));
            specs.Pick(ChoiceSide.Left);
            See(UpgradeOpen + 4, new ChoiceNode(ChoiceSide.Right, ChoiceSide.Left));
            Assert.AreEqual(ChoiceSide.Left, specs.Offer.Value.Picked);
            See(UpgradeEnd, new ChoiceNode(ChoiceSide.Right, ChoiceSide.Left));
            Assert.IsNull(specs.Offer);
            CollectionAssert.AreEqual(new[] { (Verb.Choose, 2), (Verb.Choose, 3) }, server.Orders.Select(o => (o.Verb, o.TargetId)));
        }

        [Test]
        public void Answers_are_kept()
        {
            See(SpecEnd, Right, Left, null, null, Right);
            Assert.AreEqual(new[] { SpecId.KillingBlow, SpecId.Warrior, SpecId.None, SpecId.None, SpecId.Vanguard, SpecId.None }, Enumerable.Range(0, 6).Select(i => specs.Of(i).Spec).ToArray());
            Assert.AreEqual(default(HeroSpec), specs.Of(-1));
            for (int i = 0; i < 6; i++) specs.Of(i);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1_000; i++) specs.Of(i % 6);
            Assert.LessOrEqual(GC.GetAllocatedBytesForCurrentThread() - before, 64); // for a thousand of them
            See(UpgradeEnd, new ChoiceNode(ChoiceSide.Right, ChoiceSide.Left), Left);
            Assert.AreEqual(UpgradeId.NoEscape, specs.Of(0).Upgrade);
        }

        [Test]
        public void The_keys_belong_to_F_from_its_press_on()
        {
            See(SpecOpen);
            Assert.IsFalse(specs.AreKeysTaken);
            session.Client.Claim();
            session.Update(now += 17); // it leaves
            Assert.IsTrue(specs.AreKeysTaken);
            See(SpecOpen + 2); // no Smith is there
            Assert.IsFalse(specs.AreKeysTaken);
        }

        [Test]
        public void A_fight_death_and_the_end()
        {
            See(SpecOpen);
            Assert.IsFalse(specs.IsFighting || specs.IsDead || specs.IsOver);
            void Hit(int source, int target)
            {
                server.Happen(SpecOpen, 1, source, target, SimEventKind.Damage, 10);
                See(SpecOpen + 2);
                while (session.Client.State.TryTakeEvent(out var happened)) specs.Hear(happened);
            }
            Hit(2, 4);
            Hit(1, 101);
            Assert.IsFalse(specs.IsFighting);
            Hit(4, 1);
            Assert.IsTrue(specs.IsFighting);
            See(SpecOpen + 40);
            Assert.IsFalse(specs.IsFighting);

            server.Finish(MatchOutcome.BlueWins, SpecOpen + 50);
            session.Update(now += 17);
            Assert.IsTrue(specs.IsOver);
            Assert.IsNull(specs.Offer);
        }
    }
}
