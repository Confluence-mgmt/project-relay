export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/b.py <<'E'
import subprocess,re
C='Game/Packages/com.relay.client/Runtime/Client/'
B=[
("real hits","NoOutcomes.cs","public void ResolveHits(WorldState world, TickData tick) { }","public void ResolveHits(WorldState world, TickData tick) => _combat.ResolveHits(world, tick);"),
("real strikes and shots","NoOutcomes.cs","public void ReleaseCasts(WorldState world, TickData tick) { }","public void ReleaseCasts(WorldState world, TickData tick) => _casting.ReleaseCasts(world, tick);"),
("statuses not loaded","OwnHero.cs","hero.Statuses = statuses;",""),
("dash stopped not loaded","OwnHero.cs","aim, cast.DashStopped)","aim, false)"),
("refusal does not clear kept","OwnHero.cs","if (_kept?.Order.Sequence == refused.Sequence) _kept = null;",""),
("kept ignores stun","OwnHero.cs","if (status.Kind == StatusKind.Stun) return false;","{ }"),
("no clock jump","LeadClock.cs","Math.Abs(wanted - Now) > JumpTicks || ",""),
("no trimming","LeadClock.cs","(samples.Sum() - samples.Max() - samples.Min()) / (samples.Count - 2)","samples.Sum() / samples.Count"),
("packets by clock","MatchClient.cs","int? tick = Own?.SendTick;","int? tick = null;"),
("replaced order not withdrawn","MatchClient.cs","Own?.Withdraw(_orders[_orders.Count - 1]);",""),
("MaxAhead 60","OwnHero.cs","MaxAheadTicks = 20","MaxAheadTicks = 60"),
("real lane, camp, economy, ending","OwnHero.cs",", Lanes = none, Camps = none, Economy = none, Ending = none",""),
("structures placed","OwnHero.cs","            _world.Tick = 1;\n",""),
("enemy dash ignored","OwnHero.cs","_dashes[hero.Seat] is Dash dash && dash.EndTick > snapshot.Tick","_dashes[hero.Seat] is Dash dash && dash.EndTick > int.MaxValue - 1"),
("enemy dash 1 tick long","OwnHero.cs","to - (int)ticks + dash.Ticks, step)","to - (int)ticks + dash.Ticks + 3, step)"),
("fault gets out","OwnHero.cs","                LastFault = e;","                LastFault = e; throw;"),
("slow join believed","LeadClock.cs","ticks > BelievedRoundTrip ? UsualRoundTrip : ticks","ticks"),
("start tick moves","OwnHero.cs","Math.Abs(a - b) <= SameStartTicks ? shown : start","Math.Abs(a - b) <= SameStartTicks ? start : start"),
]
def t(p,f):
    r=subprocess.run(['dotnet','test','Tests/'+p,'--nologo','--filter',f],capture_output=True,text=True); o=r.stdout+r.stderr
    e=re.findall(r'error (?:CS|xU).*',o)
    return r.returncode,('BUILD '+e[0][:140] if e else ', '.join(dict.fromkeys(re.findall(r'Failed Relay\S*\.(\w+)',o))))
P=('Relay.Client.Tests','FullyQualifiedName~PredictionTests'); D=('Relay.Tools.Tests','FullyQualifiedName~DuelReportTests')
print('base',t(*P),t(*D),flush=True)
for n,f,a,b in B:
    s=open(C+f).read()
    if s.count(a)!=1: print('??',n,s.count(a),flush=True); continue
    open(C+f,'w').write(s.replace(a,b))
    c,o=t(*P)
    if c==0: c,o=t(*D); o='duel: '+o
    print(('CAUGHT ' if c else 'MISSED ')+n+' | '+(o if c else ''),flush=True)
    open(C+f,'w').write(s)
E
python3 /tmp/b.py
mkdir -p Tests/Diag
cat > Tests/Diag/Diag.csproj <<'E'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><TreatWarningsAsErrors>false</TreatWarningsAsErrors></PropertyGroup>
<ItemGroup><ProjectReference Include="../../Tools/Relay.Tools/Relay.Tools.csproj" /></ItemGroup></Project>
E
cat > Tests/Diag/P.cs <<'E'
using System.Diagnostics; using Relay.Client; using Relay.Content; using Relay.DevNet; using Relay.Server; using Relay.Sim; using Relay.Tools;
DuelReport.Print(Console.Out, DuelReport.Play(40,1,true));
DuelReport.Print(Console.Out, DuelReport.Play(100,1000,true));
foreach (int jit in new[]{5,200}) { int snaps=0,corr=0,ticks=0,faults=0,thrown=0; double sum=0,max=0; long n=0,bytes=0; var tag="";
 for(ulong seed=1;seed<=3;seed++){ var st=new MatchSettings{MatchId=1,Seed=seed,StartPlayers=6,PracticeKit=true,TickLimit=5400,Map=MatchMaps.FullCrossroads}; var host=new MatchHost(st); var rules=new OwnHeroRules(st.Heroes,st.Map!.Map); var ps=new List<DuelPlayer>();
  for(int s=0;s<6;s++){ var (a,b)=MemoryChannel.CreatePair(new LinkConditions(40,jit,20,20),seed*10+(ulong)s); host.Add(b); ps.Add(new DuelPlayer(new MatchClient(a,1,s,rules),seed)); }
  var sw=new Stopwatch(); for(long now=0;now<400_000&&host.State!=HostState.Done;now+=10){ foreach(var p in ps){ long g=GC.GetAllocatedBytesForCurrentThread(); sw.Restart(); try{p.Client.Update(now);}catch(Exception e){ if(thrown++==0)Console.WriteLine(e);} sw.Stop(); bytes+=GC.GetAllocatedBytesForCurrentThread()-g; n++; sum+=sw.Elapsed.TotalMilliseconds; max=Math.Max(max,sw.Elapsed.TotalMilliseconds); p.Update(now);} host.Advance(now);}    
  foreach(var p in ps){ snaps+=p.Client.Own!.Snaps; corr+=p.Client.Own.Corrections; faults+=p.Client.Own.Faults; if(p.Client.Own.LastFault!=null) tag=p.Client.Own.LastFault.ToString(); } ticks+=6*host.World.Tick; Console.WriteLine($"  end tick {host.World.Tick} {host.Result?.Outcome}"); }
 Console.WriteLine($"full map six bots jitter {jit}: {ticks/30} s, snaps {snaps}, corr {corr}, faults {faults}, thrown {thrown}, avg {sum/n:0.000} ms max {max:0.0}, {bytes/n} bytes a frame {tag}"); }
E
dotnet run --project Tests/Diag 2>&1 | tail -30
