#!/usr/bin/env bash
export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
mkdir -p Tests/Relay.Sim.Tests/Zz; cat > Tests/Relay.Sim.Tests/Zz/S.cs <<'XEOF'
using System.Collections.Concurrent; using Relay.Sim; using Relay.Sim.Tests.Movement; using Relay.Sim.Tests.World;
namespace Relay.Sim.Tests.Zz { public class ZzScuffle {
 static HeroDef Lasting(HeroDef h)=>new HeroDef(1_000_000,h.SpeedMmPerSec,h.RadiusMm,h.Basic,h.Q,h.W,h.E,h.R);
 static string Stat(string n,ConcurrentBag<int> b)=>$"   {n}: >200 {b.Count} >450 {b.Count(x=>x>450)} >700 {b.Count(x=>x>700)} >1000 {b.Count(x=>x>1000)} >2000 {b.Count(x=>x>2000)} max {b.DefaultIfEmpty().Max()}";
 static Vec2 F(Vec2 v)=>new Vec2(-v.X,v.Y);
 static string N(HeroDef d)=>d.R==null?"B":d.Basic.ProjectileSpeedMmPerSec>0?"K":"J";
 [Fact] public void Seeds() {
  var outp=new ConcurrentBag<string>(); var sizes=new ConcurrentBag<int>(); var friendly=new ConcurrentBag<int>(); var odd=new ConcurrentBag<int>(); var oddDash=new ConcurrentBag<int>(); int mirrorBad=0,inWall=0,fleets=0; string mfirst="";
  string env=Environment.GetEnvironmentVariable("ZZ_SEEDS")??"24"; int seeds=int.Parse(env); int men=int.Parse(Environment.GetEnvironmentVariable("ZZ_MEN")??"3");
  bool mirror=Environment.GetEnvironmentVariable("ZZ_MIRROR")=="1";
  Parallel.For(0,seeds,new ParallelOptions{MaxDegreeOfParallelism=4},s=>{ ulong seed=(ulong)(1000+s*17); var random=new RandomStream(seed,"scuffles"); var team=new[]{Lasting(BraumKit.Hero),Lasting(JinwooKit.Practice),Lasting(KiteKit.Practice)};
   for(int sc=0;sc<5000;sc++){ var kits=Enumerable.Range(0,6).Select(_=>team[random.Next(3)]).ToArray(); kits[0]=team[0];
    var match=new MapMatch(world:new WorldState(1,kits)); var mk=Enumerable.Range(0,6).Select(i=>kits[(i+3)%6]).ToArray(); var mir=mirror?new MapMatch(world:new WorldState(1,mk)):null;
    Vec2 middle; do middle=new Vec2(random.Next(140_000)-70_000,random.Next(76_000)-38_000); while(!RealMap.Grid.Fits(middle)||mirror&&!RealMap.Grid.Fits(F(middle)));
    bool onlyFoes=random.Next(2)==0; int[] seats=men==3?new[]{0,onlyFoes?4:1,3}:men==4?new[]{0,1,3,4}:new[]{0,1,2,3,4,5};
    for(int seat=0;seat<6;seat++) if(!seats.Contains(seat)){match[seat].Hp=0; if(mir!=null)mir[(seat+3)%6].Hp=0;}
    foreach(int seat in seats){ Vec2 place=middle; for(int tries=0;seat!=0&&tries<50;tries++){ place=middle+new Vec2(random.Next(5_000)-2_500,random.Next(5_000)-2_500); if(RealMap.Grid.Fits(place)&&(!mirror||RealMap.Grid.Fits(F(place))))break; place=middle; } match.Place(seat,place.X,place.Y); if(mir!=null)mir.Place((seat+3)%6,-place.X,place.Y);}
    match.Steps(2); mir?.Steps(2);
    var hist=new List<string>(); Interlocked.Increment(ref fleets);
    for(int step=0;step<40;step++){
      foreach(int seat in seats){ if(random.Next(6)!=0)continue; Vec2 to=match[seats[random.Next(seats.Length)]].Position,aim=to-match[seat].Position;
        if(random.Next(2)==0){match.Move(seat,to);mir?.Move((seat+3)%6,F(to));} else if(aim!=default){var v=random.Next(3)==0?Verb.CastR:Verb.CastE;match.Order(seat,v,aim.X,aim.Y);mir?.Order((seat+3)%6,v,-aim.X,aim.Y);} }
      int now=match.World.Tick; var before=seats.Select(x=>(match[x].Position,match[x].Cast)).ToArray();
      try{ match.Step(); mir?.Step(); }catch(Exception e){ Interlocked.Increment(ref inWall); outp.Add("WALL "+e.Message.Split('\n')[0]); break; }
      if(mir!=null) foreach(int x in seats){ if(F(match[x].Position)!=mir[(x+3)%6].Position){ if(Interlocked.Increment(ref mirrorBad)==1) mfirst=$"seed {seed} scuffle {sc} tick {now} seat {x} {match[x].Position} {mir[(x+3)%6].Position}"; goto next; } }
      string St(int i){ var h=match[seats[i]]; var c=before[i].Cast; DashDef? D(ActiveCast? q)=>q is ActiveCast z&&h.Def.Ability(z.Slot)?.Dash is DashDef d&&d.MovesOn(now-z.StartTick)&&!z.DashStopped?d:(DashDef?)null; bool was=D(c).HasValue||!c.HasValue&&D(h.Cast).HasValue||(h.Cast is ActiveCast hc&&hc.CastId!=c?.CastId&&h.Def.Ability(hc.Slot)?.Dash!=null&&now-hc.StartTick<2);
        bool still=h.Cast is ActiveCast k&&h.Def.Ability(k.Slot)?.Dash is DashDef dd&&!k.DashStopped&&dd.MovesOn(now+1-k.StartTick);
        return $"[{(seats[i]<3?"b":"r")}{seats[i]}{N(h.Def)}{(c??h.Cast)?.Slot.ToString()??"-"} {before[i].Position}>{h.Position} {(was?still?"flies":"LANDS":h.MoveGoal.HasValue?"walks":"stands")}]"; }
      for(int i=0;i<seats.Length;i++){ HeroState hero=match[seats[i]]; Vec2 way=hero.Position-before[i].Position; ActiveCast? cast=before[i].Cast;
        DashDef? DashOf(ActiveCast? of)=>of is ActiveCast c&&!c.DashStopped&&hero.Def.Ability(c.Slot)?.Dash is DashDef d&&d.MovesOn(now-c.StartTick)?d:(DashDef?)null;
        DashDef? dash=DashOf(cast); if(!dash.HasValue&&hero.Cast is ActiveCast begun&&begun.CastId!=cast?.CastId) dash=DashOf(cast=new ActiveCast(begun.CastId,begun.Slot,now,begun.Aim));
        { long wl=way.Length; if(!dash.HasValue){ int wk=hero.CanWalk&&hero.MoveGoal.HasValue?hero.Def.SpeedMmPerSec/30:0; if(wl-wk>200)odd.Add((int)(wl-wk)); }
          else { var al=cast!.Value.Aim; double pr=((double)way.X*al.X+(double)way.Y*al.Y)/Direction.Scale; double st=dash.Value.DistanceMm/(double)dash.Value.Ticks; double q=Math.Max(0,Math.Min(st,pr)); double ox=way.X-al.X*q/Direction.Scale, oy=way.Y-al.Y*q/Direction.Scale; int off=(int)Math.Sqrt(ox*ox+oy*oy); if(off>200&&dash.Value.Hit.HasValue)oddDash.Add(off); } }
        string kind=""; if(!dash.HasValue){ int walk=hero.CanWalk&&hero.MoveGoal.HasValue?hero.Def.SpeedMmPerSec/30:0; if(way.Length>200+walk)kind="PUSH"; }
        else if(dash.Value.Hit.HasValue&&!seats.Any(x=>x!=seats[i]&&match[x].Team==hero.Team)){ var al=cast!.Value.Aim; if(((long)way.X*al.X+(long)way.Y*al.Y)/Direction.Scale<-250)kind="BACK"; }
        else if(dash.Value.Hit.HasValue){ var al=cast!.Value.Aim; if(((long)way.X*al.X+(long)way.Y*al.Y)/Direction.Scale<-250)kind="BACKF"; }
        if(kind!=""){ int room=0; foreach(var q in new[]{(600,0),(-600,0),(0,600),(0,-600)}) if(RealMap.Grid.Fits(hero.Position+new Vec2(q.Item1,q.Item2)))room++; if(kind!="BACKF")sizes.Add((int)way.Length); else friendly.Add((int)way.Length);
          outp.Add($"{kind} seed {seed} sc {sc} t {now} {way.Length} mm seat {seats[i]} open {room}/4 {string.Join(" ",Enumerable.Range(0,seats.Length).Select(St))}"); } }
    } next:; } });
  var all=sizes.OrderBy(x=>x).ToList(); var w=new List<string>{$"SEEDS {seeds} men {men} fights {fleets} jumps {all.Count} (>450: {all.Count(x=>x>450)}) max {(all.Count>0?all[^1]:0)} walls {inWall} mirrorBad {mirrorBad} {mfirst} BACKF {friendly.Count}, of them >1000: {friendly.Count(x=>x>1000)} >2000: {friendly.Count(x=>x>2000)} max {friendly.DefaultIfEmpty().Max()} median {friendly.OrderBy(x=>x).ElementAtOrDefault(friendly.Count/2)}", Stat("not dashing, beyond walk",odd), Stat("charging, off his own step",oddDash)}; w.AddRange(outp.OrderBy(x=>x).Take(130)); System.IO.File.WriteAllLines("/tmp/sc.txt",w); } } }
