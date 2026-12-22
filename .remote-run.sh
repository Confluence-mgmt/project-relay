run() { mkdir -p $1/x; cat > $1/x/x.csproj <<X
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup><ItemGroup><ProjectReference Include="../Tools/Relay.Tools/Relay.Tools.csproj" /></ItemGroup></Project>
X
cat > $1/x/p.cs <<'P'
using Relay.Tools; using Relay.Client; using Relay.DevNet; using Relay.Server; using Relay.Sim;
foreach (var r in DuelReport.Play(30,1,true)) Console.WriteLine(r);
foreach (int rtt in new[]{80,140}) { var why=new Dictionary<string,(int n,long mm)>();
for (ulong seed=1; seed<=100; seed++) {
 var settings=new MatchSettings{MatchId=1,Seed=seed,PracticeKit=true,TickLimit=3600}; var host=new MatchHost(settings); var rules=new OwnHeroRules(settings.Heroes,settings.Map?.Map); var players=new List<DuelPlayer>(); var snaps=new List<(int seat,int tick,int mm)>();
 foreach (int seat in new[]{0,3}) { var (near,far)=MemoryChannel.CreatePair(new LinkConditions(rtt/2,5,20),seed*100+(ulong)seat); host.Add(far); var p=new DuelPlayer(new MatchClient(near,1,seat,rules),seed); int s=seat; p.Client.Own!.Corrected+=c=>{ if(c.IsSnap) snaps.Add((s,c.Tick,c.SizeMm)); }; players.Add(p);} 
 var casts=new List<(int seat,AbilitySlot slot,int start)>(); var pos=new Dictionary<int,(Vec2,Vec2)>();
 for (long now=0; host.State!=HostState.Done && now<240000; now+=5) { foreach(var p in players) p.Update(now); host.Advance(now); pos[host.World.Tick]=(host.World.Heroes[0].Position,host.World.Heroes[3].Position); foreach(int st in new[]{0,3}) if(host.World.Heroes[st].Cast is ActiveCast c && !casts.Contains((st,c.Slot,c.StartTick))) casts.Add((st,c.Slot,c.StartTick)); }
 foreach (var (seat,tick,mm) in snaps) { string w=""; foreach (int st in new[]{seat,3-seat}) { var l=casts.Where(c=>c.seat==st && c.start<=tick+6 && c.start>tick-14 && c.slot is AbilitySlot.E or AbilitySlot.R).OrderBy(c=>c.start).LastOrDefault(); w+=(st==seat?"own ":" foe ")+(l==default?"-":l.slot.ToString()); }
  var d=pos.TryGetValue(tick,out var q)?(int)(q.Item1-q.Item2).Length:0; w+=d<1100?" touching":" apart"; var o=why.GetValueOrDefault(w); why[w]=(o.n+1,o.mm+mm); } }
Console.WriteLine($"== {rtt} ms"); foreach (var k in why.OrderByDescending(k=>k.Value.n)) Console.WriteLine($"{k.Value.n,4}  {k.Key}  mean {k.Value.mm/k.Value.n} mm"); }
P
(cd $1/x && dotnet run 2>&1 | grep -v "^$" | tail -45); }
git fetch -q --depth 1 origin main && git worktree add -q /tmp/main FETCH_HEAD
run "$PWD" > /tmp/mine & run /tmp/main; wait; echo "=== MINE"; cat /tmp/mine
