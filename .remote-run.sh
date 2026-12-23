set +e
git fetch -q --depth 1 origin main && git worktree add -q /tmp/base FETCH_HEAD
cat > /tmp/P.cs <<'X'
using Relay.Sim; using Relay.Tools;
var rs=MatchReport.Play(400,6600,BotSkill.Regular,BotSkill.Regular);
var all=rs.SelectMany(r=>new[]{0,2,3,5}.Select(s=>(r.Seed,s,Rate:r.LastHits[s]/(double)(r.Ticks/1800),Deaths:r.Deaths[s],Spec:SpecOf(r,s)))).OrderBy(x=>x.Rate).ToArray();
Console.WriteLine($"below 2 a minute: {all.Count(x=>x.Rate<2)} of {all.Length}, in {all.Where(x=>x.Rate<2).Select(x=>x.Seed).Distinct().Count()} of {rs.Count} matches, average {all.Average(x=>x.Rate):0.00}");
foreach(var x in all.Take(8))Console.WriteLine(x);
foreach(var g in all.GroupBy(x=>x.Spec))Console.WriteLine($"{g.Key} average {g.Average(x=>x.Rate):0.00} below {g.Count(x=>x.Rate<2)} of {g.Count()}");
static string SpecOf(MatchRecord r,int s){var p=typeof(MatchRecord).GetProperty("Specs");return p==null?"-":((IReadOnlyList<HeroSpec>)p.GetValue(r)!)[s].Upgrade.ToString();}
X
for d in $PWD /tmp/base; do mkdir -p $d/R/h; cp /tmp/P.cs $d/R/h/; cat > $d/R/h/h.csproj <<'X'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><TreatWarningsAsErrors>false</TreatWarningsAsErrors><RestorePackagesWithLockFile>false</RestorePackagesWithLockFile></PropertyGroup><ItemGroup><ProjectReference Include="../../Tools/Relay.Tools/Relay.Tools.csproj" /></ItemGroup></Project>
X
echo "== $d"; (cd $d/R/h; dotnet run -c Release 2>&1 | grep -v warn | tail -14); done
