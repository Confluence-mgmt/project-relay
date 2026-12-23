cat > Tools/Relay.Tools/Playtest/TryCommand.cs <<"EOFX"
using System; using System.Linq; using System.Reflection; using System.Threading.Tasks; using Relay.Sim; using Relay.Content;
namespace Relay.Tools.Playtest {
 public sealed class TryCommand : ICliCommand {
  public string Name => "try"; public string Help => "";
  static readonly ConstructorInfo C = typeof(BotSkill).GetConstructors(BindingFlags.NonPublic|BindingFlags.Instance)[0];
  static object Val(BotSkill s, string n) => typeof(BotSkill).GetProperty(char.ToUpper(n[0])+n.Substring(1))!.GetValue(s)!;
  // spec: base[~other~t][,param=value]*
  static BotSkill Make(string spec) {
   var part = spec.Split(','); var b = part[0].Split('~'); var a = BotSkill.Find(b[0])!; var o = b.Length>1 ? BotSkill.Find(b[1])! : a; double t = b.Length>2 ? double.Parse(b[2], System.Globalization.CultureInfo.InvariantCulture) : 0;
   var args = C.GetParameters().Select(p => { if (p.Name=="name") return (object)spec; int x=(int)Val(a,p.Name!), y=(int)Val(o,p.Name!); int v=(int)Math.Round(x+(y-x)*t);
     if (p.Name=="thinkTicks") v = (v+3)/6*6;
     foreach (var q in part.Skip(1)) if (q.Split('=')[0]==p.Name) v=int.Parse(q.Split('=')[1]); return (object)v; }).ToArray();
   return (BotSkill)C.Invoke(args); }
  public int Run(string[] a) {
   int people=int.Parse(a[0]), bots=int.Parse(a[1]), from=int.Parse(a[2]); MatchMaps.FullCrossroads.Map.MakeAll();
   var usual = HeroSheet.All.Take(3).ToArray(); var six = usual.Concat(usual).ToArray();
   foreach (var spec in a.Skip(3)) { var s=Make(spec); int w=0, k=0, d=0, vb=0, vr=0; long len=0; int claims=0;
    Parallel.For(0, people, i => { var r = FeelMatch.Play(from+i, six, s, new[]{0,1,2}, new PersonProfile()); lock(six) { if (r.Winner==Team.Blue) w++; for (int p=0;p<3;p++){k+=r.Kills[p]; d+=r.DeathsOf(p);} len+=r.Ticks; } });
    foreach (var other in new[]{BotSkill.Beginner, BotSkill.Regular}) { int won=0; Parallel.For(0, bots, i => { var x=new BotCrewSheet("a", s, usual); var y=new BotCrewSheet("b", other, usual); var r = i%2==0 ? WholeMatch.Play((ulong)(from+i),x,y) : WholeMatch.Play((ulong)(from+i),y,x); if (r.Winner is Team t && (int)t == i%2) System.Threading.Interlocked.Increment(ref won); System.Threading.Interlocked.Add(ref claims, r.SmithClaims.Count);}); if (other==BotSkill.Beginner) vb=won; else vr=won; }
    Console.WriteLine($"{spec}: people win {w}/{people}, kills/deaths {(double)k/Math.Max(1,d):0.00}, {len/Math.Max(1,people)/1800.0:0.0} min | beats beginner {vb}/{bots}, regular {vr}/{bots}"); }
   return 0; } } }
EOFX
dotnet build Tools/Relay.Tools -c Release --nologo -v q 2>&1 | grep -E "error|Elapsed" | sort -u | head
dotnet run --no-build -c Release --project Tools/Relay.Tools -- try 160 60 131000 beginner,reactionTicks=23,commandGapTicks=14,lastHitErrorHp=125,aimErrorDegrees=19,guardPercent=13,guardErrorTicks=7,pressPercent=26,planPercent=6,sensePercent=15,slipPercent=47,fidgetPercent=41,noticeTicks=135,hesitateTicks=27,homePercent=21,restTicks=165,smithPercent=45,smithFromTicks=180,latePlanPercent=40 beginner,reactionTicks=23,commandGapTicks=14,lastHitErrorHp=125,aimErrorDegrees=19,guardPercent=13,guardErrorTicks=7,pressPercent=26,planPercent=6,sensePercent=15,slipPercent=47,fidgetPercent=41,noticeTicks=135,hesitateTicks=27,homePercent=21,restTicks=165,smithPercent=45,smithFromTicks=180,latePlanPercent=45 beginner,reactionTicks=23,commandGapTicks=14,lastHitErrorHp=125,aimErrorDegrees=19,guardPercent=13,guardErrorTicks=7,pressPercent=26,planPercent=6,sensePercent=15,slipPercent=47,fidgetPercent=41,noticeTicks=135,hesitateTicks=27,homePercent=21,restTicks=165,smithPercent=45,smithFromTicks=180,latePlanPercent=50
