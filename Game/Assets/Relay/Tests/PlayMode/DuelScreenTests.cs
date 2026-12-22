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
    /// <summary>The whole screen in the real Boot scene, against a server that the test plays. Any error in the log fails it.</summary>
    public class DuelScreenTests
    {
        [UnityTest]
        public IEnumerator A_whole_fight_is_drawn()
        {
            yield return SceneManager.LoadSceneAsync("Boot");
            yield return null;
            var screen = Object.FindAnyObjectByType<DuelScreen>();
            Assert.IsNotNull(screen);
            Assert.IsNull(screen.Session, "Nobody chose a seat yet.");
            foreach (string part in new[] { "Ground", "Forest", "Walls", "Brush", "Pit", "Gate BlueUpper", "Gate RedLower", "Core 0", "Core 1" })
            {
                Transform found = screen.transform.Find(part);
                Assert.IsNotNull(found, part);
                Assert.IsNotNull(found.GetComponent<MeshRenderer>().sharedMaterial, part);
                Assert.Greater(found.GetComponent<MeshFilter>().sharedMesh.vertexCount, 0, part);
            }
            Assert.IsNotNull(Resources.Load<Shader>("RelayGlow"));
            Assert.IsTrue(Resources.Load<Shader>("RelayGlow").isSupported, "The shader of the casts does not compile.");

            var server = new FakeServer();
            screen.Join(() => server, 0);
            server.GiveSeat(0);
            const int me = 1, foe = 4;
            // Every kind of picture once: casts, blows, a block, a windup, a dragon, a death.
            for (int tick = 2; tick <= 120; tick += 2)
            {
                int hp = tick < 90 ? 900 : 0;
                server.Show(tick, FakeServer.Six(FakeServer.Hero(me, tick * 20, 0), FakeServer.Hero(foe, 9_000, 500, hp, faceX: -1)));
                if (tick == 4) server.Happen(tick, 1, me, 0, SimEventKind.CastStarted, (int)AbilitySlot.E);
                if (tick == 20) server.Happen(tick, 2, me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
                if (tick == 22) server.Happen(tick, 3, foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
                if (tick == 24) server.Happen(tick, 4, foe, me, SimEventKind.AttackStarted);
                if (tick == 30) server.Happen(tick, 4, foe, me, SimEventKind.Damage, 100);
                if (tick == 48) server.Happen(tick, 2, me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
                if (tick == 60) server.Happen(tick, 2, me, foe, SimEventKind.Blocked, 300);
                if (tick == 66) server.Happen(tick, 5, me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
                if (tick == 72) server.Happen(tick, 5, me, 0, SimEventKind.CastReleased, (int)AbilitySlot.Q);
                if (tick == 88) server.Happen(tick, 5, me, foe, SimEventKind.Damage, 900, isLethal: true);
                yield return null;
                yield return null;
            }
            // Until the picture has caught up with the last snapshot.
            yield return new WaitForSecondsRealtime(1.5f);

            Assert.AreEqual(ClientStatus.Playing, screen.Session.Client.Status);
            Assert.AreEqual(6, screen.Poses.Count);
            Assert.IsTrue(Interpolation.TryFind(screen.Poses, me, out HeroPose own));
            Assert.AreEqual(2.4f, own.Position.X, 0.05f);
            Assert.IsTrue(HeroBar.TryFind(screen.Bars, foe, out HeroBar bar));
            Assert.AreEqual(0, bar.Hp);

            // The camera is on the own hero.
            MapPoint middle = DuelControls.GroundUnder(Camera.main, Camera.main.pixelRect.center);
            Assert.AreEqual(own.Position.X, middle.X, 0.05f);
            Assert.AreEqual(own.Position.Y, middle.Y, 0.05f);

            server.Finish(MatchOutcome.BlueWins, 120);
            yield return null;
            yield return null;
            Assert.AreEqual(ClientStatus.Finished, screen.Session.Client.Status);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator The_local_network_is_there_for_developers()
        {
            yield return null;
            Assert.IsNotNull(MatchNetwork.ConnectLocal, "Relay.Game.LocalNet did not start. Is RELAY_DEV on?");
            using IChannel channel = MatchNetwork.ConnectLocal(47600);
            Assert.AreEqual(ChannelState.Connecting, channel.State);
        }
    }
}
