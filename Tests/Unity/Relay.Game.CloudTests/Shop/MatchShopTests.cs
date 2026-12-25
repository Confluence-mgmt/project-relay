using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>The shop of a real match: a key on this screen, the real server, and what comes back.</summary>
    public class MatchShopTests
    {
        private DuelScreen screen;
        private MatchHost host;

        [SetUp]
        public void Begin()
        {
            Engine.Scenes["Boot"] = () =>
            {
                var camera = new GameObject("Main Camera");
                camera.AddComponent<Camera>();
                var boot = new GameObject("Boot").AddComponent<BootScene>();
                boot.View = camera.AddComponent<RelayCamera>();
                boot.Plain = new Material(new Shader());
            };
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Boot");
            Engine.Frame();
            screen = new GameObject("Another").AddComponent<DuelScreen>();
            screen.Open(UnityEngine.Object.FindAnyObjectByType<RelayCamera>(), new Material(new Shader()), LaunchOptions.Read(new[] { LaunchOptions.MapArgument, "full" }));
            for (int i = 0; i < 12_000 && !screen.IsReady; i++)
            {
                Engine.Frame();
                Thread.Sleep(5);
            }
            Assert.IsTrue(screen.IsReady);
            host = new MatchHost(new MatchSettings { StartPlayers = 1, Map = MatchMaps.FullCrossroads });
            screen.Join(() =>
            {
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 40, jitterMs: 5), 3);
                host.Add(far);
                return near;
            }, 0);
            Play(120);
        }

        [TearDown]
        public void End() => Engine.Clear();

        private void Play(int frames)
        {
            for (; frames > 0; frames--)
            {
                Engine.Frame();
                host.Advance((long)(Engine.Seconds * 1000));
            }
        }

        /// <summary>V at the start buys the first part, V again says that the gold is gone, and Z in the open shop takes it back.</summary>
        [Test]
        public void One_key_buys_and_one_takes_back()
        {
            HeroBag bag() => host.World.Heroes[0].Bag;
            Keyboard.current.vKey.wasPressedThisFrame = true;
            Play(60);
            const ItemId first = ItemId.Sandals; // the boots come first, and both specs need these
            CollectionAssert.AreEqual(new[] { first }, bag().Slots.Where(i => i != ItemId.None));
            CollectionAssert.AreEqual(bag().Slots, screen.Session.Client.State.Newest!.Match!.Bag.Slots);

            Keyboard.current.vKey.wasPressedThisFrame = true;
            Play(60);
            Assert.AreEqual(ItemTable.Of(first).Price, bag().SpentGold);

            Keyboard.current.pKey.wasPressedThisFrame = true;
            Play(2);
            Keyboard.current.zKey.wasPressedThisFrame = true;
            Play(60);
            Assert.IsTrue(bag().IsEmpty);
            Assert.AreEqual(0, bag().SpentGold);
        }

        /// <summary>With Heart Stone taken back or sold he has less health than before. Nobody hurt him, so the window stays open. A real hit closes it.</summary>
        [Test]
        public void Less_health_after_a_trade_is_no_hit([Values(true, false)] bool sells)
        {
            var hero = host.World.Heroes[0];
            typeof(EconomyState).GetMethod("AddGold", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(host.World.EconomyMemory, new object[] { 0, 5_000 });
            Play(10);
            var client = screen.Session.Client;
            var reads = new MatchShop(() => client, () => MatchMaps.FullCrossroads.Map);
            IShop shop() => reads.Read()!;
            client.Buy(ItemId.HeartStone);
            Play(60);
            int most = hero.MaxHp, hurt = shop().LastHurtTick;
            Assert.AreEqual(most, hero.Hp);

            if (sells) client.Sell(1);
            else client.UndoTrade();
            Play(60);
            Assert.Less(hero.Hp, most);
            Assert.AreEqual(hero.Hp, client.State.Newest!.Find(1)!.Value.Hp);
            Assert.AreEqual(hurt, shop().LastHurtTick);

            hero.Hp -= 100;
            Play(10);
            Assert.Greater(shop().LastHurtTick, hurt);
        }
    }
}
