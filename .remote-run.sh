export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
mkdir -p Tests/Diag
cat > Tests/Diag/Diag.csproj <<'E'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><TreatWarningsAsErrors>false</TreatWarningsAsErrors></PropertyGroup>
<ItemGroup><ProjectReference Include="../../Tools/Relay.Tools/Relay.Tools.csproj" /></ItemGroup></Project>
E
cat > Tests/Diag/P.cs <<'E'
using Relay.Client; using Relay.Content; using Relay.DevNet; using Relay.Server; using Relay.Sim; using Relay.Tools;
foreach (bool own in new[]{true,false}) for(ulong seed=1;seed<=3;seed++){ var log=new List<string>(); var st=new MatchSettings{MatchId=1,Seed=seed,StartPlayers=6,PracticeKit=true,TickLimit=5400,Map=MatchMaps.FullCrossroads}; var host=new MatchHost(st,log.Add); var ps=new List<DuelPlayer>();
 for(int s=0;s<6;s++){ var (a,b)=MemoryChannel.CreatePair(new LinkConditions(40,5,20,20),seed*10+(ulong)s); host.Add(b); ps.Add(new DuelPlayer(new MatchClient(a,1,s,own?new OwnHeroRules(st.Heroes,st.Map!.Map):null),seed)); }
 for(long now=0;now<400_000&&host.State!=HostState.Done;now+=10){ foreach(var p in ps)p.Update(now); host.Advance(now);}    
 Console.WriteLine($"own {own} seed {seed}: tick {host.World.Tick} {host.Result?.Outcome} {host.Result?.Reason} ranks {string.Join(",",host.World.Heroes.Select(h=>$"{h.Rank}:{h.Hp}/{h.MaxHp}"))}"); foreach(var l in log.Where(l=>!l.Contains("takes seat")&&!l.Contains("gone")).Take(5)) Console.WriteLine("   "+l); }
E
dotnet run --project Tests/Diag 2>&1 | tail -40
