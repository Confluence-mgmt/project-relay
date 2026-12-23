using System.Diagnostics; using System.Reflection; using Relay.Sim; using Relay.Tools; using Relay.Content;
const int S = 30, M = 1800;
var map = MatchMaps.FullCrossroads.Map; map.MakeAll();
var reg = BotSkill.Regular;
Team Oth(Team t) => t == Team.Blue ? Team.Red : Team.Blue;
void Set(object o, string f, object v) { var t=o.GetType(); var p=t.GetProperty(f, (BindingFlags)52|BindingFlags.Public); if(p!=null&&p.SetMethod!=null){p.SetValue(o,v);return;} t.GetField(f,(BindingFlags)52|BindingFlags.Public).SetValue(o,v); }
BotPlayer[] Crew(BotSkill sk, ulong seed, IEnumerable<int> seats, Func<int,IReadOnlyList<IBotMode>> m = null) => seats.Select(s => new BotPlayer(s, MatchBots.RoleOf(s), sk, seed, $"{(s<3?"a":"b")}-{s%3}", m?.Invoke(s))).ToArray();
string Cmd(StampedCommand c) { var k=c.Command; return $"{k.Seat} {k.Sequence} {k.Verb} {k.TargetId} {k.AimXMm} {k.AimYMm}"; }
switch (args[0]) {
 case "report": { ulong seed=ulong.Parse(args[1]); int n=int.Parse(args[2]); var sw=Stopwatch.StartNew();
   var a = args.Length>3? BotSkill.Find(args[3]):reg; var b = args.Length>4? BotSkill.Find(args[4]):a;
   MatchReport.Print(Console.Out, MatchReport.Play(n, seed, a, b)); Console.WriteLine($"took {sw.Elapsed.TotalSeconds:0}s"); break; }
 case "stats": Stats(ulong.Parse(args[1]), int.Parse(args[2])); break;
 case "cheat": Parallel.For(0, int.Parse(args[1]), i => Cheat((ulong)((args.Length>2?int.Parse(args[2]):900)+i))); break;
 case "trace": Trace(ulong.Parse(args[1]), int.Parse(args[2])); break;
 case "siege": Siege(int.Parse(args[1])); break;
 case "odd": Odd(); break;
 case "perf": Perf(); break;
 case "assault": Assault(ulong.Parse(args[1]), int.Parse(args[2])); break;
 case "watch": Watch(ulong.Parse(args[1])); break;
 case "marks": Marks(ulong.Parse(args[1]), int.Parse(args[2])); break;
}
void Stats(ulong seed, int n) {
  var L = new object(); var o = new List<(MatchRecord r,int[] gold,int raw,int taken,int others,int worst,int firstGate,Team? fgOwner,int firstRaw,int firstTaken,Dictionary<string,long> dmg,int[] lh,int[] camps,int coreDmg,int[] dead,int maxRankAt)>();
  Parallel.For(0,n,i=>{
    var a=new BotCrewSheet("a",reg); var b=new BotCrewSheet("b",reg);
    int raw=0,taken=0,others=0,fg=-1,fr=-1,ft=-1,coreDmg=0; Team? fo=null; var gold=new int[6]; var leads=new List<int>(); var d=new Dictionary<string,long>(); var lh=new int[6]; var camps=new int[6]; var dead=new int[6]; int r6=-1; WorldState w=null;
    void W(Simulation sim, TickData t){ w=sim.World; int now=w.Tick-1;
      foreach(var e in t.Announcements){ if(e.Kind==MatchEventKind.GoldEarned) gold[e.UnitId-1]+=e.Amount; if(e.Kind==MatchEventKind.GoldEarned&&EntityIds.IsHero(e.OtherId)&&e.Amount==GoldRules.LastHit(UnitKind.Hero)){taken++; if(ft<0)ft=now;} if(e.Kind==MatchEventKind.RankReached&&e.Amount==6&&r6<0)r6=now;}
      foreach(var x in t.Deaths){ if(x.Kind==UnitKind.Hero){dead[x.VictimId-1]++; if(EntityIds.IsHero(x.KillerId)){raw++; if(fr<0)fr=now;} else others++;} if(x.Kind==UnitKind.Gate&&fg<0){fg=now;fo=x.Team;} if(EntityIds.IsHero(x.KillerId)){ if(x.Kind==UnitKind.Camp)camps[x.KillerId-1]++; else if(x.Kind!=UnitKind.Hero&&x.Kind!=UnitKind.Gate&&x.Kind!=UnitKind.Core) lh[x.KillerId-1]++; } }
      foreach(var e in t.Events) if(e.Kind==SimEventKind.Damage&&EntityIds.IsStructure(e.TargetId)){ string who=EntityIds.IsHero(e.SourceId)?"hero":"minion"; if((e.TargetId-11)%3==0){coreDmg+=e.Amount; who+=" core";} else who+=" gate"; d[who]=d.GetValueOrDefault(who)+e.Amount; }
      leads.Add(gold[0]+gold[1]+gold[2]-gold[3]-gold[4]-gold[5]); }
    var r=i%2==0?WholeMatch.Play(seed+(ulong)i,a,b,W):WholeMatch.Play(seed+(ulong)i,b,a,W);
    int worst=r.Winner is Team win? Math.Max(0,leads.Max(x=>win==Team.Blue?-x:x)):-1;
    // passive gold is maybe not announced: compare in the end
    lock(L) o.Add((r,gold,raw,taken,others,worst,fg,fo,fr,ft,d,lh,camps,coreDmg,dead,r6)); });
  o=o.OrderBy(x=>x.r.Seed).ToList();
  Console.WriteLine($"== own count seed {seed} n {n}");
  Console.WriteLine($"gold mismatch {o.Count(x=>!x.gold.SequenceEqual(x.r.Gold[^1]))}, lh mismatch {o.Count(x=>!x.lh.SequenceEqual(x.r.LastHits))}, camps {o.Count(x=>!x.camps.SequenceEqual(x.r.Camps))}, deaths {o.Count(x=>!x.dead.SequenceEqual(x.r.Deaths))}, gate {o.Count(x=>x.firstGate!=(x.r.Gates.Count>0?x.r.Gates[0].Tick:-1))}");
  Console.WriteLine($"raw kills {o.Average(x=>x.raw):0.00} takedowns paid {o.Average(x=>x.taken):0.00} others {o.Average(x=>x.others):0.00}; record kills {o.Average(x=>x.r.Takedowns.Sum()):0.00} other {o.Average(x=>x.r.UnpaidDeaths):0.00}");
  int Med(IEnumerable<int> v){var z=v.Where(x=>x>=0).OrderBy(x=>x).ToArray(); return z.Length==0?-1:z[z.Length/2]/S;}
  Console.WriteLine($"median s: end {Med(o.Select(x=>x.r.Ticks))} gate {Med(o.Select(x=>x.firstGate))} rawkill {Med(o.Select(x=>x.firstRaw))} takedown {Med(o.Select(x=>x.firstTaken))}; gate in {o.Count(x=>x.firstGate>=0)}; rank6 in {o.Count(x=>x.maxRankAt>=0)}");
  foreach(int g in new[]{200,400,800}) Console.WriteLine($"winner behind >= {g}: every tick {o.Count(x=>x.worst>=g)}  report {o.Count(x=>x.r.CameBackFrom>=g)} of {o.Count(x=>x.r.Winner!=null)}");
  Console.WriteLine($"core fell {o.Count(x=>x.r.CoreFell)} blue {o.Count(x=>x.r.Winner==Team.Blue)} red {o.Count(x=>x.r.Winner==Team.Red)} draw {o.Count(x=>x.r.Winner==null)} ring {o.Count(x=>x.r.HadOvertime)}; core damaged in {o.Count(x=>x.coreDmg>0)}, >=1500 in {o.Count(x=>x.coreDmg>=1500)}; both gates of a team down {o.Count(x=>x.r.Gates.GroupBy(g=>g.Owner).Any(g=>g.Count()==2))}");
  foreach(var k in o.SelectMany(x=>x.dmg).GroupBy(x=>x.Key)) Console.WriteLine($"  damage per match {k.Key} {k.Sum(x=>x.Value)/n}");
  int up=o.Count(x=>x.r.Winner!=null&&x.fgOwner!=null&&x.fgOwner!=x.r.Winner); Console.WriteLine($"first gate wins {up} of {o.Count(x=>x.r.Winner!=null&&x.fgOwner!=null)}");
  for(int role=0;role<3;role++) Console.WriteLine($"role {role} gold {o.Average(x=>(x.gold[role]+x.gold[role+3])/2.0):0} end");
}
WorldState Hide(WorldState w, Team team, Random rnd, int[] cnt) {
  var o=w.Clone(); var sight=map.Sight;
  Vec2? Spot(int tries){ for(int k=0;k<tries;k++){ var p=new Vec2(rnd.Next(-60000,60000),rnd.Next(-34000,34000)); if(!TeamSight.Sees(o,sight,team,p,true)) return p;} return null; }
  foreach(var h in o.Heroes){ if(h.Team==team) continue;
    o.EconomyMemory.AddGold(h.Seat, rnd.Next(5000));
    for(int s=0;s<4;s++) h.Abilities[s]=new AbilityState(rnd.Next(2),w.Tick+rnd.Next(900),w.Tick+rnd.Next(900));
    h.Order=(OrderKind)rnd.Next(3); h.OrderTargetId=rnd.Next(1,20); h.AttackReadyTick=w.Tick+rnd.Next(99); h.MoveGoal=new Vec2(rnd.Next(9000),1); h.LostTargetId=rnd.Next(1,4); h.Route=new[]{new Vec2(1,1)};
    h.ImmuneEndTick=w.Tick+rnd.Next(2000); o.Seats[h.Seat]=new SeatState(); h.Statuses=rnd.Next(2)==0?new[]{new Status(StatusKind.Stun,1,0,w.Tick+40)}:Array.Empty<Status>(); h.Shields=Array.Empty<Shield>(); h.Windup=null; h.Guard=null; h.BufferedCast=null; h.SpeedBuff=null; h.DamageBuff=null; h.NextBasic=null; h.LostTargetId=5; h.TargetSeenAt=new Vec2(3,3); if(o.EconomyMemory.ContactsOf(h.Seat).Length>0) o.EconomyMemory.ForgetContacts(h.Seat);
    if(!h.IsAlive){ o.EconomyMemory.SetReturnTick(h.Seat,w.Tick+rnd.Next(1,900)); if(Spot(20) is Vec2 z)h.Position=z; continue; }
    if(TeamSight.Sees(w,sight,team,w.UnitAt(h.Seat))) { cnt[1]++; continue; }
    cnt[0]++; h.Hp=rnd.Next(1,1500); h.Rank=rnd.Next(7); h.Cast=rnd.Next(2)==0?new ActiveCast(999,(AbilitySlot)rnd.Next(4),w.Tick-rnd.Next(20),Direction.From(new Vec2(1,1))):null;
    if(Spot(50) is Vec2 p) h.Position=p; h.BrushRevealEndTick=0; }
  int first=w.UnitCount-w.Minions.Length;
  for(int i=0;i<w.Minions.Length;i++){ if(w.Minions[i].Team==team||TeamSight.Sees(w,sight,team,w.UnitAt(first+i))) continue; cnt[2]++;
    o.Minions[i].State=MinionState.Spawn((UnitKind)w.Minions[rnd.Next(w.Minions.Length)].Kind,w.Tick); if(Spot(50) is Vec2 p) o.Minions[i].Place=p; }
  for(int i=0;i<w.Camps.Length;i++){ ref var c=ref o.Camps[i]; { c.State=(CampState)typeof(object).GetMethod("MemberwiseClone",(BindingFlags)36).Invoke(c.State,null); c.State.GetType().GetField(team==Team.Blue?"_redTimer":"_blueTimer",(BindingFlags)36).SetValue(c.State,new CampTimer(CampTimerKind.Returns,w.Tick+rnd.Next(2000))); } bool seen=TeamSight.Sees(w,sight,team,w.Camps[i].Place), homeSeen=TeamSight.Sees(w,sight,team,w.Camps[i].State.Home);
    if(w.Camps[i].IsAlive?seen:homeSeen) continue; cnt[3]++;
    c.State=(CampState)typeof(object).GetMethod("MemberwiseClone",(BindingFlags)36).Invoke(c.State,null);
    // away or here, with any HP: the team cannot know which
    bool here=rnd.Next(2)==0 && !homeSeen; Set(c.State,"Mode",here?CampMode.Calm:CampMode.Away); Set(c.State,"Hp",here?rnd.Next(1,2000):0); Set(c.State,"SpawnTick",here?null:(int?)(w.Tick+rnd.Next(3000)));
    if(here) c.Place=c.State.Home; }
  for(int i=0;i<o.Structures.Length;i++){ /* hp public */ }
  foreach(var _ in Enumerable.Range(0,3)) o.TakeCastId();
  return o; }
