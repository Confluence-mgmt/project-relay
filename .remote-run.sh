cat > Tests/Unity/Relay.Game.CloudTests/Windows/T134Probe.cs <<'XEOF'
using System; using System.IO; using System.Linq; using NUnit.Framework; using Relay.Game.TestKit; using Relay.Sim; using UnityEngine; using UnityEngine.InputSystem; using UnityStandIns;
namespace Relay.Game.Tests
{
    public class T134Probe
    {
        private DuelScreen screen; private FakeServer server;
        private void Boot()
        {
            Engine.Clear();
            Engine.Scenes["Boot"] = () => { var camera = new GameObject("Main Camera"); camera.AddComponent<Camera>(); var boot = new GameObject("Boot").AddComponent<BootScene>(); boot.View = camera.AddComponent<RelayCamera>(); boot.Plain = new Material(new Shader()); };
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Boot"); Engine.Frame();
            screen = UnityEngine.Object.FindAnyObjectByType<DuelScreen>(); screen.ShowBodiesOf(_ => false);
        }
        [SetUp] public void Up() { Clean(); Boot(); }
        private static void Clean() { if (Directory.Exists(Application.persistentDataPath)) Directory.Delete(Application.persistentDataPath, true); DuelControls.Keys = new KeySet(); Mouse.current.position.Value = default; }
        [TearDown] public void Down() { Engine.Clear(); foreach (GameKey k in new[] { GameKey.O, GameKey.F, GameKey.A }) KeyReader.ButtonOf(k).isPressed = false; Clean(); }
        private void Join() { server = new FakeServer { Match = FakeServer.Units() }; screen.Join(() => server, 0); Engine.Frame(); server.GiveSeat(0); server.Show(100, FakeServer.Six(FakeServer.Hero(1, 0, 0))); Engine.Frame(); }
        private void Press(GameKey k, int after = 0) { KeyReader.ButtonOf(k).wasPressedThisFrame = true; Engine.Frame(); for (; after > 0; after--) Engine.Frame(); }
        private SettingsWindow Settings => screen.SettingsWindow;

