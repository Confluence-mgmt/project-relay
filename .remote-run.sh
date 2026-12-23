dotnet test Tests/Relay.Client.Tests 2>&1 | grep -E "error|FAIL|Passed!|Failed!| of [0-9]+$"
cat > Tests/Relay.Tools.Tests/ZBand.cs <<'X'
using Relay.Tools.Matrix;
namespace Relay.Tools.Tests { public class ZBand { [Fact] public void Z() { var r = PingReport.Play(500, 1, longerMs: Array.Empty<int>(), tricks: Array.Empty<LagSwitch>(), bandMs: new[] { 30, 80, 140 }); foreach (var b in r.Bands) Console.WriteLine("TR BAND " + b); } } }
X
dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~ZBand" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error" | awk '!s[$0]++'
