export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
git fetch -q --depth 1 origin claude/T-103-every-press; git worktree add -f /tmp/old FETCH_HEAD >/dev/null 2>&1
r(){ rm -rf /tmp/p; mkdir /tmp/p; cat > /tmp/p/p.cs <<'C'
using System.Diagnostics; using Relay.Sim; using Relay.Tools.Matrix;
var rows=new List<(string n,double ms,int m)>();
foreach(var pair in Pairs.List(Roster.All)){ var w=Process.GetCurrentProcess().TotalProcessorTime; Pairs.Play(pair); rows.Add((pair.Name,(Process.GetCurrentProcess().TotalProcessorTime-w).TotalMilliseconds,pair.Played)); }
foreach(var g in rows.GroupBy(r=>r.n.Contains("braum R")?"wall":r.n.Contains("braum W")||r.n.Contains("jinwoo W")?"held":"rest")) Console.WriteLine($"{g.Key} pairs {g.Count()} matches {g.Sum(x=>x.m)} cpu {g.Sum(x=>x.ms)/1000:F1}s per match {1000*g.Sum(x=>x.ms)/g.Sum(x=>x.m):F0} us");
foreach(var r in rows.OrderByDescending(r=>r.ms).Take(12)) Console.WriteLine($"{r.n} {r.ms:F0} ms {r.m} {1000*r.ms/r.m:F0} us");
C
echo '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings></PropertyGroup><ItemGroup><ProjectReference Include="'$1'/Tools/Relay.Tools/Relay.Tools.csproj" /></ItemGroup></Project>' > /tmp/p/p.csproj
echo "== $1"; (cd /tmp/p; dotnet run -c Release 2>&1 | tail -18); }
r /tmp/old; r $PWD
