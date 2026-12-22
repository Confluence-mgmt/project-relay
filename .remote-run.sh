export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
dotnet build Tests/Relay.Client.Tests -v quiet --nologo 2>&1 | grep -E "error|Warn|Elapsed" | sort -u | head -30
dotnet test Tests/Relay.Client.Tests --no-build --nologo --logger "console;verbosity=detailed" > /tmp/o 2>&1
grep -E "^  (Failed) |^   ?(Assert|System|Expected|Actual)|Expected:|Actual:|^ .*hits, corr|^Total|Passed:|Failed:|^ cost" /tmp/o | cut -c1-400 | head -80
dotnet run --project Tools/Relay.Tools -- duel --duels 10 2>&1 | tail -3
mkdir -p /tmp/g && cat > /tmp/g/g.csproj <<X
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><ProjectReference Include="$PWD/Core/Relay.Content/Relay.Content.csproj"/></ItemGroup></Project>
X
cat > /tmp/g/p.cs <<X
using System; using System.Diagnostics; using Relay.Content;
var m = MatchMaps.FullCrossroads.Map;
foreach (int f in new[]{4,12}) { var w = Stopwatch.StartNew(); m.GridOf(500, f); Console.WriteLine("grid after gate " + f + ": " + w.ElapsedMilliseconds + " ms"); }
var a = Stopwatch.StartNew(); m.MakeAll(); Console.WriteLine("MakeAll " + a.ElapsedMilliseconds + " ms");
X
dotnet run -c Release --project /tmp/g/g.csproj 2>&1 | tail -4