void Cheat(ulong seed) {
  foreach(var sk in new[]{BotSkill.Beginner,reg,BotSkill.Strong}) {
  var sim=new Simulation(seed,Mix(seed),map); var w=sim.World; var modes=new Dictionary<string,int>();
  var real=new MatchBots(map,Crew(sk,seed,Enumerable.Range(0,6))); var blue=new MatchBots(map,Crew(sk,seed,Enumerable.Range(0,3))); var red=new MatchBots(map,Crew(sk,seed,Enumerable.Range(3,3)));
  var rnd=new Random((int)seed); int diff=0,orders=0,rej=0,unseen=0; string firstDiff=""; var cnt=new int[4]; var why=new Dictionary<string,int>();
  while(!w.IsOver){ var a=real.Think(w); bool look=w.Tick%sk.ThinkTicks==0;
    var b=blue.Think(look?Hide(w,Team.Blue,rnd,cnt):w); var c=red.Think(look?Hide(w,Team.Red,rnd,cnt):w);
    string x=string.Join(";",a.Select(Cmd)), y=string.Join(";",b.Concat(c).Select(Cmd)); orders+=a.Count;
    if(x!=y){diff++; if(firstDiff=="")firstDiff=$"tick {w.Tick}: {x} <> {y}";}
    foreach(var q in a) if(q.Command.Verb==Verb.AttackTarget){ w.TryFind(q.Command.TargetId,out var u); if(!TeamSight.Sees(w,map.Sight,w.Heroes[q.Command.Seat].Team,u)) unseen++; }
    if(look) foreach(var z in real.Bots) if(z.Mode!=null){var mn=z.Mode.GetType().Name; modes[mn]=modes.GetValueOrDefault(mn)+1;}
    var t=sim.Step(a); rej+=t.Rejections.Count; foreach(var r in t.Rejections) why[r.ToString()+r.Reason]=why.GetValueOrDefault(r.ToString()+r.Reason)+1; foreach(var r in t.CastRefusals) why["cast "+r.Reason]=why.GetValueOrDefault("cast "+r.Reason)+1; }
  lock(map) Console.WriteLine($"cheat {seed} {sk}: {orders} orders, differ on {diff} ticks {firstDiff}; hidden heroes {cnt[0]} (seen {cnt[1]}) minions {cnt[2]} camps {cnt[3]}; attacks on unseen {unseen}, [{string.Join(",",Mix(seed).Select(h=>h==KiteKit.Hero?"K":h==BraumKit.Hero?"B":"J"))}] {string.Join(" ",modes.OrderByDescending(k=>k.Value).Select(k=>k.Key.Replace("Mode","")+k.Value))} refused: {string.Join(", ",why.Select(k=>k.Key+" "+k.Value))}"); }
}
HeroDef[] Mix(ulong seed){ var J=JinwooKit.Hero; var B=BraumKit.Hero; var K=KiteKit.Hero; return (seed%4) switch { 0=>new[]{K,K,K,K,K,K}, 1=>new[]{B,J,K,J,B,K}, 2=>new[]{K,B,J,B,K,J}, _=>new[]{J,J,J,J,J,J} }; }
void Assault(ulong seed,int n){ long ep=0,eDied=0,eHit=0,eNothing=0,eDiedNothing=0,alone=0,aloneDied=0,aloneNothing=0,outnum=0,outnumNothing=0,far=0; var dur=new List<int>(); long homeIgnored=0,homeTicks=0; long late=0,lateNothing=0; int single=0;
 Parallel.For(0,n,i=>{ var map2=map; var sim=new Simulation(seed+(ulong)i,Enumerable.Repeat(JinwooKit.Hero,6).ToArray(),map); var w=sim.World; var bots=new MatchBots(map,Crew(reg,seed+(ulong)i,Enumerable.Range(0,6)));
  var start=new int[6]; var last=new int[6]; var dmg=new long[6]; var mates=new bool[6]; var died=new bool[6]; var foes=new int[6]; var own=new int[6]; for(int s=0;s<6;s++){start[s]=-1;}
  void Close(int s){ if(start[s]<0)return; lock(dur){ ep++; int len=last[s]-start[s]; dur.Add(len); bool nothing=dmg[s]==0; if(died[s])eDied++; if(!nothing)eHit++; else eNothing++; if(died[s]&&nothing)eDiedNothing++; if(!mates[s]){alone++; if(died[s])aloneDied++; if(nothing)aloneNothing++;} if(foes[s]>own[s]){outnum++; if(nothing)outnumNothing++;} if(start[s]>=9*M){late++; if(nothing)lateNothing++;} } start[s]=-1; }
  while(!w.IsOver){ var o=bots.Think(w); int now=w.Tick;
   if(now%reg.ThinkTicks==0) for(int s=0;s<6;s++){ bool a=bots.Bots[s].Mode is AssaultMode; if(a){ if(start[s]<0){start[s]=now;dmg[s]=0;mates[s]=false;died[s]=false;foes[s]=own[s]=0;} last[s]=now; var me=w.Heroes[s];
       int f=w.Heroes.Count(h=>h.IsAlive&&h.Team!=me.Team&&(h.Position-me.Position).Length<12000), q=w.Heroes.Count(h=>h.IsAlive&&h.Team==me.Team&&(h.Position-me.Position).Length<12000); if(f-q>foes[s]-own[s]||foes[s]==0){foes[s]=f;own[s]=q;} if(q>1)mates[s]=true;
       int g0=w.Structures.Count(x=>x.IsAlive&&x.Team==me.Team&&x.Kind==UnitKind.Gate); if(g0<2){ var core=w.Structures.First(x=>x.Team==me.Team&&x.Kind==UnitKind.Core); bool hit=w.Heroes.Any(h=>h.IsAlive&&h.Team!=me.Team&&(h.Position-core.Place).Length<9000); if(hit) lock(dur) homeIgnored++; } }
     else if(start[s]>=0&&now-last[s]>90) Close(s); }
   var t=sim.Step(o);
   foreach(var e in t.Events) if(e.Kind==SimEventKind.Damage&&EntityIds.IsStructure(e.TargetId)&&EntityIds.IsHero(e.SourceId)&&start[e.SourceId-1]>=0) dmg[e.SourceId-1]+=e.Amount;
   foreach(var d in t.Deaths) if(d.Kind==UnitKind.Hero&&start[d.VictimId-1]>=0&&w.Tick-last[d.VictimId-1]<90){ died[d.VictimId-1]=true; Close(d.VictimId-1);} }
  for(int s=0;s<6;s++) Close(s); });
 dur.Sort(); Console.WriteLine($"assault: {1.0*ep/n:0.0} episodes a match, median {dur[dur.Count/2]/30.0:0.0} s, hit a structure {100*eHit/ep}%, died {100*eDied/ep}%, died with nothing done {100*eDiedNothing/ep}%; alone throughout {100*alone/ep}% (died {100*aloneDied/Math.Max(1,alone)}%, nothing {100*aloneNothing/Math.Max(1,alone)}%); outnumbered {100*outnum/ep}% (nothing {100*outnumNothing/Math.Max(1,outnum)}%); begun after 9:00 {late} (nothing {100*lateNothing/Math.Max(1,late)}%); thoughts in assault while a foe is at the open own core {1.0*homeIgnored/n:0.0} a match"); }
