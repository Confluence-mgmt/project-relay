using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>Puts the settings on a screen of their own, as whoever connects them will do it.</summary>
    public sealed class SettingsStage : MonoBehaviour
    {
        private readonly HudPen pen = new HudPen();
        private readonly SettingsControls controls = new SettingsControls();

        public Camera View;
        public SettingsWindow Window;

        /// <summary>The fight behind it, if a test wants one: what it was told to do. Escape opens the window there.</summary>
        public System.Collections.Generic.List<string> Orders;

        private readonly KeyReader fight = new KeyReader();

        private void Update()
        {
            if (Window == null) return;
            Window.Update(controls.Read(Window.IsCatching), View, Time.unscaledTime);
            if (Orders == null) return;
            fight.Read(Window.Settings.Keys);
            if (Window.TakesInput) return;
            foreach (ActionInfo action in ActionInfo.All) if (fight.IsPressed(action.Action)) Orders.Add(action.Id);
            if (Mouse.current.leftButton.wasPressedThisFrame) Orders.Add("click");
            if (KeyReader.ButtonOf(GameKey.Escape).wasPressedThisFrame) Window.Open();
        }

        private void OnGUI() => Window?.Draw(pen, View);
    }

    /// <summary>T-114: the window, by mouse and by keys alone, in three sizes.</summary>
    public class SettingsWindowTests
    {
        private sealed class Memory : ISettingsDisk
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public bool IsFull;
            public int Writes;
            public string Read(string name) => Files.TryGetValue(name, out string text) ? text : null;
            public void Write(string name, string text)
            {
                Writes++;
                Files[name] = IsFull ? throw new System.IO.IOException("full") : text;
            }

            public void Delete(string name) => Files.Remove(name);
            public void Move(string from, string to) { Files.Add(to, Files[from]); Files.Remove(from); }
        }

        private SettingsStage stage;
        private Memory disk;

        private SettingsWindow Window => stage.Window;
        private GameSettings Settings => Window.Settings;
        private GameSettings Saved => new SettingsFile(disk).Load();

        [SetUp]
        public void OpenStage()
        {
            stage = new GameObject("Settings").AddComponent<SettingsStage>();
            stage.View = new GameObject("Main Camera").AddComponent<Camera>();
            disk = new Memory();
            Begin(new GameSettings());
        }

        private void Begin(GameSettings settings)
        {
            stage.Window = new SettingsWindow(settings, new SettingsFile(disk));
            Mouse.current.position.Value = default;
            Mouse.current.leftButton.isPressed = false;
            Engine.Frame();
            Window.Open();
            Engine.Frame();
        }

        [TearDown]
        public void CloseStage()
        {
            Engine.Clear();
            Mouse.current.position.Value = default;
            Mouse.current.leftButton.isPressed = false;
            KeyReader.ButtonOf(GameKey.RightArrow).isPressed = false;
            KeyReader.ButtonOf(GameKey.Y).displayName = "";
            Application.isFocused = true;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        }

        private static string[] Words() => Engine.Writing.Where(w => w.Text != null).Select(w => w.Text).ToArray();

        private static void Press(params GameKey[] keys)
        {
            foreach (GameKey key in keys)
            {
                KeyReader.ButtonOf(key).wasPressedThisFrame = true;
                Engine.Frame();
            }
        }

        private Vector2 On(Rect place, float x = 0.5f)
        {
            float unit = SettingsPlaces.UnitOf(stage.View, Window.Size);
            Rect window = SettingsPlaces.Of(HudPen.Area(stage.View), unit);
            return new Vector2(window.x + (place.x + place.width * x) * unit, Screen.height - window.y - place.center.y * unit);
        }

        private void Click(Rect place, float x = 0.5f)
        {
            Mouse.current.position.Value = On(place, x);
            Mouse.current.leftButton.wasPressedThisFrame = true;
            Engine.Frame();
        }

        private static void Wait(float seconds)
        {
            for (double end = Engine.Seconds + seconds; Engine.Seconds < end;) Engine.Frame();
        }

        // ---- by mouse --------------------------------------------------------------------------------------------------------------------

        [Test]
        public void A_new_key_by_mouse()
        {
            Click(SettingsPlaces.Key(GameAction.W, 0));
            Assert.AreEqual((GameAction.W, 0), Window.Catching);
            CollectionAssert.Contains(Words(), "Press a key");
            Press(GameKey.MouseForward);
            Assert.IsNull(Window.Catching);
            Assert.AreEqual((GameKey.MouseForward, KeyPreset.Own), (Settings.Keys.Of(GameAction.W, 0), Settings.Keys.Preset));
            CollectionAssert.IsSubsetOf(new[] { "Mouse fwd", "Your own keys" }, Words());

            // A key that means something in the window means nothing while it waits, and Escape takes the wish back without closing it.
            Click(SettingsPlaces.Key(GameAction.W, 1));
            Press(GameKey.F9);
            Click(SettingsPlaces.Key(GameAction.W, 1));
            Press(GameKey.Escape);
            Assert.IsTrue(Window.IsShown && Window.Catching == null);
            Assert.AreEqual(GameKey.F9, Settings.Keys.Of(GameAction.W, 1));
            Click(SettingsPlaces.Key(GameAction.Stop, 1));
            Press(GameKey.Tab);
            Assert.AreEqual((SettingPage.Keys, GameAction.Table), (Window.Page, Window.Question.Value.Owner), "it is no other page, but the key of the table");
            Click(SettingsPlaces.Leave);
            Assert.AreEqual((GameKey.None, GameKey.Tab), (Settings.Keys.Of(GameAction.Stop, 1), Settings.Keys.Of(GameAction.Table, 0)));
        }

        [Test]
        public void A_clash_is_asked_about()
        {
            Click(SettingsPlaces.Key(GameAction.W, 0));
            Press(GameKey.F);
            CollectionAssert.IsSubsetOf(new[] { "F is already on Claim", "Claim would get W for it", "Change it", "Leave it" }, Words());
            // Nothing behind the question can be pressed.
            Click(SettingsPlaces.Done);
            Click(SettingsPlaces.Page(3));
            Assert.IsTrue(Window.IsShown && Window.Question != null);
            Click(SettingsPlaces.Swap);
            Assert.AreEqual((GameKey.F, GameKey.W, true), (Settings.Keys.Of(GameAction.W, 0), Settings.Keys.Of(GameAction.Interact, 0), Window.Question == null));

            Click(SettingsPlaces.Key(GameAction.W, 1));
            Press(GameKey.O);
            CollectionAssert.Contains(Words(), "Table would keep Tab");
            Click(SettingsPlaces.Leave);
            Click(SettingsPlaces.Key(GameAction.W, 1));
            Press(GameKey.H);
            CollectionAssert.Contains(Words(), "Hold would have no key any more");
            Click(SettingsPlaces.Swap);
            Mouse.current.position.Value = default;
            Engine.Frame();
            CollectionAssert.Contains(Words(), "One action has no key");
            Assert.AreEqual(Look.Red, Engine.Writing.First(w => w.Text == "Hold").Color);
        }

        [Test]
        public void A_key_that_nobody_can_have()
        {
            Click(SettingsPlaces.Key(GameAction.W, 0));
            Press(GameKey.LeftMeta);
            CollectionAssert.Contains(Words(), "Windows keeps that key for itself");
            Assert.IsNotNull(Window.Catching, "it still waits");
            Press(GameKey.C);
            Assert.AreEqual(GameKey.C, Settings.Keys.Of(GameAction.W, 0));
        }

        /// <summary>Keys that Unity knows and that no action can have: he hears about it, instead of pressing in vain.</summary>
        [TestCase(GameKey.F13)]
        [TestCase(GameKey.F24)]
        [TestCase(GameKey.OEM1)]
        [TestCase(GameKey.OEM5)]
        [TestCase(GameKey.MediaPlayPause)]
        [TestCase(GameKey.Pause)]
        public void A_key_that_we_do_not_use(GameKey key)
        {
            Click(SettingsPlaces.Key(GameAction.W, 0));
            Press(key);
            CollectionAssert.Contains(Words(), "That key cannot be used");
            Assert.AreEqual((true, GameKey.W), (Window.Catching != null, Settings.Keys.Of(GameAction.W, 0)));
        }

        /// <summary>Windows may send AltGr as a left Ctrl and a right Alt in the same frame.</summary>
        [Test]
        public void AltGr_is_the_right_Alt()
        {
            Click(SettingsPlaces.Key(GameAction.W, 0));
            KeyReader.ButtonOf(GameKey.LeftCtrl).wasPressedThisFrame = true;
            Press(GameKey.RightAlt);
            Assert.AreEqual(GameKey.RightAlt, Settings.Keys.Of(GameAction.W, 0));
            Click(SettingsPlaces.Key(GameAction.E, 0));
            Press(GameKey.LeftCtrl);
            Assert.AreEqual(GameKey.LeftCtrl, Settings.Keys.Of(GameAction.E, 0));
        }

        /// <summary>The press that closes the window is no order, and the Escape that closes it does not open it again. The very next press counts.</summary>
        [Test]
        public void What_closes_it_does_not_reach_the_fight()
        {
            Settings.Keys.Set(GameAction.Q, 0, GameKey.Space, out _, ClashAnswer.Swap);
            stage.Orders = new List<string>();
            Press(GameKey.Q, GameKey.W, GameKey.MouseRight, GameKey.UpArrow);
            Assert.IsTrue(Window.Focus.Is(SettingsSpotKind.Done));
            Press(GameKey.Space);
            Assert.IsFalse(Window.IsShown);
            CollectionAssert.IsEmpty(stage.Orders);
            Press(GameKey.Space);
            CollectionAssert.AreEqual(new[] { "q" }, stage.Orders);

            Press(GameKey.Escape);
            Assert.IsTrue(Window.IsShown && Window.TakesInput);
            Press(GameKey.Escape);
            Assert.IsFalse(Window.IsShown);
            Press(GameKey.Escape);
            Assert.IsTrue(Window.IsShown);

            stage.Orders.Clear();
            Click(SettingsPlaces.Done);
            Assert.IsFalse(Window.IsShown);
            CollectionAssert.IsEmpty(stage.Orders);
            Press(GameKey.MouseLeft);
            CollectionAssert.AreEqual(new[] { "click" }, stage.Orders);
            // Closing what is closed takes nothing away.
            Window.Close();
            Assert.IsFalse(Window.TakesInput);
        }

        [Test]
        public void Ready_made_sets_and_back_to_the_start()
        {
            Click(SettingsPlaces.Preset(1));
            Assert.AreEqual((KeyPreset.Dota, GameKey.F4), (Settings.Keys.Preset, Settings.Keys.Of(GameAction.Shop, 0)));
            Click(SettingsPlaces.Reset);
            CollectionAssert.Contains(Words(), "Really? Press again");
            Assert.AreEqual(KeyPreset.Dota, Settings.Keys.Preset);
            Click(SettingsPlaces.Page(4));
            Click(SettingsPlaces.Page(0));
            Click(SettingsPlaces.Reset);
            Assert.AreEqual(KeyPreset.Dota, Settings.Keys.Preset, "something else in between takes it back");
            Click(SettingsPlaces.Key(GameAction.Q, 1));
            Press(GameKey.Escape);
            Click(SettingsPlaces.Reset);
            Assert.AreEqual(KeyPreset.Dota, Settings.Keys.Preset, "also on the same page");
            Click(SettingsPlaces.Reset);
            Assert.AreEqual(KeyPreset.League, Settings.Keys.Preset);

            // Only the page he sees.
            Settings.Set(SettingId.Music, 5);
            Settings.Set(SettingId.Shake, 1);
            Click(SettingsPlaces.Page(4));
            Click(SettingsPlaces.Reset);
            Click(SettingsPlaces.Reset);
            Assert.AreEqual((60, 1), (Settings[SettingId.Music], Settings[SettingId.Shake]));
        }

        [Test]
        public void Choices_and_sliders()
        {
            Click(SettingsPlaces.Page(1));
            Click(SettingsPlaces.Option(SettingId.CastMode, 2));
            Click(SettingsPlaces.Option(SettingId.HitsBack, 0));
            Assert.AreEqual((CastMode.Normal, false), (Settings.CastMode, Settings.IsOn(SettingId.HitsBack)));

            Click(SettingsPlaces.Page(4));
            Click(SettingsPlaces.Track(SettingId.Music), 0.25f);
            Assert.AreEqual(60, Settings[SettingId.Music], "the button was up again at once");
            Mouse.current.leftButton.isPressed = true;
            Click(SettingsPlaces.Track(SettingId.Music), 0.25f);
            Assert.AreEqual(25, Settings[SettingId.Music]);
            CollectionAssert.Contains(Words(), "25 %");
            // It goes along with the mouse, also beside the line, and stops at the ends.
            Mouse.current.position.Value = On(SettingsPlaces.Reset);
            Engine.Frame();
            Assert.AreEqual(0, Settings[SettingId.Music]);
            Mouse.current.position.Value = On(SettingsPlaces.Done);
            Engine.Frame();
            Assert.AreEqual(100, Settings[SettingId.Music]);
            Mouse.current.leftButton.isPressed = false;
            Mouse.current.position.Value = On(SettingsPlaces.Track(SettingId.Music));
            Engine.Frame();
            Assert.AreEqual(100, Settings[SettingId.Music]);
            Click(SettingsPlaces.More(SettingId.Music));
            Assert.AreEqual(100, Settings[SettingId.Music]);
            Click(SettingsPlaces.Less(SettingId.Music));
            Assert.AreEqual(95, Settings[SettingId.Music]);
        }

        /// <summary>The window would run away from under the mouse. So it takes its new size when he lets go.</summary>
        [Test]
        public void The_size_of_the_interface_counts_when_he_lets_go()
        {
            Screen.SetResolution(2560, 1440, FullScreenMode.Windowed);
            Engine.Frame();
            Click(SettingsPlaces.Page(3));
            Mouse.current.leftButton.isPressed = true;
            Click(SettingsPlaces.Track(SettingId.InterfaceSize), 0f);
            Assert.AreEqual((80, 100), (Settings[SettingId.InterfaceSize], Window.Size));
            Mouse.current.leftButton.isPressed = false;
            Engine.Frame();
            Assert.AreEqual(80, Window.Size);
            Engine.Frame();
            Assert.AreEqual(Mathf.RoundToInt(40 * 1440f / 1080f * 0.8f), Engine.Writing.First(w => w.Text == "Settings").Size);
        }

        // ---- by keys alone ---------------------------------------------------------------------------------------------------------------

        /// <summary>From the first box to the last button, without the mouse: another key with a clash, a switch, a slider, back, and out.</summary>
        [Test]
        public void All_of_it_by_keys()
        {
            const GameKey up = GameKey.UpArrow, down = GameKey.DownArrow, left = GameKey.LeftArrow, right = GameKey.RightArrow, enter = GameKey.Enter;
            Press(right, enter);
            Assert.AreEqual(KeyPreset.Dota, Settings.Keys.Preset);
            Press(left, enter);
            Assert.AreEqual(KeyPreset.League, Settings.Keys.Preset);

            Press(down, down, down, down, down, down); // Move, Attack-move, Stop, Hold, Q, W
            Assert.IsTrue(Window.Focus.Is(SettingsSpotKind.Key, (int)GameAction.W, 0));
            Press(enter, GameKey.E);
            Assert.AreEqual(GameAction.E, Window.Question?.Owner);
            Press(right, enter);
            Assert.AreEqual((GameKey.W, true), (Settings.Keys.Of(GameAction.W, 0), Window.Question == null), "he left it");
            Press(enter, GameKey.E, enter);
            Assert.AreEqual((GameKey.E, GameKey.W), (Settings.Keys.Of(GameAction.W, 0), Settings.Keys.Of(GameAction.E, 0)));
            Press(enter, GameKey.E, GameKey.Delete);
            Assert.IsFalse(Settings.Keys.HasKey(GameAction.W));

            Press(GameKey.Tab); // Fight
            Press(down, down, enter);
            Assert.IsFalse(Settings.IsOn(SettingId.HitsBack));
            Press(up, up, enter, enter, enter);
            Assert.AreEqual(CastMode.Quick, Settings.CastMode, "around once");
            Press(right);
            Assert.AreEqual(CastMode.QuickWithSign, Settings.CastMode);

            Press(GameKey.PageUp, GameKey.PageUp); // around to Sound
            Assert.AreEqual(SettingPage.Sound, Window.Page);
            Press(down, left, left);
            Assert.AreEqual(50, Settings[SettingId.Music]);
            Press(up, up, left, enter, enter); // Done, Reset
            Assert.AreEqual(60, Settings[SettingId.Music]);
            Press(right, enter);
            Assert.IsFalse(Window.IsShown);
            Window.Open();
            Press(GameKey.Escape);
            Assert.IsFalse(Window.IsShown);
        }

        /// <summary>Whatever is on a page, the arrow keys come there and away again.</summary>
        [Test]
        public void The_arrows_reach_everything()
        {
            foreach (SettingPage page in Enum.GetValues(typeof(SettingPage)))
            {
                Window.Open(page);
                var seen = new HashSet<(SettingsSpotKind, int, int)>();
                var random = new System.Random(3);
                GameKey[] arrows = { GameKey.UpArrow, GameKey.DownArrow, GameKey.LeftArrow, GameKey.RightArrow };
                for (int i = 0; i < 6_000; i++)
                {
                    Press(arrows[random.Next(4)]);
                    seen.Add((Window.Focus.Kind, Window.Focus.Row, Window.Focus.Part));
                }
                int expected = 2 + (page == SettingPage.Keys ? 3 + 2 * ActionInfo.All.Count : SettingsPlaces.OnPage[(int)page].Count);
                Assert.AreEqual(expected, seen.Count, $"{page}");
            }
        }

        [Test]
        public void An_arrow_that_stays_down_goes_on()
        {
            Window.Open(SettingPage.Sound);
            Press(GameKey.DownArrow, GameKey.DownArrow, GameKey.DownArrow);
            KeyReader.ButtonOf(GameKey.RightArrow).isPressed = true;
            Press(GameKey.RightArrow);
            Assert.AreEqual(85, Settings[SettingId.Interface]);
            Wait(0.3f);
            Assert.AreEqual(85, Settings[SettingId.Interface]);
            Wait(0.5f);
            Assert.AreEqual(100, Settings[SettingId.Interface]);
        }

        // ---- on the screen ---------------------------------------------------------------------------------------------------------------

        private static readonly Vector2Int[] Sizes = { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(960, 540), new Vector2Int(3440, 1440), new Vector2Int(900, 1200) };

        /// <summary>Every page in every size of the window and of the interface: nothing outside, no writing longer than its place or into the next one.</summary>
        [Test]
        public void Everything_fits()
        {
            var measure = new GUIStyleProbe();
            foreach (Vector2Int size in Sizes)
                foreach (int percent in new[] { 80, 100, 130 })
                    foreach (SettingPage page in Enum.GetValues(typeof(SettingPage)))
                    {
                        Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
                        Begin(new GameSettings());
                        Settings.Set(SettingId.InterfaceSize, percent);
                        Settings.Keys.Set(GameAction.Move, 1, GameKey.MouseMiddle, out _);
                        Settings.Keys.Set(GameAction.Recall, 1, GameKey.NumpadMinus, out _);
                        Window.Open(page);
                        Press(GameKey.DownArrow);
                        Check(size, $"{size.x}x{size.y} at {percent}%, {page}");
                        if (page != SettingPage.Keys) continue;
                        Press(GameKey.Enter, GameKey.A);
                        Check(size, "the question");
                    }

            void Check(Vector2Int size, string where)
            {
                DrawnBox[] texts = Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text)).ToArray();
                Assert.Greater(texts.Length, 15, where);
                foreach (DrawnBox box in Engine.Writing)
                    Assert.IsTrue(box.Place.x >= -0.5f && box.Place.y >= -0.5f && box.Place.xMax <= size.x + 0.5f && box.Place.yMax <= size.y + 0.5f, $"{where}: {box.Text} at {box.Place}");
                // Also those that have stopped getting smaller: nothing is below 10 pixels.
                foreach (DrawnBox text in texts.Where(t => t.Size > 9)) Assert.LessOrEqual(measure.WidthOf(text), text.Place.width + 1f, $"{where}: {text.Text}");
            }
        }

        /// <summary>A small choice in a small window: it stops getting smaller while everything in it can still be read, and a click hits what one sees.</summary>
        [TestCase(1280, 720, 80, 10f / 15f)]
        [TestCase(1920, 1080, 80, 0.8f)]
        [TestCase(960, 540, 80, 540f / 920f)]
        public void Never_too_small_to_read(int width, int height, int percent, float unit)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            var small = new GameSettings();
            small.Set(SettingId.InterfaceSize, percent);
            Begin(small);
            Assert.AreEqual(unit, SettingsPlaces.UnitOf(stage.View, Window.Size), 0.001f);
            Click(SettingsPlaces.Preset(2), 0.02f);
            Assert.AreEqual(KeyPreset.Heroes, Settings.Keys.Preset);
        }


        [Test]
        public void ZReview_clicks_hit_the_picture()
        {
            var bad = new List<string>(); int seen = 0;
            foreach (Vector2Int size in Sizes)
                foreach (int percent in new[] { 80, 100, 130 })
                {
                    Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
                    foreach (SettingPage page in Enum.GetValues(typeof(SettingPage)))
                    {
                        var g = new GameSettings(); g.Set(SettingId.InterfaceSize, percent);
                        Begin(g); Window.Open(page); Engine.Frame();
                        string where = $"{size.x}x{size.y} {percent} {page}";
                        var boxes = Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text)).ToArray();
                        void Hit(DrawnBox b, Func<SettingsSpot, bool> right)
                        {
                            foreach (float x in new[] { 0.03f, 0.5f, 0.97f }) foreach (float y in new[] { 0.05f, 0.5f, 0.95f })
                            {
                                seen++;
                                Mouse.current.position.Value = new Vector2(b.Place.x + b.Place.width * x, Screen.height - (b.Place.y + b.Place.height * y));
                                Engine.Frame();
                                if (!right(Window.Hover)) bad.Add($"{where}: {b.Text} {x} {y} -> {Window.Hover.Kind} {Window.Hover.Row} {Window.Hover.Part}");
                            }
                        }
                        Hit(boxes.Single(b => b.Text == "Done"), h => h.Is(SettingsSpotKind.Done));
                        Hit(boxes.Single(b => b.Text == "Reset all"), h => h.Is(SettingsSpotKind.Reset));
                        Hit(boxes.Single(b => b.Text == "×"), h => h.Is(SettingsSpotKind.Close));
                        if (page == SettingPage.Keys)
                        {
                            var names = new[] { "League", "Dota", "Heroes of the Storm" };
                            for (int i = 0; i < 3; i++) { int n = i; Hit(boxes.Single(b => b.Text == names[n]), h => h.Is(SettingsSpotKind.Preset, n)); }
                        }
                        foreach (SettingId id in SettingsPlaces.OnPage[(int)page])
                        {
                            var info = SettingInfo.Of(id);
                            if (info.Kind == SettingKind.Slider) continue;
                            DrawnBox title = boxes.First(b => b.Text == info.Name);
                            for (int i = 0; i < info.Options.Count; i++)
                            {
                                int n = i;
                                Hit(boxes.First(b => b.Text == info.Options[n] && Math.Abs(b.Place.center.y - title.Place.center.y) < 1f), h => h.Is(SettingsSpotKind.Option, (int)id, n));
                            }
                        }
                        // the texts themselves, as long as they are measured, on no other text
                        for (int a = 0; a < boxes.Length; a++) for (int b = a + 1; b < boxes.Length; b++)
                            if (boxes[a].Place.x < boxes[b].Place.xMax - 0.5f && boxes[b].Place.x < boxes[a].Place.xMax - 0.5f && boxes[a].Place.y < boxes[b].Place.yMax - 0.5f && boxes[b].Place.y < boxes[a].Place.yMax - 0.5f) bad.Add($"{where}: {boxes[a].Text} on {boxes[b].Text}");
                    }
                }
            Console.WriteLine($"ZR {seen} looks, {bad.Count} bad\n" + string.Join("\n", bad.Take(25)));
            Assert.IsEmpty(bad);
        }

        [Test]
        public void ZReview_every_key_name_fits()
        {
            var bad = new HashSet<string>();
            foreach (Vector2Int size in Sizes) foreach (int percent in new[] { 80, 100, 130 })
            {
                Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
                var g = new GameSettings(); g.Set(SettingId.InterfaceSize, percent); Begin(g); Engine.Frame();
                float unit = SettingsPlaces.UnitOf(stage.View, percent);
                foreach (GameKey key in Enum.GetValues(typeof(GameKey)))
                {
                    string n = KeyReader.NameOn(key);
                    float px = Mathf.Max(10, Mathf.RoundToInt((n.Length > 3 ? 15 : 19) * unit)), w = n.Length * px * 0.62f, room = SettingsPlaces.Key(GameAction.W, 0).width * unit;
                    if (w > room + 1f) bad.Add($"{size.x}x{size.y} {percent}: {key} '{n}' {w:0} in {room:0}");
                }
            }
            Console.WriteLine("ZR names\n" + string.Join("\n", bad));
        }

        private sealed class GUIStyleProbe
        {
            /// <summary>As the stand-in measures: wider than Inter really is. Grenze is narrower still.</summary>
            public float WidthOf(DrawnBox text) => text.Text.Length * text.Size * (text.Font.Contains("Grenze") ? 0.5f : 0.62f);
        }

        /// <summary>No two things to press lie on each other, on any page.</summary>
        [Test]
        public void Places_do_not_overlap()
        {
            foreach (SettingPage page in Enum.GetValues(typeof(SettingPage)))
            {
                var places = new List<Rect> { SettingsPlaces.Close, SettingsPlaces.Reset, SettingsPlaces.Done, SettingsPlaces.Help };
                for (int i = 0; i < SettingsPlaces.OnPage.Length; i++) places.Add(SettingsPlaces.Page(i));
                if (page == SettingPage.Keys)
                {
                    for (int i = 0; i < 3; i++) places.Add(SettingsPlaces.Preset(i));
                    foreach (ActionInfo action in ActionInfo.All) places.AddRange(new[] { SettingsPlaces.ActionName(action.Action), SettingsPlaces.Key(action.Action, 0), SettingsPlaces.Key(action.Action, 1) });
                }
                foreach (SettingId setting in SettingsPlaces.OnPage[(int)page])
                {
                    places.Add(SettingsPlaces.SettingName(setting));
                    if (SettingInfo.Of(setting).Kind == SettingKind.Slider) places.AddRange(new[] { SettingsPlaces.Less(setting), SettingsPlaces.Track(setting), SettingsPlaces.More(setting), SettingsPlaces.Number(setting) });
                    else for (int i = 0; i < SettingInfo.Of(setting).Options.Count; i++) places.Add(SettingsPlaces.Option(setting, i));
                }
                for (int a = 0; a < places.Count; a++)
                {
                    Assert.IsTrue(places[a].x >= 0 && places[a].y >= 0 && places[a].xMax <= SettingsPlaces.Width && places[a].yMax <= SettingsPlaces.Height, $"{page} {places[a]}");
                    for (int b = a + 1; b < places.Count; b++)
                        Assert.IsFalse(places[a].x < places[b].xMax && places[b].x < places[a].xMax && places[a].y < places[b].yMax && places[b].y < places[a].yMax, $"{page}: {places[a]} and {places[b]}");
                }
            }
        }

        [Test]
        public void An_open_window_makes_nothing_new()
        {
            foreach (SettingPage page in Enum.GetValues(typeof(SettingPage)))
            {
                Window.Close();
                long without = Measure();
                Window.Open(page);
                Assert.LessOrEqual(Measure(), without + 64, $"{page}");
            }

            static long Measure()
            {
                for (int i = 0; i < 40; i++) Engine.Frame();
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 40; i++) Engine.Frame();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;
            }
        }

        [Test]
        public void The_letters_of_this_keyboard()
        {
            KeyReader.ButtonOf(GameKey.Y).displayName = "Z";
            Window.Open();
            Engine.Frame();
            CollectionAssert.Contains(Words(), "Z");
            CollectionAssert.DoesNotContain(Words(), "Y");
        }

        [Test]
        public void Without_the_focus_nothing_counts()
        {
            Application.isFocused = false;
            Click(SettingsPlaces.Preset(1));
            Press(GameKey.Escape, GameKey.Tab);
            Assert.AreEqual((KeyPreset.League, true, SettingPage.Keys), (Settings.Keys.Preset, Window.IsShown, Window.Page));
        }

        // ---- and kept --------------------------------------------------------------------------------------------------------------------

        [Test]
        public void It_is_on_the_disk_half_a_second_later()
        {
            Engine.Frame();
            Assert.AreEqual(0, disk.Files.Count, "nothing has changed");
            Click(SettingsPlaces.Preset(1));
            Assert.AreEqual(0, disk.Files.Count);
            Wait(0.6f);
            Assert.AreEqual(KeyPreset.Dota, Saved.Keys.Preset);
            Click(SettingsPlaces.Preset(2));
            Press(GameKey.Escape);
            Assert.AreEqual(KeyPreset.Heroes, Saved.Keys.Preset, "at once when the window closes");

            Window.Open(SettingPage.Sound);
            Engine.Frame();
            Mouse.current.leftButton.isPressed = true;
            Click(SettingsPlaces.Track(SettingId.Music), 0f);
            Wait(1f);
            Assert.AreEqual(60, Saved[SettingId.Music], "not while he drags");
            Mouse.current.leftButton.isPressed = false;
            Wait(0.1f);
            Assert.AreEqual(0, Saved[SettingId.Music]);
        }

        /// <summary>A save that failed is tried again when he closes the window and before the game closes, but not on every frame.</summary>
        [Test]
        public void A_save_that_failed_is_tried_again()
        {
            disk.IsFull = true;
            Click(SettingsPlaces.Preset(1));
            Wait(2f);
            Assert.AreEqual(1, disk.Writes);
            Press(GameKey.Escape);
            Assert.AreEqual((false, 2), (Window.IsShown, disk.Writes));
            disk.IsFull = false;
            Window.SaveNow();
            Assert.AreEqual((KeyPreset.Dota, 3), (Saved.Keys.Preset, disk.Writes));
            Window.SaveNow();
            Assert.AreEqual(3, disk.Writes, "it is there now");
            Window.Open();
            Assert.IsNull(Window.Message, "and that is old news");

            disk.IsFull = true;
            Click(SettingsPlaces.Preset(2));
            Wait(0.6f);
            disk.IsFull = false;
            Press(GameKey.Escape);
            Assert.AreEqual(KeyPreset.Heroes, Saved.Keys.Preset);
        }

        /// <summary>The longest things that the bottom line can say fit into it.</summary>
        [Test]
        public void Messages_fit()
        {
            var settings = new GameSettings();
            settings.Notes.Add(SettingsFile.NotRead);
            Begin(settings);
            DrawnBox text = Engine.Writing.First(w => w.Text == SettingsFile.NotRead);
            Assert.LessOrEqual(new GUIStyleProbe().WidthOf(text), text.Place.width);
        }

        [Test]
        public void What_went_wrong_is_said_once()
        {
            CollectionAssert.Contains(Words(), "Left click, Enter and Escape always choose, confirm and close");
            Mouse.current.position.Value = On(SettingsPlaces.Key(GameAction.Recall, 0));
            Engine.Frame();
            CollectionAssert.Contains(Words(), ActionInfo.Of(GameAction.Recall).Help);

            disk.Files[SettingsFile.Name] = "key.q = B\nkey.b";
            Begin(new SettingsFile(disk).Load());
            StringAssert.StartsWith("Your settings were damaged", Window.Message);
            CollectionAssert.Contains(Words(), Window.Message);
            Press(GameKey.DownArrow);
            Assert.IsNull(Window.Message);
            Window.Open();
            Assert.IsNull(Window.Message);

            disk.IsFull = true;
            Click(SettingsPlaces.Preset(1));
            Wait(0.6f);
            StringAssert.Contains("could not be saved", Window.Message);
            Assert.AreEqual(KeyPreset.Dota, Settings.Keys.Preset, "and he plays with it all the same");
        }
    }
}
