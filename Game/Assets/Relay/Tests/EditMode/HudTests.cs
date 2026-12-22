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
            using var session = new DuelSession(() => server, FakeServer.MatchId, 0, _ => true);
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
            HeroBar.Read(new SnapshotMessage(14, 0, new[] { FakeServer.Hero(Foe, 0, 0, hp: 5) }), bars);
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

        [Test]
        public void The_winner_is_who_the_server_says()
        {
            var blue = new FinishMessage(1, MatchOutcome.BlueWins, FinishReason.HeroDefeated, 1_950, 1);
            Assert.AreEqual("BLUE WINS", DuelText.Winner(blue));
            StringAssert.StartsWith("You won", DuelText.Ending(blue, Team.Blue));
            StringAssert.StartsWith("You lost", DuelText.Ending(blue, Team.Red));
            StringAssert.Contains("01:05", DuelText.Ending(blue, Team.Red));
            var red = new FinishMessage(1, MatchOutcome.RedWins, FinishReason.HeroDefeated, 1, 1);
            Assert.AreEqual("RED WINS", DuelText.Winner(red));
            StringAssert.StartsWith("You won", DuelText.Ending(red, Team.Red));
        }
    }
}
