mkdir -p Lab84; cd Lab84
cat > Lab84.csproj <<X
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><Nullable>disable</Nullable><TreatWarningsAsErrors>false</TreatWarningsAsErrors><ImplicitUsings>enable</ImplicitUsings><Optimize>true</Optimize></PropertyGroup>
<ItemGroup><ProjectReference Include="../Tools/Relay.Tools/Relay.Tools.csproj"/></ItemGroup></Project>
X
cat > P.cs <<'X'
using Relay.Tools; using Relay.Tools.Matrix;
_ = Relay.Content.MatchMaps.Crossroads;
const int N=8000; var j=Roster.All[0];
foreach (var h in Roster.All) {
  PingRow fair=null;
  foreach (var t in new LagSwitch[]{null, LagSwitch.All[8], LagSwitch.All[9]}) {
    var d=new PingDuel[N];
    Parallel.For(0,N,i=>d[i]=PingDuel.Play(new PingSide(h,20,t),new PingSide(j,20),(ulong)(20001+i)));
    var row=new PingRow(t?.Name??"equal",h.Id,j.Id,d,fair); fair??=row;
    Console.WriteLine($"{row} guards {d.Average(x=>x.A.Guards):0.00} blocks {d.Average(x=>x.A.Blocks):0.00} | foe guards {d.Average(x=>x.B.Guards):0.00} blocks {d.Average(x=>x.B.Blocks):0.00} ticks {d.Average(x=>x.Ticks):0}");
  }
}
X
dotnet run -c Debug 2>&1