void Watch(ulong seed){ var sim=new Simulation(seed,Enumerable.Repeat(JinwooKit.Hero,6).ToArray(),map); var w=sim.World; var bots=new MatchBots(map,Crew(reg,seed,Enumerable.Range(0,6))); Console.WriteLine($"=== watch {seed}");
 while(!w.IsOver){ var o=bots.Think(w); int now=w.Tick; bool any=bots.Bots.Any(b=>b.Mode is AssaultMode);
  if(now%360==0&&now>=2*M&&(any||now>=9*M)){ Console.Write($"{now/M}:{now/S%60:00} hp {string.Join("/",w.Structures.Select(s=>s.State.Hp))} | "); foreach(var l in new[]{SmithLane.Upper,SmithLane.Lower}){ int bf=-1,rf=-1; foreach(var m in w.Minions)if(m.Lane==l){int al=Along(Team.Blue,l,m.Place)/1000; if(m.Team==Team.Blue)bf=Math.Max(bf,al); else rf=rf<0?al:Math.Min(rf,al);} Console.Write($"{l} b@{bf} r@{rf} | "); }
   foreach(var h in w.Heroes) Console.Write(h.IsAlive?$"{h.Seat}:({h.Position.X/1000},{h.Position.Y/1000}) {h.Hp*100/h.MaxHp}% {bots.Bots[h.Seat].Mode?.GetType().Name.Replace("Mode","")}{(h.Order==OrderKind.Attack?">"+h.OrderTargetId:"")}; ":$"{h.Seat}:dead; "); Console.WriteLine(); }
  var t=sim.Step(o); foreach(var x in t.Deaths) if(x.Kind==UnitKind.Hero||x.Kind==UnitKind.Gate||x.Kind==UnitKind.Core) Console.WriteLine($"  {now/M}:{now/S%60:00} {x.Kind} {x.VictimId} dies to {x.KillerId}"); }
 Console.WriteLine($"end {w.Status} {w.Tick/M}:{w.Tick/S%60:00}"); }
