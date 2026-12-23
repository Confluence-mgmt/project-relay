cat > Tests/Relay.Tools.Tests/ZBand.cs <<'X'
using Relay.Tools.Matrix;
namespace Relay.Tools.Tests { public class ZBand { [Fact] public void Z() { var r = PingReport.Play(500, 1, longerMs: Array.Empty<int>(), tricks: Array.Empty<LagSwitch>(), bandMs: new[] { 30, 80, 140, 200 }); foreach (var b in r.Bands) Console.WriteLine("TR BAND " + b); } } }
X
B() { dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~ZBand" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error" | awk '!s[$0]++' | cut -c1-260; }
echo AFTER
B