XEOF
go() { dotnet build Tests/Relay.Sim.Tests -v q --nologo 2>&1 | grep " error " | sort -u | head -5; echo "######## $1"; for m in 3 6; do rm -f /tmp/sc.txt; ZZ_SEEDS=8 ZZ_MEN=$m ZZ_MIRROR=1 dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~ZzScuffle" 2>&1 | grep -E "Failed!"; head -3 /tmp/sc.txt; done; }
L=Game/Packages/com.relay.core/Runtime/Sim/Movement/Landings.cs
go "now"
cp $L /tmp/L.cs
python3 - <<'PY'
import re
p='Game/Packages/com.relay.core/Runtime/Sim/Movement/Landings.cs'; s=open(p).read()
a='if (IsFree(end, hero, dash.Hit.HasValue ? standing.FindAll(h => h.Team == hero.Team) : standing)) return end;'; assert s.count(a)==1
open(p,'w').write(s.replace(a,'if (dash.Hit.HasValue || IsFree(end, hero, standing)) return end;'))
PY
go "alt 1: a charge never makes room, all are separated as always"
cp /tmp/L.cs $L
python3 - <<'PY'
p='Game/Packages/com.relay.core/Runtime/Sim/Movement/Landings.cs'; s=open(p).read()
a='Vec2 place = Nearest(aim, out _);\n            if (place != end) return place;'; assert s.count(a)==1
s=s.replace(a,'Vec2 place = Nearest(aim, out int wayAlong);\n            if (place != end && !dash.Hit.HasValue) return place;')
b='return upright == end || (across != end && wayAcross <= wayUpright) ? across : upright;'; assert s.count(b)==1
s=s.replace(b,'Vec2 beside = upright == end || (across != end && wayAcross <= wayUpright) ? across : upright;\n            return place != end && (beside == end || wayAlong <= System.Math.Min(across == end ? int.MaxValue : wayAcross, upright == end ? int.MaxValue : wayUpright)) ? place : beside;')
open(p,'w').write(s)
PY
go "alt 2: a charge takes the nearest of line and sides"
cp /tmp/L.cs $L
git fetch -q --depth 1 origin bf0435b2520bf8e344e5ce9a31251ef5722b2b01; rm -rf Game Core; git checkout -q bf0435b2520bf8e344e5ce9a31251ef5722b2b01 -- Game Core Tests/Relay.Sim.Tests; go "before (main)"
