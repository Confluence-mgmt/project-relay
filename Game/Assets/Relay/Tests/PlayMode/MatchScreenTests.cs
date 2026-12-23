using System.Collections;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Relay.Game.Tests
{
    /// <summary>A whole match in the real Boot scene, against a server that the test plays. Any error in the log fails it.</summary>
    public class MatchScreenTests
    {
        private const int Me = 1, Foe = 4, Shell = 22, Ember = 23, RedUpperGate = 15;

        private DuelScreen screen;
        private FakeServer server;

        private IEnumerator Open()
        {
            yield return SceneManager.LoadSceneAsync("Boot");
            yield return null;
            screen = Object.FindAnyObjectByType<DuelScreen>();
            server = new FakeServer();
            screen.Join(() => server, 0);
            server.GiveSeat(0);
        }

        /// <summary>Every kind of unit and picture once: all minions, all camps, windups, shots, a slam, deaths, a camp on its way home, a gate that falls.</summary>
        [UnityTest]
        public IEnumerator Units_and_attacks()
        {
            yield return Open();
            UnitSnapshot fallen = new UnitSnapshot(RedUpperGate, UnitKind.Gate, Team.Red, new Vec2(46_000, 26_000), Direction.From(new Vec2(-1, 0)), 0);
            for (int tick = 2; tick <= 80; tick += 2)
            {
                int blow = tick <= 20 ? 20 : 50;
                UnitAttack? on(int target) => tick <= blow ? new UnitAttack(target, blow) : (UnitAttack?)null;
                var units = new[]
                {
                    FakeServer.Camp(21, -3_000, 3_000, tick < 40 ? CampMode.Fighting : CampMode.Returning),
                    FakeServer.Camp(Shell, 0, 4_000, CampMode.Fighting, attack: on(EntityIds.None)),
                    FakeServer.Camp(Ember, 4_000, 4_000, CampMode.Fighting),
                    FakeServer.Minion(101, Team.Red, 3_000, 0, attack: on(Me)),
                    FakeServer.Minion(102, Team.Red, 5_000, 1_000, UnitKind.RangedMinion, attack: on(Me)),
                    FakeServer.Minion(103, Team.Blue, 2_000, -1_000, UnitKind.SiegeRam, hp: tick < 60 ? 300 : 0),
                };
                server.Match = FakeServer.Units(others: tick < 50 ? units : units.Append(fallen).ToArray());
                HeroSnapshot[] heroes = FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 6_000, -2_000));
                if (tick % 20 == 2) server.Show(tick, heroes);
                else server.ShowChanges(tick, heroes);
                if (tick == 10) server.Happen(tick, 1, Ember, Me, SimEventKind.AttackStarted);
                yield return null;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1f);

            Assert.AreEqual(ClientStatus.Playing, screen.Session.Client.Status);
            Assert.AreEqual(12, screen.Match.Units.Count);
            Assert.IsTrue(DrawnUnits.TryFind(screen.Match.Units, 103, out UnitPose dead));
            Assert.IsFalse(dead.IsAlive);
            Assert.Less(screen.Match.Fights.SinceBlow(101, 90), 60, "it struck");
            Assert.IsFalse(screen.transform.Find("Gate RedUpper").gameObject.activeSelf);
            Assert.IsTrue(screen.transform.Find("Gate RedLower").gameObject.activeSelf);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator What_the_match_says()
        {
            yield return Open();
            var timers = new[]
            {
                new CampTimerSnapshot(21, CampTimerKind.Standing, 0), new CampTimerSnapshot(22, CampTimerKind.Returns, 1_830), new CampTimerSnapshot(23, CampTimerKind.Unknown, 0),
                new CampTimerSnapshot(24, CampTimerKind.Over, 0),
            };
            server.Match = FakeServer.Units(280, timers, new[] { new HeroReturn(Me, 1_110), new HeroReturn(Foe, 1_020) });
            server.Show(900, FakeServer.Six(FakeServer.Hero(Me, 0, 0, hp: 0), FakeServer.Hero(Foe, 0, 0, hp: 0)));
            server.Announce(898, MatchEventKind.HeroFell, Foe, amount: 1_020);
            server.Announce(899, MatchEventKind.HeroFell, Me, amount: 1_110);
            server.Announce(899, MatchEventKind.GoldEarned, Me, Foe, 120);
            yield return null;
            yield return null;
            MatchPanel panel = screen.Match.Panel;
            Assert.AreEqual((900, 280, 120, 7), (panel.Tick, panel.Gold, panel.Gain, panel.OwnReturn));
            CollectionAssert.AreEqual(new[] { "RED 1 has fallen, back in 5 s", "YOU have fallen, back in 8 s" }, panel.News.Select(n => n.Text));
            CollectionAssert.AreEqual(new[] { CampTimerKind.Standing, CampTimerKind.Returns, CampTimerKind.Unknown, CampTimerKind.Over }, panel.Timers.Select(t => t.Kind));

            // He is back at the fountain at once and does not glide over the map.
            server.Match = FakeServer.Units(280, timers);
            server.Show(902, FakeServer.Six(FakeServer.Hero(Me, -68_000, 2_000)));
            yield return null;
            Assert.IsNull(panel.OwnReturn);
            Assert.IsTrue(Interpolation.TryFind(screen.Poses, Me, out HeroPose me));
            Assert.AreEqual(-68f, me.Position.X, 0.01f);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