void Marks(ulong seed,int n){ var r=MatchReport.Play(n,seed,reg,reg); var lanes=new[]{0,2,3,5}; var j=new[]{1,4};
 Console.WriteLine($"marks {seed}: lowest last hits a minute {r.Min(x=>lanes.Min(s=>x.LastHits[s]/(double)(x.Ticks/M))):0.00}, lowest camps a minute {r.Min(x=>j.Min(s=>x.Camps[s]/(double)(x.Ticks/M))):0.00}, matches that fail the new marks {r.Count(x=>lanes.Any(s=>x.LastHits[s]<2*(x.Ticks/M))||j.Any(s=>x.Camps[s]*4<x.Ticks/M)||x.Takedowns.Sum()<2)}, that fail the old {r.Count(x=>lanes.Any(s=>x.LastHits[s]<25)||j.Any(s=>x.Camps[s]<6))} (last hits {r.Count(x=>lanes.Any(s=>x.LastHits[s]<25))}, camps {r.Count(x=>j.Any(s=>x.Camps[s]<6))}); of those over 13:00 fail the old camps {r.Count(x=>x.Ticks>13*M&&j.Any(s=>x.Camps[s]<6))} of {r.Count(x=>x.Ticks>13*M)}; mean camps {r.Average(x=>(x.Camps[1]+x.Camps[4])/2.0):0.0}; shortest {r.Min(x=>x.Ticks)/30} s; core {r.Count(x=>x.CoreFell)} draw {r.Count(x=>x.Winner==null)} before 16:00 {r.Count(x=>x.Winner!=null&&x.Ticks<28800)}; lowest share of cores in 8 in a row {Enumerable.Range(0,n-7).Min(q=>r.Skip(q).Take(8).Count(x=>x.CoreFell))}"); }
