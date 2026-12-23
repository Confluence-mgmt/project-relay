using Relay.Sim; using Xunit.Abstractions;
namespace Relay.Tools.Tests { public class ReviewVex { readonly ITestOutputHelper _o; public ReviewVex(ITestOutputHelper o)=>_o=o;
 [Fact] public void Real() { foreach(var skill in new[]{BotSkill.Beginner,BotSkill.Regular,BotSkill.Strong}) foreach(int place in new[]{0,1}) {
  var a=new[]{HeroSheet.Braum,HeroSheet.Jinwoo,HeroSheet.Kite}; a[place]=HeroSheet.Vex; var b=new[]{HeroSheet.Braum,HeroSheet.Jinwoo,HeroSheet.Kite}; int id=place+1; var cast=new int[4]; var hit=new int[4]; int marks=0,kills=0,deaths=0,won=0,refused=0,blocked=0; object l=new();
  Parallel.For(0,24,i=>{ var last=new Dictionary<int,int>(); var c=new int[4];var h=new int[4];int m=0,k=0,d=0,r=0,bl=0; var done=new HashSet<int>();
   var rec=WholeMatch.Play((ulong)(83_000+i),new BotCrewSheet("a",skill,a),new BotCrewSheet("b",skill,b),(sim,t)=>{ r+=t.CastRefusals.Count(x=>x.Seat==place);
    foreach(var e in t.Events){ if(e.Kind==SimEventKind.CastStarted&&e.SourceId==id){c[e.Amount]++;last[e.CastId]=e.Amount;} if(e.Kind==SimEventKind.Damage&&e.SourceId==id&&EntityIds.IsHero(e.TargetId)&&last.TryGetValue(e.CastId,out int s)&&done.Add(e.CastId))h[s]++; if(e.Kind==SimEventKind.Marked)m++; if(e.Kind==SimEventKind.Blocked&&e.TargetId==id)bl++; }
    foreach(var x in t.Deaths)if(x.Kind==UnitKind.Hero){if(x.KillerId==id)k++;if(x.VictimId==id)d++;} });
   lock(l){for(int j=0;j<4;j++){cast[j]+=c[j];hit[j]+=h[j];}marks+=m;kills+=k;deaths+=d;refused+=r;blocked+=bl;if(rec.Winner==Team.Blue)won++;} });
  _o.WriteLine($"MATCH {skill} vex in place {place}, 24 matches, won {won}: casts Q {cast[0]} W {cast[1]} E {cast[2]} R {cast[3]}, hit a hero Q {hit[0]} E {hit[2]} R {hit[3]}, marks {marks}, blocked {blocked}, kills {kills} deaths {deaths}, refused {refused}"); } } } }
