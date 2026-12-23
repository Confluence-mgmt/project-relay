export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
r(){ rm -rf /tmp/p; mkdir /tmp/p; cat > /tmp/p/p.cs <<'C'
using System.Diagnostics; using Relay.Sim; using Relay.Tools.Matrix;
var rows=new List<(string n,double ms,int m)>();
foreach(var pair in Pairs.List(Roster.All).Where(p=>p.Name.Contains("braum R"))){ var w=Process.GetCurrentProcess().TotalProcessorTime; Pairs.Play(pair); rows.Add((pair.Name,(Process.GetCurrentProcess().TotalProcessorTime-w).TotalMilliseconds,pair.Played)); }
foreach(var g in rows.GroupBy(r=>r.n.Contains("braum R")?"wall":r.n.Contains("braum W")||r.n.Contains("jinwoo W")?"held":"rest")) Console.WriteLine($"{g.Key} pairs {g.Count()} matches {g.Sum(x=>x.m)} cpu {g.Sum(x=>x.ms)/1000:F1}s per match {1000*g.Sum(x=>x.ms)/g.Sum(x=>x.m):F0} us");
for(int i=0;i<5;i++) Console.WriteLine($"{i} {Prof.T[i]*1000.0/Stopwatch.Frequency:F0} ms {Prof.N[i]} {Prof.T[i]*1e6/Stopwatch.Frequency/Math.Max(1,Prof.N[i]):F2} us");
foreach(var r in rows.OrderByDescending(r=>r.ms).Take(12)) Console.WriteLine($"{r.n} {r.ms:F0} ms {r.m} {1000*r.ms/r.m:F0} us");
C
echo '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings></PropertyGroup><ItemGroup><ProjectReference Include="'$1'/Tools/Relay.Tools/Relay.Tools.csproj" /></ItemGroup></Project>' > /tmp/p/p.csproj
echo "== $1"; (cd /tmp/p; dotnet run -c Release 2>&1 | tail -18); }
python3 - <<'Q'
import re
C='Game/Packages/com.relay.core/Runtime/Sim/'
def sub(p,*rs):
    s=open(p).read()
    for a,b in rs:
        assert s.count(a)>=1,(p,a); s=s.replace(a,b)
    open(p,'w').write(s)
open(C+'Prof.cs','w').write('namespace Relay.Sim { public static class Prof { public static long[] T=new long[9]; public static int[] N=new int[9]; public static long Now => System.Diagnostics.Stopwatch.GetTimestamp(); public static void Add(int i,long s){ T[i]+=Now-s; N[i]++; } } }')
sub(C+'Movement/MovementStage.cs',("if (ramparts?.WayAround(hero.Team, hero.Position, hero.Route, hero.Def.RadiusMm, out int resume) is List<Vec2> around)","long _p=Prof.Now; int resume=0; var _w=ramparts?.WayAround(hero.Team, hero.Position, hero.Route, hero.Def.RadiusMm, out resume); if(ramparts!=null) Prof.Add(0,_p); if (_w is List<Vec2> around)"))
sub(C+'Loop/Simulation.cs',("tick.Terrain = RampartTerrain.On(tick.Terrain, World, tick.Sight, World.Tick);","long _p=Prof.Now; tick.Terrain = RampartTerrain.On(tick.Terrain, World, tick.Sight, World.Tick); if(World.Ramparts.Length>0) Prof.Add(1,_p);"),
("            // 1. Intake","            bool _wall=World.Ramparts.Length>0; long _q=Prof.Now;\n            // 1. Intake"),
("            Close(World);\n            return tick;","            Close(World);\n            Prof.Add(_wall?2:3,_q);\n            return tick;"))
sub('Tools/Relay.Tools/Matrix/Exchange.cs',("                WatchWalls(world, before);","                { long _p=Prof.Now; WatchWalls(world, before); Prof.Add(4,_p); }"))
sub(C+'World/TeamSight.cs',("        private static bool CanSee(","        /*x*/private static bool CanSee("))

Q
r $PWD
