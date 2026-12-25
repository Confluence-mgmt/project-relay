mkdir -p /tmp/T-147-worker
cat > Tests/Unity/Relay.Game.CloudTests/Look/PictureDump.cs <<'EOFD'
using System.IO; using System.Linq; using System.Text.Json; using NUnit.Framework; using UnityEngine; using UnityStandIns; using System.Collections.Generic;
namespace Relay.Game.Tests { public class PictureDump { [Test] public void Dump() {
  Engine.Clear();
  foreach (var (w,h) in new[]{(1920,1080),(1280,720),(3440,1440)}) {
  Screen.SetResolution(w,h,FullScreenMode.Windowed);
  var texts = new List<object[]>(); var stage = PenStage.Open(null); var state = PenStage.Fight(stage.Pen.Book); var painter = new ConsolePainter(stage.Pen.Book);
  PartPen.Watch = (where, what, px, ink, face, side) => texts.Add(new object[]{ stage.Pen.Quads, where.x, where.y, where.width, where.height, what, px, ink.r, ink.g, ink.b, ink.a, (int)face, (int)side });
  stage.Paint = pen => { texts.Clear(); painter.Draw(pen, new Rect(0,0,w,h), state); };
  Engine.Frame();
  var c = ((PartPen.Corner[])Engine.Meshes[0].Corners).Take(Engine.Meshes[0].Drawn/6*4).Select(k => new float[]{k.At.x,k.At.y,k.Ink.r,k.Ink.g,k.Ink.b,k.Ink.a,k.From.x,k.From.y,k.From.z,k.From.w,k.Shape.x,k.Shape.y,k.Shape.z,k.Shape.w,k.How.x,k.How.y,k.How.z,k.How.w});
  File.WriteAllText($"/tmp/T-147-worker/console-{w}.json", JsonSerializer.Serialize(new { w, h, corners = c, texts })); PartPen.Watch = null; Engine.Clear(); }
}}}
EOFD
dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet -p:Optimize=true 2>&1 | grep error | sort -u | cut -c1-250
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build ${FILTER:-} --logger "console;verbosity=normal" > o.txt 2>&1; grep -vE "NUnit.Framework.Internal|at System|^  Passed" o.txt | tail -90 | cut -c1-400
cd /tmp/T-147-worker; tar czf - console-*.json | base64 -w 4000 | sed 's/^/B64 /'
