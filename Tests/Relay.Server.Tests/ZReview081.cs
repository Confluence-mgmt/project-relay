using System.Reflection;
using Relay.Content; using Relay.Protocol; using Relay.Sim; using Xunit.Abstractions;
namespace Relay.Server.Tests {
public class ZReview081 {
  readonly ITestOutputHelper _o; public ZReview081(ITestOutputHelper o)=>_o=o;
  static MatchMap Map => MatchMaps.FullCrossroads.Map;
  static MatchSettings S(string skill, int seed, params string[] more) => DevServer.Read(new[]{"--map","full","--bots",skill,"--match","7","--seed",$"{seed}"}.Concat(more).ToArray(), out _, out _);
  static object F(object o, string n){ for (var t=o.GetType(); t!=null; t=t.BaseType) { var f=t.GetField(n, BindingFlags.NonPublic|BindingFlags.Instance); if (f!=null) return f.GetValue(o)!; } throw new Exception(n); }
  static void Trim(RawClient c){ if (c.Received.Count>500) c.Received.RemoveRange(0,400); if (c.Packets.Count>500) c.Packets.RemoveRange(0,400); if (c.Views.Count>400) c.Views.RemoveRange(0,200);}

  // Same twin idea over whole matches, all strengths, and it goes on after a difference by copying nothing: one difference is reported per seat.
  [Fact] public void Twins() {
    foreach (var skill in new[]{BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong}) for (int seed=1; seed<=8; seed++) {
      var sim=new Simulation(new WorldState((ulong)seed, S(skill.Name,seed).Heroes), Map); var w=sim.World;
      BotPlayer N(int s)=>BotSeats.NewBot(s,skill,(ulong)seed,0);
      var real=new MatchBots(Map, Enumerable.Range(0,6).Select(N).ToArray());
      var twins=Enumerable.Range(0,6).Select(s=>new MatchBots(Map,new[]{N(s)})).ToArray();
      var sight=new Dictionary<(Team,int,int),bool>(); var parted=new string?[6]; int gaps=0, looks=0, swallowed=0, recalls=0, home=0, orders=0; var lastSaw=new bool[6,6];
      var gapSet=new HashSet<(int,int,int)>();
      while(!w.IsOver) {
        for(int s=0;s<6;s++){ var t=s<3?Team.Red:Team.Blue; sight[(t,s,w.Tick)]=w.Heroes[s].IsAlive&&TeamSight.Sees(w,Map.Sight,t,w.UnitAt(s)); }
        var before=real.Bots.Select(b=>(int)typeof(BotMemory).GetProperty("NextRecallTick",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(b.Memory)!).ToArray();
        for(int s=0;s<6;s++) if (real.Bots[s].Looks(w.Tick)) for(int f=0;f<6;f++) { if (w.Heroes[f].Team==w.Heroes[s].Team) continue; bool now=sight[(w.Heroes[s].Team,f,w.Tick)];
            if (now && lastSaw[s,f] && w.Heroes[f].Cast is ActiveCast c && c.StartTick>w.Tick-skill.ThinkTicks && !sight[(w.Heroes[s].Team,f,Math.Min(w.Tick,c.StartTick+1))]) gapSet.Add((s,f,c.StartTick));
            lastSaw[s,f]=now; }
        var o=real.Think(w).Select(x=>x.Command).ToArray(); orders+=o.Length;
        for(int s=0;s<6;s++){ int now=(int)typeof(BotMemory).GetProperty("NextRecallTick",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(real.Bots[s].Memory)!; if(now!=before[s]&&!o.Any(c=>c.Seat==s&&c.Verb==Verb.Recall)) swallowed++; }
        for(int s=0;s<6;s++){ if(parted[s]!=null) continue; var told=twins[s].Bots[0].Looks(w.Tick)?Lie(w,s,sight):w; var e=twins[s].Think(told).Select(x=>x.Command).ToArray(); var r=o.Where(c=>c.Seat==s).ToArray();
          if(!e.SequenceEqual(r)) parted[s]=$"seat {s} tick {w.Tick} real {string.Join(',',r.Select(c=>c.Verb))} twin {string.Join(',',e.Select(c=>c.Verb))}"; }
        var tick=sim.Step(o.Select(c=>new StampedCommand(w.Tick,c)).ToArray());
        recalls+=tick.Announcements.Count(a=>a.Kind==MatchEventKind.RecallStarted); home+=tick.Announcements.Count(a=>a.Kind==MatchEventKind.RecallEnded&&a.Amount==1);
      }
      _o.WriteLine($"{skill} {seed}: end {w.Tick} orders {orders} recalls {recalls} home {home} swallowed {swallowed} casts known through a gap {gapSet.Count}; parted: {string.Join("; ",parted.Where(p=>p!=null))}");
    }
  }
  static WorldState Lie(WorldState world,int seat,Dictionary<(Team,int,int),bool> sight){
    var other=world.Clone(); var team=world.Heroes[seat].Team;
    foreach(var hero in other.Heroes){ if(hero.Seat==seat) continue;
      for(int k=0;k<4;k++) hero.Abilities[k]=new AbilityState(0,world.Tick+77,world.Tick+77);
      hero.Order=OrderKind.Hold; hero.OrderTargetId=0; hero.MoveGoal=null; hero.AttackReadyTick=world.Tick+99; hero.Windup=null; hero.Route=Array.Empty<Vec2>(); hero.RecallStartTick=null;
      hero.Statuses=new[]{new Status(StatusKind.Stun,4,0,world.Tick+30)};
      if(hero.Team!=team&&hero.Cast is ActiveCast c&&!sight[(team,hero.Seat,c.StartTick+1)]) hero.Cast=null;
      if(hero.Team==team||!hero.IsAlive||sight[(team,hero.Seat,world.Tick)]) continue;
      hero.Hp=1; hero.Rank=6; var p=hero.Position; hero.Position=CrossroadsMap.Spawns[hero.Seat]; if(TeamSight.Sees(other,Map.Sight,team,other.UnitAt(hero.Seat))) hero.Position=p; }
    return other; }

  sealed class Bad:IBotMode{ public int Desire(BotScene s)=>throw new InvalidOperationException("bad bot"); public BotWish Act(BotScene s)=>default; }
  [Fact] public void One_bad_bot() {
    foreach (int bad in new[]{-1,1,5}) {
      var rig=new HostRig(S("regular",1)); rig.Seat(0); var seats=F(rig.Host,"_bots"); 
      var bots=Enumerable.Range(1,5).Select(s=> s==bad? new BotPlayer(s,MatchBots.RoleOf(s),BotSkill.Regular,1,"x",new IBotMode[]{new Bad()}):BotSeats.NewBot(s,BotSkill.Regular,1,0)).ToArray();
      seats.GetType().GetField("_playing",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(seats,new MatchBots(Map,bots));
      rig.Run(120_000); var c=rig.Host.ToReplay().Commands;
      _o.WriteLine($"bad seat {bad}: orders in two minutes {string.Join(' ',Enumerable.Range(0,6).Select(s=>c.Count(x=>x.Stamped.Command.Seat==s&&x.ReadTick>20)))}, {rig.Host.State}, log lines {rig.Log.Count(l=>l.Contains("fail"))}");
    } }

  // The human's bytes with bots in the server, and with five clients who send the same orders at the same time.
  [Fact] public void Same_bytes() {
    const int T=9000; int over=0,most=0; List<(long,string)> A, B; Command[] script;
    Action<RawClient> Log(HostRig[] r,List<(long,string)> to){ int n=0; return c=>{ for(;n<c.Packets.Count;n++) to.Add((r[0].Now,Convert.ToHexString(c.Packets[n]))); }; }
    { var h=new HostRig[1]; h[0]=new HostRig(S("strong",3)); A=new(); for(int i=0;i<5;i++) h[0].Run(300); var c=h[0].Connect(RawClient.JoinFor(0)); c.Acknowledges=true; var log=Log(h,A); var play=Human(); c.EachUpdate=x=>{log(x);play(x);}; var fb=typeof(MatchHost).GetField("_bots",BindingFlags.NonPublic|BindingFlags.Instance)!; var held=fb.GetValue(h[0].Host); fb.SetValue(h[0].Host,null); while(h[0].Host.World.Tick<2) h[0].Run(5); fb.SetValue(h[0].Host,held); while(h[0].Host.World.Tick<T) h[0].Run(5); script=h[0].Host.ToReplay().Commands.Select(x=>x.Stamped.Command).Where(x=>x.Seat!=0).ToArray(); }
    { var h=new HostRig[1]; h[0]=new HostRig(new MatchSettings{MatchId=7,Seed=3,StartPlayers=6,Map=MatchMaps.FullCrossroads,Heroes=S("strong",3).Heroes}); B=new(); var rig=h[0];
      var views=(System.Collections.IList)F(rig.Host,"_views");
      for(int s=1;s<6;s++){ var c=rig.Seat(s); var mine=new Queue<Command>(script.Where(x=>x.Seat==s)); var names=F(views[s<3?0:1]!,"_names"); var m=names.GetType().GetMethod("NameOf")!;
        c.EachUpdate=x=>{ Trim(x); while(mine.Count>0&&rig.Host.State==HostState.Playing&&mine.Peek().ClientTick<=rig.Host.World.Tick){ var q=mine.Dequeue(); if(Math.Abs((long)q.AimXMm)>2*Crossroads.HalfWidthMm||Math.Abs((long)q.AimYMm)>2*Crossroads.HalfHeightMm){ over++; most=Math.Max(most,Math.Max(Math.Abs(q.AimXMm),Math.Abs(q.AimYMm))); q=new Command(q.Seat,q.Sequence,q.ClientTick,q.Verb,q.TargetId,q.AimXMm/20,q.AimYMm/20);} x.Send(new CommandMessage(7,new[]{new CommandIntent(q.Sequence,q.ClientTick,q.Verb,q.TargetId==0?0:(int)m.Invoke(names,new object[]{q.TargetId})!,q.AimXMm,q.AimYMm)})); } }; }
      var me=rig.Connect(RawClient.JoinFor(0)); me.Acknowledges=true; var log=Log(h,B); var play=Human(); me.EachUpdate=x=>{log(x);play(x);}; while(rig.Host.World.Tick<T) rig.Run(100); }
    int same=0; while(same<Math.Min(A.Count,B.Count)&&A[same]==B[same]) same++;
    _o.WriteLine($"{over} aims a client could not send, biggest {most}. with bots {A.Count} messages, with five clients {B.Count}, the same in bytes, order and time up to message {same}"+(same<Math.Min(A.Count,B.Count)?$"\n{A[same]}\n{B[same]}":""));
  }
  static Action<RawClient> Human(){ int q=0,next=0; return c=>{ if(c.Views.Count==0||c.Views[^1].Tick<next) return; var v=c.Views[^1]; next=v.Tick+15; if(v.Tick==0||!(v.Find(1) is HeroSnapshot me)||me.Hp==0) return;
     var f=v.Match!.Units.Where(u=>u.Team==Team.Red&&u.Hp>0&&!EntityIds.IsStructure(u.Id)&&(u.Position-me.Position).Length<9000).ToList();
     if(f.Count>0) c.Order(++q,Verb.AttackTarget,target:f.OrderBy(u=>(u.Position-me.Position).LengthSquared).First().Id); else c.Order(++q,Verb.Move,x:0,y:26000); }; }

  // People come and go as they like, on any seat, two at once on one seat too.
  [Fact] public void Come_and_go() {
    for(int seed=1;seed<=12;seed++){ var r=new Random(seed); var rig=new HostRig(S("strong",seed)); rig.Seat(0); var here=new List<(RawClient C,int Seat,int[] N)>(); int joins=0,twice=0,orders=0,refused=0;
      while(rig.Host.State==HostState.Playing&&rig.Host.World.Tick<9000){ int act=r.Next(6);
        if(act<3&&here.Count<4){ int seat=1+r.Next(5); bool held=rig.Host.TakenSeats[seat]; var c=rig.Connect(RawClient.JoinFor(seat)); c.Acknowledges=true; rig.Run(100); if(held){twice++; Assert.Contains(c.Received,m=>m is JoinRefusedMessage);} else {joins++; Assert.Contains(c.Received,m=>m is SeatMessage); Assert.False(rig.Host.BotSeats[seat]); here.Add((c,seat,new int[1]));} }
        else if(act==3&&here.Count>0){ int i=r.Next(here.Count); here[i].C.Channel.Close(); here.RemoveAt(i); }
        else foreach(var (c,seat,n) in here){ int t=rig.Host.World.Tick; bool rec=r.Next(3)==0; c.Order(++n[0],rec?Verb.Recall:r.Next(4)==0?Verb.CastQ:Verb.Move,x:rec?0:r.Next(-60000,60000),y:rec?0:r.Next(-20000,20000)); orders++; rig.Run(70); var got=rig.Host.ToReplay().Commands.Where(x=>x.ReadTick>=t&&x.Stamped.Command.Seat==seat).ToArray(); Assert.Single(got); if(n[0]!=c.Views[^1].LastSequence) { rig.Run(70); Assert.Equal(n[0],c.Views[^1].LastSequence);} }
        rig.Run(r.Next(4)==0?r.Next(5000,14000):r.Next(50,2500)); }
      var v=ReplayVerifier.Verify(rig.Host.ToReplay(),RulesVersion.Current,MatchMaps.FullCrossroads);
      _o.WriteLine($"seed {seed}: joins {joins} doubles {twice} orders {orders} {rig.Host.State} tick {rig.Host.World.Tick} {v.Outcome} fails {rig.Log.Count(l=>l.Contains("fail")||l.Contains("cannot"))}"); } }
}}
