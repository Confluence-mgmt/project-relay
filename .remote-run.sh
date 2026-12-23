git clone -q https://github.com/Confluence-mgmt/project-relay /tmp/main; (cd /tmp/main; git log -1 --oneline)
for tree in "$PWD" /tmp/main; do d=/tmp/lab-$(basename $tree); mkdir -p $d; cd $d
cat > Lab.csproj <<X
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>disable</Nullable><Optimize>true</Optimize></PropertyGroup>
<ItemGroup><ProjectReference Include="$tree/Tools/Relay.Tools/Relay.Tools.csproj"/></ItemGroup></Project>
X
cat > P.cs <<'X'
using Relay.Tools; using Relay.Tools.Matrix;
_ = Relay.Content.MatchMaps.Crossroads; const int N=960;
foreach (int ms in new[]{30,80,140}) {
  var all=new Dictionary<string,(int g,int b)[]>(); foreach(var h in Roster.All) all[h.Id]=new (int,int)[N];
  for(int a=0;a<3;a++) for(int b=a;b<3;b++) { var A=Roster.All[a]; var B=Roster.All[b]; var d=new PingDuel[N];
    Parallel.For(0,N,i=>d[i]=PingDuel.Play(new PingSide(A,ms),new PingSide(B,ms),(ulong)(1+i)));
    for(int i=0;i<N;i++){ all[A.Id][i].g+=d[i].A.Guards; all[A.Id][i].b+=d[i].A.Blocks; all[B.Id][i].g+=d[i].B.Guards; all[B.Id][i].b+=d[i].B.Blocks; }
    string R(Func<PingDuel,PingOutcome> f)=>$"{d.Sum(x=>f(x).Guards)} guards {100.0*d.Sum(x=>f(x).Blocks)/Math.Max(1,d.Sum(x=>f(x).Guards)):0.0}%";
    Console.WriteLine($"{ms} ms {A.Id} {R(x=>x.A)} against {B.Id} {R(x=>x.B)}");
  }
  foreach(var h in Roster.All) { var x=all[h.Id]; Console.Write($"{ms} ms {h.Id}: {x.Sum(v=>v.g)} guards, {100.0*x.Sum(v=>v.b)/x.Sum(v=>v.g):0.0}% block.");
    foreach(int size in new[]{16,32,64}) { var p=x.Chunk(size).Select(c=>(g:c.Sum(v=>v.g),b:c.Sum(v=>v.b))).ToArray(); var q=p.Select(v=>100.0*v.b/v.g).ToArray(); double m=q.Average();
      Console.Write($" | {size} duels: {p.Average(v=>v.g):0} guards, spread {Math.Sqrt(q.Average(v=>(v-m)*(v-m))):0.0}, least {q.Min():0}%"); } Console.WriteLine(); }
}
X
dotnet run -c Debug 2>&1 | tee out.txt; cd - >/dev/null; done
