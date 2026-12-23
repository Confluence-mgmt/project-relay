cat > Tests/Relay.Client.Tests/ZzServerBytes.cs <<'E'
using System.Diagnostics; using Relay.Content; using Relay.DevNet; using Relay.Protocol; using Relay.Server; using Relay.Sim; using Xunit.Abstractions;
namespace Relay.Client.Tests { public class ZzServerBytes { readonly ITestOutputHelper o; public ZzServerBytes(ITestOutputHelper o)=>this.o=o;
 [Fact] public void Measure_(){ var heroes=HeroPicks.Of("jinwoo,braum,kite").ToArray(); var map=MatchMaps.FullCrossroads;
  MatchReplay replay=null!;
  { var world=new WorldState(1,heroes); var host=new MatchHost(new MatchSettings{MatchId=7,StartPlayers=1,Map=map,Heroes=heroes,Bots=BotSkill.Regular},_=>{},new Simulation(world,new StageSet(),map.Map));
    var (near,far)=MemoryChannel.CreatePair(new LinkConditions(0),1); host.Add(far); var client=new MatchClient(near,7,0); 
    for(long now=33;now<360_000;now+=33){ client.Update(now); host.Advance(now); } replay=host.ToReplay(); }
  foreach (var kind in new[]{"sim warm","sim","sim","sim"}) { var sim=new Simulation(new WorldState(replay.Seed,heroes),new StageSet(),map.Map); 
    typeof(Simulation).GetProperty("IsTickReused")?.SetValue(sim,true);
    var arrived=new List<StampedCommand>(); int next=0; long made=0; int ticks=0; var clock=new Stopwatch(); var worst=0L;
    for(int t=0;t<replay.FinalTick;t++){ arrived.Clear(); while(next<replay.Commands.Count&&replay.Commands[next].ReadTick==t) arrived.Add(replay.Commands[next++].Stamped);
      long b=GC.GetAllocatedBytesForCurrentThread(); clock.Start(); sim.Step(arrived); clock.Stop(); long m=GC.GetAllocatedBytesForCurrentThread()-b; if(t>=1800){ made+=m; ticks++; } }
    o.WriteLine($"ZZ {kind}: {made/Math.Max(1,ticks)} bytes a tick, {clock.Elapsed.TotalMilliseconds*1000/replay.FinalTick:0.0} us a tick, {replay.FinalTick} ticks, checksum {ReplayVerifier.Checksum(sim.World)}"); }
 } } }
E
dotnet test Tests/Relay.Client.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~ZzServer" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|^ .*ZZ|Failed" | sort -u | cut -c1-250
