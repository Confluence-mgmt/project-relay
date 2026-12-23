using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-114: every action on the key somebody is used to.</summary>
    public class KeySettingsTests
    {
        private static readonly GameAction[] Actions = (GameAction[])Enum.GetValues(typeof(GameAction));

        private static string Line(KeySet keys) => string.Join(" ", Actions.Select(a => $"{keys.Of(a, 0)}/{keys.Of(a, 1)}"));

        private static void AssertNoClash(KeySet keys)
        {
            GameKey[] used = Actions.SelectMany(a => new[] { keys.Of(a, 0), keys.Of(a, 1) }).Where(k => k != GameKey.None).ToArray();
            CollectionAssert.AllItemsAreUnique(used);
            foreach (GameKey key in used) Assert.IsNull(KeyNames.WhyNot(key));
        }

        [Test]
        public void Every_action_is_once_in_the_list()
        {
            CollectionAssert.AreEqual(Actions, ActionInfo.All.Select(a => a.Action));
            CollectionAssert.AllItemsAreUnique(ActionInfo.All.Select(a => a.Id));
            CollectionAssert.AllItemsAreUnique(ActionInfo.All.Select(a => a.Name));
        }

        /// <summary>Whoever changes nothing plays with the keys of SPEC 16. They are also what the match reads today.</summary>
        [Test]
        public void The_keys_of_the_start()
        {
            var keys = new KeySet();
            Assert.AreEqual(KeyPreset.League, keys.Preset);
            var expected = new Dictionary<GameAction, GameKey>
            {
                [GameAction.Move] = GameKey.MouseRight, [GameAction.AttackMove] = GameKey.A, [GameAction.Stop] = GameKey.S, [GameAction.Hold] = GameKey.H, [GameAction.Q] = GameKey.Q,
                [GameAction.W] = GameKey.W, [GameAction.E] = GameKey.E, [GameAction.R] = GameKey.R, [GameAction.Centre] = GameKey.Space, [GameAction.Follow] = GameKey.Y,
                [GameAction.Recall] = GameKey.B, [GameAction.Interact] = GameKey.F, [GameAction.Table] = GameKey.Tab, [GameAction.Ping] = GameKey.G, [GameAction.Shop] = GameKey.P, [GameAction.BuyNext] = GameKey.V,
                [GameAction.TakeBack] = GameKey.Z, [GameAction.Sell] = GameKey.X,
            };
            foreach (var pair in expected) Assert.AreEqual(pair.Value, keys.Of(pair.Key, 0), $"{pair.Key}");
        }

        [TestCase(KeyPreset.League)]
        [TestCase(KeyPreset.Dota)]
        [TestCase(KeyPreset.Heroes)]
        public void A_ready_made_set_has_a_key_for_everything_and_no_clash(KeyPreset preset)
        {
            var keys = new KeySet(preset);
            Assert.AreEqual((preset, 0), (keys.Preset, keys.WithoutKey));
            AssertNoClash(keys);
            foreach (GameAction ability in new[] { GameAction.Q, GameAction.W, GameAction.E, GameAction.R }) Assert.AreEqual($"{ability}", $"{keys.Of(ability, 0)}");
            keys.Clear(GameAction.Hold, 0);
            Assert.AreEqual((KeyPreset.Own, 1), (keys.Preset, keys.WithoutKey));
            keys.Reset(preset);
            Assert.AreEqual(preset, keys.Preset);
        }

        [Test]
        public void Two_keys_for_one_action()
        {
            var keys = new KeySet();
            Assert.AreEqual(KeyResult.Done, keys.Set(GameAction.W, 1, GameKey.MouseBack, out _));
            Assert.AreEqual((GameKey.W, GameKey.MouseBack), (keys.Of(GameAction.W, 0), keys.Of(GameAction.W, 1)));
            Assert.AreEqual((GameAction.W, GameAction.W), (keys.ActionOf(GameKey.W).Value, keys.ActionOf(GameKey.MouseBack).Value));
            // The key of the one place in the other: they change places, and nobody is asked.
            Assert.AreEqual(KeyResult.Done, keys.Set(GameAction.W, 0, GameKey.MouseBack, out _));
            Assert.AreEqual((GameKey.MouseBack, GameKey.W), (keys.Of(GameAction.W, 0), keys.Of(GameAction.W, 1)));
            int version = keys.Version;
            Assert.AreEqual(KeyResult.Done, keys.Set(GameAction.W, 0, GameKey.MouseBack, out _), "the same again");
            Assert.AreEqual(version, keys.Version);
            Assert.IsNull(keys.ActionOf(GameKey.None));
            Assert.IsNull(keys.ActionOf(GameKey.K));
        }

        [Test]
        public void A_clash_is_named_and_solved()
        {
            var keys = new KeySet();
            string before = Line(keys);
            Assert.AreEqual(KeyResult.Clash, keys.Set(GameAction.W, 0, GameKey.F, out GameAction owner));
            Assert.AreEqual((GameAction.Interact, before), (owner, Line(keys)), "named, and nothing has changed");
            Assert.AreEqual(KeyResult.Done, keys.Set(GameAction.W, 0, GameKey.F, out _, ClashAnswer.Swap));
            Assert.AreEqual((GameKey.F, GameKey.W), (keys.Of(GameAction.W, 0), keys.Of(GameAction.Interact, 0)));

            // Into an empty place: the other one has nothing to get for it.
            keys.Set(GameAction.E, 1, GameKey.S, out _, ClashAnswer.Swap);
            Assert.AreEqual((GameKey.S, false, 1), (keys.Of(GameAction.E, 1), keys.HasKey(GameAction.Stop), keys.WithoutKey));
            AssertNoClash(keys);
        }

        [Test]
        public void Some_keys_are_not_for_actions()
        {
            var keys = new KeySet();
            string before = Line(keys);
            foreach (GameKey key in new[] { GameKey.None, GameKey.Escape, GameKey.Enter, GameKey.NumpadEnter, GameKey.MouseLeft, GameKey.LeftMeta, GameKey.PrintScreen })
                Assert.AreEqual(KeyResult.Refused, keys.Set(GameAction.Q, 0, key, out _, ClashAnswer.Swap), $"{key}");
            Assert.AreEqual(before, Line(keys));
        }

        /// <summary>Whatever somebody presses, no key ever has two actions, and no key gets lost by a change of places.</summary>
        [Test]
        public void Never_two_actions_on_one_key()
        {
            var random = new System.Random(114);
            var all = (GameKey[])Enum.GetValues(typeof(GameKey));
            var keys = new KeySet();
            int swaps = 0;
            for (int i = 0; i < 20_000; i++)
            {
                GameAction action = Actions[random.Next(Actions.Length)];
                int place = random.Next(2), what = random.Next(100), before = Used();
                if (what < 80)
                {
                    GameKey key = all[random.Next(all.Length)], old = keys.Of(action, place);
                    GameAction? had = keys.ActionOf(key);
                    KeyResult result = keys.Set(action, place, key, out GameAction owner, ClashAnswer.Swap);
                    if (result == KeyResult.Refused) continue;
                    Assert.AreEqual(key, keys.Of(action, place));
                    if (had is GameAction other && other != action)
                    {
                        swaps++;
                        Assert.AreEqual(other, owner);
                        if (old != GameKey.None) Assert.AreEqual((other, before), (keys.ActionOf(old).Value, Used()));
                    }
                }
                else if (what < 98) keys.Clear(action, place);
                else keys.Reset((KeyPreset)random.Next(3));
                AssertNoClash(keys);
            }
            Assert.Greater(swaps, 1_000);
            int Used() => Actions.Sum(a => (keys.Of(a, 0) != GameKey.None ? 1 : 0) + (keys.Of(a, 1) != GameKey.None ? 1 : 0));
        }

        /// <summary>Every key has a name that fits into its box, and each name is there only once.</summary>
        [Test]
        public void Names()
        {
            var keys = ((GameKey[])Enum.GetValues(typeof(GameKey))).Where(k => k != GameKey.None && KeyNames.WhyNot(k) == null).ToArray();
            CollectionAssert.AllItemsAreUnique(keys.Select(KeyNames.Of));
            Assert.IsTrue(keys.All(k => KeyNames.Of(k).Length <= 11));
            foreach (GameKey key in keys)
            {
                Assert.IsTrue(KeyNames.TryRead($"{key}", out GameKey read));
                Assert.AreEqual(key, read);
            }
            foreach (string no in new[] { "", "5", "None", "Escape", "MouseLeft", "Q ", "Joystick1" }) Assert.IsFalse(KeyNames.TryRead(no, out _), no);
        }

        // ---- with the keyboard -----------------------------------------------------------------------------------------------------------

        [TearDown]
        public void LetGo()
        {
            Application.isFocused = true;
            foreach (GameKey key in new[] { GameKey.W, GameKey.MouseBack, GameKey.Tab }) KeyReader.ButtonOf(key).isPressed = false;
            foreach (GameKey key in new[] { GameKey.Y, GameKey.Quote, GameKey.Tab, GameKey.Slash }) KeyReader.ButtonOf(key).displayName = "";
        }

        /// <summary>All but the few that no action can have are keys of the Input System too, by the same name.</summary>
        [Test]
        public void Every_key_can_be_read()
        {
            foreach (GameKey key in Enum.GetValues(typeof(GameKey))) Assert.AreEqual(key == GameKey.None, KeyReader.ButtonOf(key) == null, $"{key}");
            CollectionAssert.AllItemsAreUnique(((GameKey[])Enum.GetValues(typeof(GameKey))).Where(k => k != GameKey.None).Select(KeyReader.ButtonOf));
        }

        [Test]
        public void Reads_the_keys_that_were_chosen()
        {
            var keys = new KeySet();
            var reader = new KeyReader();
            keys.Set(GameAction.W, 1, GameKey.MouseBack, out _);
            keys.Set(GameAction.Q, 0, GameKey.C, out _);
            void Frame()
            {
                Engine.Frame();
                reader.Read(keys);
            }
            Frame();
            Assert.IsFalse(Actions.Any(a => reader.IsPressed(a) || reader.IsHeld(a) || reader.IsReleased(a)));

            // Both keys of an action, and a tap that is over within a frame. The old key means nothing any more.
            foreach (GameKey key in new[] { GameKey.W, GameKey.MouseBack })
            {
                Engine.Frame();
                KeyReader.ButtonOf(key).Tap();
                Keyboard.current.qKey.wasPressedThisFrame = true;
                reader.Read(keys);
                CollectionAssert.AreEqual(new[] { GameAction.W }, Actions.Where(reader.IsPressed));
            }
            Engine.Frame();
            Keyboard.current[Key.C].wasPressedThisFrame = true;
            KeyReader.ButtonOf(GameKey.Tab).isPressed = true;
            KeyReader.ButtonOf(GameKey.W).wasReleasedThisFrame = true;
            reader.Read(keys);
            Assert.IsTrue(reader.IsPressed(GameAction.Q) && reader.IsHeld(GameAction.Table) && reader.IsReleased(GameAction.W) && !reader.IsReleased(GameAction.Q) && !reader.IsHeld(GameAction.Q));

            // Another window has the keys.
            Application.isFocused = false;
            reader.Read(keys);
            Assert.IsFalse(Actions.Any(a => reader.IsPressed(a) || reader.IsHeld(a) || reader.IsReleased(a)));
        }

        [Test]
        public void Reading_makes_nothing_new()
        {
            var keys = new KeySet();
            var reader = new KeyReader();
            for (int i = 0; i < 50; i++) reader.Read(keys);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) reader.Read(keys);
            Assert.Less(GC.GetAllocatedBytesForCurrentThread() - before, 100, "less than a byte a frame");
        }

        /// <summary>A German keyboard has Z where the English one has Y, and other signs. What is longer than a letter comes from us.</summary>
        [Test]
        public void The_name_is_what_stands_on_the_key()
        {
            KeyReader.ButtonOf(GameKey.Y).displayName = "z";
            KeyReader.ButtonOf(GameKey.Quote).displayName = "Ä";
            KeyReader.ButtonOf(GameKey.Tab).displayName = "Tabulator";
            KeyReader.ButtonOf(GameKey.Slash).displayName = "Bindestrich";
            Assert.AreEqual("/", KeyReader.NameOn(GameKey.Slash));
            Assert.AreEqual(("Z", "Ä", "Tab", "Q"), (KeyReader.NameOn(GameKey.Y), KeyReader.NameOn(GameKey.Quote), KeyReader.NameOn(GameKey.Tab), KeyReader.NameOn(GameKey.Q)));
        }
    }
}
