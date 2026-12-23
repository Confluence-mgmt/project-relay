export PATH="$HOME/.dotnet:$PATH"
cat > Tools/Relay.Tools/Match/Ab.cs <<'P'
using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Relay.Sim; using Relay.Content;
namespace Relay.Tools { public sealed class AbCommand : ICliCommand { public string Name=>"ab"; public string Help=>"";
 static IReadOnlyList<IBotMode> Modes(string c){ var u=BotPlayer.UsualModes().Where(m=>!(m is AssaultMode)).ToList(); if(c=="old") return u; var p=c.Split('/').Select(int.Parse).ToArray(); // from/want/chance/keepGroup
   if(p[3]==0) u.RemoveAll(m=>m is GroupMode||m is SiegeMode); u.Insert(1,new AssaultMode(p[0]*1800,p[1],p[2]*1800,p[4])); return u; }
 public int Run(string[] a){ var map=MatchMaps.FullCrossroads.Map; map.MakeAll(); int n=int.Parse(a[0]); var sk=BotSkill.Find(a[1])!;
  foreach(var pair in a.Skip(2)){ var ab=pair.Split(':'); int won=0,dec=0,core=0,lead=0,leads=0; var ends=new List<int>(); var gate=new List<int>(); 
   Parallel.For(0,n,i=>{ bool blue=i%2==0; ulong seed=40000+(ulong)i; var sim=new Simulation(seed,Enumerable.Repeat(JinwooKit.Hero,6).ToArray(),map); var w=sim.World; int c=0,g=0,l=0;
    var bots=new MatchBots(map,Enumerable.Range(0,6).Select(s=>new BotPlayer(s,MatchBots.RoleOf(s),sk,seed,((s<3)==blue?"a-":"b-")+s%3,Modes((s<3)==blue?ab[0]:ab[1]))).ToArray());
    while(!w.IsOver){ var t=sim.Step(bots.Think(w)); foreach(var d in t.Deaths){ if(d.Kind==UnitKind.Core)c=1; if(d.Kind==UnitKind.Gate&&g==0)g=w.Tick; } if(w.Tick==14400) l=w.Heroes.Sum(h=>h.Team==Team.Blue?h.Rank:-h.Rank); }
    lock(ends){ ends.Add(w.Tick); if(g>0)gate.Add(g); core+=c; bool bw=w.Status==MatchStatus.BlueWins; if(w.Status!=MatchStatus.Draw){dec++; if(bw==blue)won++; if(l!=0){leads++; if((l>0)==bw)lead++;}} } });
   ends.Sort(); gate.Sort(); string C(int t)=>$"{t/1800}:{t/30%60:00}";
   Console.WriteLine($"{pair}: won {100*won/dec}% of {dec}, core {100*core/n}%, quarter {C(ends[n/4])} half {C(ends[n/2])} 3/4 {C(ends[n*3/4])}, at 15:00 {100*ends.Count(t=>t>=27000)/n}%, gate in {100*gate.Count/n}% half {(gate.Count==0?"":C(gate[gate.Count/2]))}, more ranks at 8 wins {100*lead/Math.Max(1,leads)}% of {leads}"); }
  return 0; } } }
P
sed -i -E 's/^    internal /    public /' Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/*.cs
dotnet build Tools/Relay.Tools -c Release --nologo -v q | grep -E "error|rror\(s\)" | sort -u | head
dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll ab 200 regular 9/94/2/1/74:old 11/94/2/1/74:old 11/94/2/1/74:99/94/2/1/74 11/94/2/1/90:99/94/2/1/74
