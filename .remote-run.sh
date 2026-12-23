dotnet test Tests/Unity/Relay.Game.CloudTests --filter "FullyQualifiedName~Settings" 2>&1 | grep -vE "[Rr]estored |Determining|->|^ +at (System|NUnit|Interp|Invoke)" | head -150 | cut -c1-260
cat > Tests/Unity/Relay.Game.CloudTests/PictureDump.cs <<'F'
using System.IO; using System.Linq; using System.Text.Json; using NUnit.Framework; using UnityEngine; using UnityEngine.InputSystem; using UnityStandIns;
namespace Relay.Game.Tests { public class PictureDump { [Test] public void Dump() {
 var stage = new GameObject("S").AddComponent<SettingsStage>(); stage.View = new GameObject("Main Camera").AddComponent<Camera>(); stage.Window = new SettingsWindow(new GameSettings(), null); Engine.Frame();
 void P(params GameKey[] ks) { foreach (var k in ks) { KeyReader.ButtonOf(k).wasPressedThisFrame = true; Engine.Frame(); } }
 void W(string n) { Engine.Frame(); System.Console.WriteLine("DUMP " + n + " " + JsonSerializer.Serialize(Engine.Writing.Select(w => new object[]{ w.Place.x,w.Place.y,w.Place.width,w.Place.height,w.Text,w.Size,w.Color.r,w.Color.g,w.Color.b,w.Color.a,w.Font,w.Line,w.Corner,w.Side }))); }
 stage.Window.Open(); W("keys"); P(GameKey.DownArrow,GameKey.DownArrow,GameKey.DownArrow,GameKey.DownArrow,GameKey.DownArrow,GameKey.DownArrow,GameKey.Enter); W("wait"); P(GameKey.F); W("clash"); P(GameKey.Enter);
 for (int i=1;i<5;i++) { stage.Window.Open((SettingPage)i); if (i==3) P(GameKey.DownArrow); W("page"+i); }
 Screen.SetResolution(1280,720,FullScreenMode.Windowed); stage.Window.Open(); W("keys1280"); Engine.Clear(); Screen.SetResolution(1920,1080,FullScreenMode.Windowed); } } }
F
dotnet test Tests/Unity/Relay.Game.CloudTests --filter "FullyQualifiedName~PictureDump" --logger "console;verbosity=detailed" 2>&1 | grep -oE "DUMP .*" 