        private ShopWindow OpenShop()
        {
            var made = new MadeUpShop(); var shop = new ShopScreen(() => made);
            screen.Windows.RemoveAll(w => w is ShopScreen); screen.Windows.Insert(1, shop); Join();
            Press(GameKey.P); Assert.IsTrue(shop.Window.IsShown); return shop.Window;
        }
        [Test] public void P1_typing_an_O_in_the_search()
        {
            ShopWindow shop = OpenShop(); var view = UnityEngine.Object.FindAnyObjectByType<Camera>(); ShopPlaces at = ShopPlaces.For(view); float unit = at.UnitOf(view); Rect window = at.Of(view);
            Mouse.current.position.Value = new Vector2(window.x + at.Search.center.x * unit, Screen.height - window.y - at.Search.center.y * unit);
            Press(GameKey.MouseLeft, 1); Assert.IsTrue(shop.IsTyping);
            Keyboard.current.Type("b"); Engine.Frame(); Assert.AreEqual("b", shop.Search);
            KeyReader.ButtonOf(GameKey.O).isPressed = true; KeyReader.ButtonOf(GameKey.O).wasPressedThisFrame = true; Keyboard.current.Type("o"); Engine.Frame();
            KeyReader.ButtonOf(GameKey.O).isPressed = false; Engine.Frame();
            Keyboard.current.Type("ots"); Engine.Frame();
            Assert.AreEqual((true, "boots"), (shop.IsTyping, shop.Search), "PROBE O");
        }
        [Test] public void P2_broken_file()
        {
            foreach (string text in new[] { "", "\0\0\0\0", "nonsense", "version 1\nkey.q = Digit1\nend\n", "version 1\nkey.q = K\nkey.w = K\nsound.all = 9999\nend\n", "version 99\nkey.choose-left = Hyper\nnew.thing = 5\nend\n" })
            {
                Clean(); Directory.CreateDirectory(Application.persistentDataPath); File.WriteAllText(Path.Combine(Application.persistentDataPath, SettingsFile.Name), text);
                Boot(); Join(); Press(GameKey.Escape); 
                TestContext.Progress.WriteLine($"PROBE {text.Replace('\n', '|')} -> shown {Settings.IsShown}, Q {screen.Settings.Keys.Of(GameAction.Q, 0)}, W {screen.Settings.Keys.Of(GameAction.W, 0)}, left {screen.Settings.Keys.Of(GameAction.ChooseLeft, 0)}, loud {screen.Settings[SettingId.Master]}, says {Settings.Message}");
                Assert.IsTrue(Settings.IsShown); Press(GameKey.Escape); Assert.IsFalse(Settings.IsShown);
                Assert.IsEmpty(server.Orders);
            }
        }
        [Test] public void P3_folder_that_is_a_file()
        {
            Clean(); File.WriteAllText(Application.persistentDataPath, "x");
            try { Boot(); Join(); screen.Settings.Set(SettingId.Master, 5); Press(GameKey.Escape); Press(GameKey.Escape); TestContext.Progress.WriteLine($"PROBE says {Settings.Message}"); Assert.AreEqual(5, screen.Settings[SettingId.Master]); }
            finally { File.Delete(Application.persistentDataPath); }
        }
        [Test] public void P4_right_button_is_Q()
        {
            screen.Settings.Keys.Set(GameAction.Move, 0, GameKey.MouseBack, out _); screen.Settings.Keys.Set(GameAction.Q, 0, GameKey.MouseRight, out _);
            ShopWindow shop = OpenShop(); var view = UnityEngine.Object.FindAnyObjectByType<Camera>(); ShopPlaces at = ShopPlaces.For(view); float unit = at.UnitOf(view); Rect window = at.Of(view);
            Mouse.current.position.Value = new Vector2(window.x + at.Item(ItemId.IronSpike).center.x * unit, Screen.height - window.y - at.Item(ItemId.IronSpike).center.y * unit);
            Press(GameKey.MouseRight, 4);
            Assert.IsEmpty(server.Orders.Select(o => o.Verb), "PROBE right button in the shop is an order too");
        }
        [Test] public void P5_in_a_room_Q_with_Escape()
        {
            Engine.Clear(); var rig = new LobbyRig();
            try { TestContext.Progress.WriteLine("PROBE words " + rig.All); } finally { rig.Close(); }
        }
        [Test] public void P6_F_held_shop_open_and_settings()
        {
            ShopWindow shop = OpenShop(); KeyReader.ButtonOf(GameKey.F).isPressed = true; Press(GameKey.F, 6);
            TestContext.Progress.WriteLine("PROBE with the shop open: " + string.Join(",", server.Orders.Select(o => o.Verb)));
            Press(GameKey.Escape, 6); Press(GameKey.Escape, 6); TestContext.Progress.WriteLine("PROBE settings open: " + string.Join(",", server.Orders.Select(o => o.Verb)));
            foreach (var act in new Action[] { () => Press(GameKey.MouseRight), () => { Press(GameKey.MouseRight); Press(GameKey.Q); }, () => { KeyReader.ButtonOf(GameKey.MouseRight).wasPressedThisFrame = true; Press(GameKey.Escape, 5); } }) act();
            Assert.IsFalse(Settings.IsShown); TestContext.Progress.WriteLine("PROBE after closing: " + string.Join(",", server.Orders.Select(o => o.Verb)));
        }
        [Test] public void P7_focus_comes_back_with_the_button_down()
        {
            Join(); Press(GameKey.Escape); Application.isFocused = false; Engine.Frame(); Engine.Frame(); Engine.Frame();
            KeyReader.ButtonOf(GameKey.MouseRight).isPressed = true; Application.isFocused = true; Engine.Frame(); Engine.Frame(); KeyReader.ButtonOf(GameKey.MouseRight).isPressed = false; Press(GameKey.Escape, 5);
            Assert.IsEmpty(server.Orders, "PROBE focus");
        }
        [Test] public void P8_no_key_at_all()
        {
            Join(); screen.Settings.Keys.Clear(GameAction.Q, 0); screen.Settings.Keys.Clear(GameAction.Interact, 0); Engine.Frame(); server.Show(102, FakeServer.Six(FakeServer.Hero(1, 0, 0))); Engine.Frame();
            TestContext.Progress.WriteLine($"PROBE nothing on Q: '{KeyCaps.ShortOf(GameAction.Q)}' '{KeyCaps.Of(GameAction.Interact)}'");
        }
    }
}
XEOF
T="dotnet test Tests/Unity/Relay.Game.CloudTests --nologo -p:Optimize=true --logger console;verbosity=normal"
$T 2>&1 | grep -E "PROBE|^  Failed |error |Expected|But was|Passed:|Total tests|Failed:" | sort -u | cut -c1-260 | head -60
rm Tests/Unity/Relay.Game.CloudTests/Windows/T134Probe.cs
cat > /tmp/m.py <<'P'
import subprocess
D='Game/Assets/Relay/Runtime/';SS=D+'Settings/SettingsScreen.cs';DS=D+'Duel/DuelScreen.cs';DC=D+'Duel/DuelControls.cs';SW=D+'Shop/ShopWindow.cs';KR=D+'Settings/KeyReader.cs';SC=D+'Shop/ShopControls.cs';ST=D+'Settings/SettingsText.cs'
M=[('orders pass open settings',SS,'if (Window.TakesInput) pressed','if (Window.TakesInput && now < 0f) pressed'),
('closing press passes',SS,'if (Window.TakesInput) pressed','if (Window.IsShown) pressed'),
('opening press passes',SS,'                pressed = new DuelButtons();\n            }','                pressed.HasKeys = false;\n            }'),
('opener ignores others',SS,'if (!pressed.HasKeys || !screen.read.Escape)','if (!screen.read.Escape)'),
('settings ignore above',SS,'if (!pressed.HasKeys) read','if (!pressed.HasKeys && now < 0f) read'),
('opener stays in rooms',DS,'            Windows.Remove(settings.Opener);\n',''),
('settings twice in rooms',DS,'            Windows.Remove(settings);\n',''),
('keys not taken over',DS,'            DuelControls.Keys = Settings.Keys;\n',''),
('not saved at the end',DS,'            settings?.Window.SaveNow();\n',''),
('table through',DS,'hasKeys && DuelControls','DuelControls'),
('enemy lit',DS,'isFree: !settings.Window.TakesInput','isFree: !hasFailed'),
('escape with another key',KR,'read.Escape = KeyReader.ButtonOf(GameKey.Escape)?.wasPressedThisFrame ?? false;','read.Escape = caught == GameKey.Escape;'),
('shop lets choice through',SW,'            pressed.Choice = null;\n',''),
('fixed F',DC,'pressed.HoldsClaim = Reader.IsHeld(GameAction.Interact)','pressed.HoldsClaim = keys != null && keys.fKey.isPressed'),
('fixed table',DC,'KeyReader.IsDown(Keys, GameAction.Table)','Keyboard.current != null && Application.isFocused && Keyboard.current.tabKey.isPressed'),
('click back in fixed',DC,'&& Reader.IsHeld(GameAction.Move)','&& mouse.rightButton.isPressed'),
('stop fixed',DC,'pressed.Stop = IsPressed(GameAction.Stop)','pressed.Stop = keys != null && keys.sKey.wasPressedThisFrame'),
('recall fixed',DC,'pressed.Recall = IsPressed(GameAction.Recall)','pressed.Recall = keys != null && keys.bKey.wasPressedThisFrame'),
('old file: missing keys stay empty',ST,'foreach (ActionInfo action in missing)','missing.Clear(); foreach (ActionInfo action in missing)'),]
for n,f,a,b in M:
    s=open(f).read()
    if a not in s: print('MUT',n,'NOT APPLIED',flush=True); continue
    open(f,'w').write(s.replace(a,b,1))
    o=subprocess.run(['timeout','300','dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','-p:Optimize=true'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]; x=[l.split('Failed ')[1].split(' [')[0] for l in o.splitlines() if l.startswith('  Failed ')]
    print('MUT',n,'COMPILE '+e[0][-140:] if e else 'CAUGHT' if x else 'SURVIVED' if 'Passed!' in o else 'TIMEOUT',x[:3],flush=True); open(f,'w').write(s)
P
python3 /tmp/m.py