int Along(Team t, SmithLane l, Vec2 p) => BotGround.Of(map.Field,t).AlongMm(l,TeamView.Turned(t,p));
void Trace(ulong seed, int every) {
  int ep=0; var hist=new SortedDictionary<int,int>(); var state=new Dictionary<string,int>(); var sum=new Dictionary<string,int>();
  WholeMatch.Play(seed,new BotCrewSheet("a",reg),new BotCrewSheet("b",reg),(sim,t)=>{ var w=sim.World; int now=w.Tick-1;
    foreach(var x in t.Deaths) if(x.Kind==UnitKind.Hero||x.Kind==UnitKind.Gate||x.Kind==UnitKind.Core) if(every>0)Console.WriteLine($"  {now/M}:{now/S%60:00} {x.Kind} {x.VictimId} dies to {x.KillerId}");
    if(every>0&&now%(every*S)==0){ Console.Write($"{now/M}:{now/S%60:00} hp {string.Join("/",w.Structures.Select(s=>s.State.Hp))} | ");
      foreach(var l in new[]{SmithLane.Upper,SmithLane.Lower}){ int bf=-1,rf=-1,bn=0,rn=0; foreach(var m in w.Minions)if(m.Lane==l){int al=Along(Team.Blue,l,m.Place)/1000; if(m.Team==Team.Blue){bn++;bf=Math.Max(bf,al);}else{rn++;rf=rf<0?al:Math.Min(rf,al);}} Console.Write($"{l} b{bn}@{bf} r{rn}@{rf} | "); }
      foreach(var h in w.Heroes) Console.Write(h.IsAlive?$"{h.Seat}:({h.Position.X/1000},{h.Position.Y/1000}) {h.Hp*100/h.MaxHp}% r{h.Rank} {h.Order}{(h.Order==OrderKind.Attack?h.OrderTargetId:"")}; ":$"{h.Seat}:dead; "); Console.WriteLine(); }
  });
}
void Siege(int n) {
  // 1. nobody defends. 2. what is in front of the wave that stands before a gate. 3. a cruder team that groups and dives against the usual one.
  Parallel.For(0,4,i=>{ var sim=new Simulation((ulong)i,Enumerable.Repeat(JinwooKit.Hero,6).ToArray(),map); var w=sim.World; var bots=new MatchBots(map,Crew(reg,(ulong)i,Enumerable.Range(0,3))); var ev="";
    while(!w.IsOver){ var t=sim.Step(bots.Think(w)); foreach(var d in t.Deaths) if(d.Kind==UnitKind.Gate||d.Kind==UnitKind.Core) ev+=$" {d.Kind}{d.VictimId}@{(w.Tick-1)/M}:{(w.Tick-1)/S%60:00}"; }
    lock(map) Console.WriteLine($"undefended {i}: {w.Status} {w.Tick/M}:{w.Tick/S%60:00}{ev}"); });
  Parallel.For(0,2,i=>{ var sim=new Simulation((ulong)i,Enumerable.Repeat(JinwooKit.Hero,6).ToArray(),map); var w=sim.World; var ev="";
    while(!w.IsOver){ var t=sim.Step(Array.Empty<StampedCommand>()); foreach(var d in t.Deaths) if(d.Kind==UnitKind.Gate||d.Kind==UnitKind.Core) ev+=$" {d.Kind}{d.VictimId}@{(w.Tick-1)/M}:{(w.Tick-1)/S%60:00}"; }
    lock(map) Console.WriteLine($"no heroes at all: {w.Status} {string.Join("/",w.Structures.Select(s=>s.State.Hp))}{ev}"); });
  // stalls
  var sum=new Dictionary<string,long>(); long stalls=0,ticksStall=0,laneTicks=0,visits=0; var hist=new long[80];
  Parallel.For(0,n,i=>{ var loc=new Dictionary<string,long>(); long s2=0,ts=0,lt=0,v=0; var h2=new long[80]; var run=new int[2,2];
    WholeMatch.Play(70000+(ulong)i,new BotCrewSheet("a",reg),new BotCrewSheet("b",reg),(sim,t)=>{ var w=sim.World; if(w.Tick%15!=0||w.Tick>=27000) return;
      foreach(var tm in new[]{Team.Blue,Team.Red}) foreach(var l in new[]{SmithLane.Upper,SmithLane.Lower}){ int g=-1; foreach(var s in w.Structures) if(s.Team!=tm&&s.Lane==l&&s.IsAlive) g=Along(tm,l,s.Place); if(g<0) continue; lt+=15;
        int front=-1; Vec2 fp=default; foreach(var m in w.Minions) if(m.Team==tm&&m.Lane==l){int a=Along(tm,l,m.Place); if(a>front){front=a;fp=m.Place;}}
        int gap=g-front; int li=l==SmithLane.Upper?0:1; if(front<0||gap>12500||gap<-5000){run[(int)tm,li]=0;continue;}
        h2[Math.Clamp(gap/1000+5,0,79)]+=15; int r=run[(int)tm,li]+=15; if(r==15)v++; if(r==90)s2++; 
        int foeM=w.Minions.Count(m=>m.Team!=tm&&m.Lane==l&&(m.Place-fp).Length<7000); var gp=w.Structures.First(s=>s.Team!=tm&&s.Lane==l).Place;
        int own=w.Heroes.Count(x=>x.IsAlive&&x.Team==tm&&(x.Position-gp).Length<16000), foe=w.Heroes.Count(x=>x.IsAlive&&x.Team!=tm&&(x.Position-gp).Length<16000);
        string k=gap>9000?"outside ":"inside "; k+=foeM>0?"held by minions":"free"; k+=$" own{own} foe{foe}"; loc[k]=loc.GetValueOrDefault(k)+15; ts+=15; } });
    lock(sum){stalls+=s2;ticksStall+=ts;laneTicks+=lt;visits+=v; for(int q=0;q<80;q++)hist[q]+=h2[q]; foreach(var k in loc)sum[k.Key]=sum.GetValueOrDefault(k.Key)+k.Value;} });
  Console.WriteLine($"front within 12.5 m of a gate: {100.0*ticksStall/laneTicks:0.0}% of lane time, visits/match {1.0*visits/n:0.0}, over 3 s {1.0*stalls/n:0.0}");
  Console.WriteLine("gap m: share  "+string.Join(" ",Enumerable.Range(0,18).Select(q=>$"{q-5}:{100.0*hist[q]/Math.Max(1,ticksStall):0}%")));
  foreach(var k in sum.OrderByDescending(x=>x.Value)) if(k.Value*200>ticksStall) Console.WriteLine($"  {100.0*k.Value/ticksStall:0.0}% {k.Key}");
  foreach(var (from,want) in new[]{(9,94),(10,94),(10,80)}) { int won=0,core=0,dec=0; var ends=new List<int>(); int behind=0;
    Parallel.For(0,n,i=>{ var seed=80000+(ulong)i; bool blue=i%2==0; var sim=new Simulation(seed,Enumerable.Repeat(JinwooKit.Hero,6).ToArray(),map); var w=sim.World;
      var plan=new Dive{From=from*M};
      IReadOnlyList<IBotMode> Md(int s)=> (s<3)==blue ? new IBotMode[]{new Dive{From=from*M,Want=want}}.Concat(BotPlayer.UsualModes()).ToArray() : null;
      var bots=new MatchBots(map,Crew(reg,seed,Enumerable.Range(0,6),Md)); bool c=false;
      while(!w.IsOver){ var t=sim.Step(bots.Think(w)); c|=t.Deaths.Any(d=>d.Kind==UnitKind.Core); }
      lock(ends){ ends.Add(w.Tick); if(c)core++; if(w.Status==MatchStatus.BlueWins||w.Status==MatchStatus.RedWins){dec++; if((w.Status==MatchStatus.BlueWins)==blue)won++;} } });
    ends.Sort(); Console.WriteLine($"divers {want} from {from}:00 against regular: won {won} of {dec}, core fell {core} of {n}, median end {ends[n/2]/M}:{ends[n/2]/S%60:00}"); }
  foreach(int from in new[]{9,10}) { int core=0; var ends=new List<int>();
    Parallel.For(0,n,i=>{ var seed=90000+(ulong)i; var sim=new Simulation(seed,Enumerable.Repeat(JinwooKit.Hero,6).ToArray(),map); var w=sim.World;
      var bots=new MatchBots(map,Crew(reg,seed,Enumerable.Range(0,6),_=>new IBotMode[]{new Dive{From=from*M}}.Concat(BotPlayer.UsualModes()).ToArray())); bool c=false;
      while(!w.IsOver){ var t=sim.Step(bots.Think(w)); c|=t.Deaths.Any(d=>d.Kind==UnitKind.Core); }
      lock(ends){ ends.Add(w.Tick); if(c)core++; } });
    ends.Sort(); Console.WriteLine($"divers from {from}:00 against divers: core fell {core} of {n}, median end {ends[n/2]/M}:{ends[n/2]/S%60:00}"); }
}
void Odd() {
  var J=JinwooKit.Hero; var b=J.Basic;
  var kits=new Dictionary<string,HeroDef>{
    ["no buttons"]=new HeroDef(1200,5500,500,b), ["slow tank"]=new HeroDef(9000,1000,500,b), ["glass fast"]=new HeroDef(1,12000,500,new BasicAttackDef(1,500,2,1,0)),
    ["sniper"]=new HeroDef(700,5000,500,new BasicAttackDef(300,20000,90,20,9000), r:new AbilityDef(300,20,shot:new ShotDef(10,500,300,40000,30000,true,0))),
    ["dash shot"]=new HeroDef(1000,5000,500,b,q:new AbilityDef(60,30,dash:new DashDef(0,5,8000),shot:new ShotDef(6,200,600,9000,10000,false,0)),w:J.Ability(AbilitySlot.R)),
    ["guard on q"]=new HeroDef(1000,5000,500,b,q:J.Ability(AbilitySlot.W),w:J.Ability(AbilitySlot.Q),e:J.Ability(AbilitySlot.Q),r:J.Ability(AbilitySlot.E)) };
  Parallel.ForEach(kits, k=>{ string res; try { var sw=Stopwatch.StartNew(); var sim=new Simulation(4,new[]{k.Value,k.Value,k.Value,J,J,J},map); var w=sim.World; var bots=new MatchBots(map,Crew(BotSkill.Strong,4,Enumerable.Range(0,6))); int rej=0,ref2=0,ord=0; while(!w.IsOver){var o=bots.Think(w); ord+=o.Count(x=>x.Command.Seat<3); var t=sim.Step(o); rej+=t.Rejections.Count; ref2+=t.CastRefusals.Count;} res=$"{w.Status} {w.Tick/M}:{w.Tick/S%60:00} orders {ord} rejected {rej} refused {ref2} gold {string.Join("/",Enumerable.Range(0,6).Select(w.EconomyMemory.GoldOf))}"; } catch(Exception e){res="CRASH "+e.ToString().Split('\n').Take(4).Aggregate((p,q)=>p+q);} lock(map)Console.WriteLine($"odd {k.Key}: {res}"); });
  // all odd against each other
  try { var sim=new Simulation(5,kits.Values.ToArray(),map); var bots=new MatchBots(map,Crew(reg,5,Enumerable.Range(0,6))); while(!sim.World.IsOver) sim.Step(bots.Think(sim.World)); Console.WriteLine($"odd mix: {sim.World.Status}"); } catch(Exception e){Console.WriteLine("CRASH mix "+e);}
  // three on one lane, and one bot alone with five idle
  { var sim=new Simulation(6,Enumerable.Repeat(J,6).ToArray(),map); var bots=new MatchBots(map,new[]{new BotPlayer(1,BotRole.UpperLane,reg,6,"x"),new BotPlayer(4,BotRole.Jungle,reg,6,"y"),new BotPlayer(5,BotRole.Jungle,reg,6,"z")}); while(!sim.World.IsOver) sim.Step(bots.Think(sim.World)); Console.WriteLine($"odd roles: {sim.World.Status} {sim.World.Tick}"); }
  // same seed twice, sides swapped with mixed heroes
  { ulong H(bool sw){ var mix=new[]{kits["sniper"],J,kits["no buttons"]}; var other=new[]{J,kits["guard on q"],J}; var A=mix.Concat(other).ToArray(); if(sw)A=other.Concat(mix).ToArray(); var sim=new Simulation(7,A,map); var bots=new MatchBots(map,Enumerable.Range(0,6).Select(s=>new BotPlayer(s,MatchBots.RoleOf(s),reg,7,((s<3)!=sw?"a":"b")+s%3)).ToArray()); while(!sim.World.IsOver) sim.Step(bots.Think(sim.World)); var g=Enumerable.Range(0,6).Select(sim.World.EconomyMemory.GoldOf).ToArray(); Console.WriteLine($"mixed swap={sw}: {sim.World.Status} {sim.World.Tick} gold {string.Join("/",g)} hp {string.Join("/",sim.World.Structures.Select(s=>s.State.Hp))}"); return 0; } H(false); H(true); H(false); }
  // dead and stunned: orders given
  { long deadOrders=0,stunOrders=0,stunTicks=0,deadRef=0; var why=new Dictionary<string,int>(); for(ulong sd=1;sd<=6;sd++){ var K=kits["dash shot"]; var stun=new HeroDef(1200,5500,500,b,q:J.Ability(AbilitySlot.Q),w:J.Ability(AbilitySlot.W),e:J.Ability(AbilitySlot.E),r:J.Ability(AbilitySlot.R)); var sim=new Simulation(sd,Enumerable.Repeat(stun,6).ToArray(),map); var w=sim.World; var bots=new MatchBots(map,Crew(BotSkill.Strong,sd,Enumerable.Range(0,6))); var rn=new Random((int)sd);
    while(!w.IsOver){ if(w.Tick%600==0) w.Heroes[rn.Next(6)].Statuses=new[]{new Status(StatusKind.Stun,1,0,w.Tick+45)}; var o=bots.Think(w); foreach(var c in o){var h=w.Heroes[c.Command.Seat]; if(!h.IsAlive)deadOrders++; if(h.Has(StatusKind.Stun))stunOrders++;} foreach(var h in w.Heroes)if(h.Has(StatusKind.Stun))stunTicks++; var t=sim.Step(o); foreach(var r in t.Rejections){string z="rej "+r.Reason; why[z]=why.GetValueOrDefault(z)+1;} foreach(var r in t.CastRefusals){string z="cast "+r.Reason; why[z]=why.GetValueOrDefault(z)+1;} } }
   Console.WriteLine($"6 strong matches with stuns: orders while dead {deadOrders}, while stunned {stunOrders} in {stunTicks} ticks; {string.Join(", ",why.Select(k=>k.Key+" "+k.Value))}"); }
  // overtime: what everyone does from 14:30 on when all is equal
  for(ulong sd=1;sd<=6;sd++){ var sim=new Simulation(sd,Enumerable.Repeat(J,6).ToArray(),map); var w=sim.World; var bots=new MatchBots(map,Crew(reg,sd,Enumerable.Range(0,6))); int inside=0,ot=0,deaths=0; while(!w.IsOver){ var t=sim.Step(w.Tick<26400?Array.Empty<StampedCommand>():bots.Think(w)); if(w.Status==MatchStatus.Overtime){ot++; inside+=w.Heroes.Count(h=>h.IsAlive&&h.Position.Length<=5000); deaths+=t.Deaths.Count(d=>d.Kind==UnitKind.Hero);} } Console.WriteLine($"ring {sd}: {w.Status} after {ot/30} s, {1.0*inside/Math.Max(1,ot):0.0} heroes inside, {deaths} deaths"); }
}
void Perf() {
  foreach(ulong pm in new ulong[]{3,0,1}) foreach(var sk in new[]{reg,BotSkill.Strong}) for(int k=0;k<2;k++){ var sim=new Simulation(11,Mix(pm),map); var w=sim.World; var bots=new MatchBots(map,Crew(sk,11,Enumerable.Range(0,6))); long tb=0,ts=0,mb=0,ms=0,worst=0,worstS=0; var all=new List<long>(); while(!w.IsOver){ long m0=GC.GetAllocatedBytesForCurrentThread(),t0=Stopwatch.GetTimestamp(); var o=bots.Think(w); long t1=Stopwatch.GetTimestamp(),m1=GC.GetAllocatedBytesForCurrentThread(); sim.Step(o); long t2=Stopwatch.GetTimestamp(); tb+=t1-t0;ts+=t2-t1;mb+=m1-m0;ms+=GC.GetAllocatedBytesForCurrentThread()-m1; if(o.Count>=0&&w.Tick%sk.ThinkTicks==1)all.Add(t1-t0); worst=Math.Max(worst,t1-t0); worstS=Math.Max(worstS,t2-t1);} double f=1e6/Stopwatch.Frequency; all.Sort();
    Console.WriteLine($"perf mix{pm} {sk} run {k}: ticks {w.Tick}, bots {tb*f/w.Tick:0.0} us/tick (thinking tick median {all[all.Count/2]*f:0} p99 {all[all.Count*99/100]*f:0} worst {worst*f:0}), rules {ts*f/w.Tick:0.0} us/tick worst {worstS*f:0}; alloc bots {mb/w.Tick} B/tick, rules {ms/w.Tick} B/tick; {(tb+ts)*f/1e6:0.0} s a match"); }
}
sealed class Dive : IBotMode { public int From, Want=94;
  // Late: everyone goes with the best wave and hits the gate or core as soon as one own minion is within 9 m, whatever foes do. Go home only under 25%.
  public int Desire(BotScene s){ if(s.Tick<From||s.Tick>=26000||s.Memory.IsGoingHome||s.HpPercent<25) return 0; return Want; }
  public BotWish Act(BotScene s){ var lane=TeamPlan.Lane(s.View); bool open=TeamPlan.Count(s.View,false)<2;
    foreach(var st in s.View.Structures){ if(st.IsOwn||(st.Kind==UnitKind.Core?!open:st.Lane!=lane)) continue; if(s.DistanceTo(st.Place)<14000&&s.CountMinions(true,st.Place,9000)>=1) return BotWish.Attack(st.Id); }
    foreach(var f in s.Foes) if(s.DistanceTo(f.Place)<3500) return BotKit.Against(s,f,true)??BotWish.Attack(f.Id);
    if(Lanes.NearestMinion(s,7000) is SeenMinion m) return Lanes.Strike(s,m,1)??BotWish.Attack(m.Id);
    return Lanes.Play(s,lane); } }
