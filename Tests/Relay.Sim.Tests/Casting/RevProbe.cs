using Relay.Sim;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Casting
{
    public class RevProbe
    {
        readonly ITestOutputHelper O; public RevProbe(ITestOutputHelper o)=>O=o;
        static Vec2 At(int x,int y)=>new Vec2(x,y);
        [Fact] public void WallThenWalkIn()
        {
            foreach (var kit in new[]{JinwooKit.Practice, BraumKit.Hero})
            foreach (int gap in new[]{0,300,600,1000,2000})
            foreach (int off in new[]{0,1,2,3,4,5,6}) {
                var m = new PracticeMatch(kit, JinwooKit.Practice, At(Crossroads.HalfWidthMm-gap-1300, 700));
                m.Hero.Position = At(Crossroads.HalfWidthMm-gap,0);
                m.At(0,Verb.CastE,1000); if(off==0) m.At(0,Verb.Move,Crossroads.HalfWidthMm,0,seat:3); else m.At(off,Verb.Move,Crossroads.HalfWidthMm,0,seat:3);
                var s=""; Vec2 p=m.Hero.Position;
                for(int t=m.World.Tick+1;t<22;t++){ m.Until(t); int d=(int)(m.Hero.Position-p).Length; if(d>700){ s+=$" t{t-1}: {p}->{m.Hero.Position} foe {m.Enemy.Position}";} p=m.Hero.Position; }
                if(s!="") O.WriteLine($"{(kit==BraumKit.Hero?"braum":"jin")} gap {gap} off {off}:{s}");
            }
            // root mid dash, foe walks into him
            foreach(int dx in new[]{-1300,1300}) foreach(int dy in new[]{0,400,900}) {
                var m=new PracticeMatch(JinwooKit.Practice,JinwooKit.Practice,At(1928+dx,dy));
                m.At(0,Verb.CastE,1000).At(0,Verb.Move,1928,0,seat:3).Until(3);
                m.Hero.Statuses=new[]{new Status(StatusKind.Root,4,0,30)};
                var s="";Vec2 p=m.Hero.Position;
                for(int t=4;t<20;t++){m.Until(t); if(m.Hero.Position!=p) s+=$" t{t-1}:{m.Hero.Position} foe {m.Enemy.Position}"; p=m.Hero.Position;}
                O.WriteLine($"root dx{dx} dy{dy}{s}");
            }
        }
        [Fact] public void Crowd()
        {
            int worst=0, n=0, pushed=0; var rnd=new Random(5); string ex="";
            int far=0; string exf="";
            for(int k=0;k<20000;k++){
                var m=new PracticeMatch(JinwooKit.Practice,JinwooKit.Practice);
                bool wall=k%2==0; int bx=wall?Crossroads.HalfWidthMm:0;
                var pl=new Vec2[6]; bool ok=true;
                for(int i=0;i<6;i++){ int tries=0; do { pl[i]=At(bx-rnd.Next(5000),(wall?Crossroads.HalfHeightMm:0)-rnd.Next(3500)); tries++; } while(tries<200 && Enumerable.Range(0,i).Any(j=>(pl[j]-pl[i]).LengthSquared<1000000)); if(tries>=200) ok=false; }
                if(!ok) continue;
                for(int i=0;i<6;i++) m.World.Heroes[i].Position=pl[i];
                int dashers=1+k%3/2; int ax=rnd.Next(2001)-1000, ay=rnd.Next(2001)-1000;
                m.At(0,Verb.CastE,ax,ay); if(dashers==2) m.At(0,Verb.CastE,rnd.Next(2001)-1000,rnd.Next(2001)-1000,seat:3);
                for(int t=1;t<14;t++){ var b=m.World.Heroes.Select(h=>h.Position).ToArray(); m.Until(t);
                    for(int i=0;i<6;i++){ int d=(int)(m.World.Heroes[i].Position-b[i]).Length;
                        if(i==0||(i==3&&dashers==2)){ if(d>1700){far++; if(exf.Length<900) exf+=$"\n seed{k} t{t-1} seat{i} {b[i]}->{m.World.Heroes[i].Position}";} continue;}
                        if(d>3){pushed++; if(d>worst){worst=d; ex=$"k{k} t{t-1} seat{i} by {d} dashers {dashers} aim {ax},{ay} places {string.Join(" ",pl)}";}}
                    }}
                n++;
            }
            O.WriteLine($"{n} crowds, standing pushed {pushed} times, worst {worst}: {ex}\n far landings {far}{exf}");
        }
        [Fact] public void Mirror()
        {
            int bad=0; var ex="";
            for(int k=0;k<6000;k++){
                var r=new Random(k); var pl=new Vec2[6]; for(int i=0;i<6;i++) pl[i]=At(r.Next(9000)-4500,r.Next(7000)-3500);
                var kits=new[]{JinwooKit.Practice,BraumKit.Hero};
                int[] kk=Enumerable.Range(0,6).Select(_=>r.Next(2)).ToArray();
                var a=new Simulation(1,kk.Select(q=>kits[q]).ToArray()); var b=new Simulation(1,Enumerable.Range(0,6).Select(i=>kits[kk[(i+3)%6]]).ToArray());
                for(int i=0;i<6;i++){a.World.Heroes[i].Position=pl[i]; var q=pl[(i+3)%6]; b.World.Heroes[i].Position=At(-q.X,q.Y);}
                int seq=0;
                for(int t=0;t<90;t++){
                    var ca=new List<StampedCommand>(); var cb=new List<StampedCommand>();
                    for(int i=0;i<6;i++) if(r.Next(12)==0){ var v=new[]{Verb.CastE,Verb.CastE,Verb.CastE,Verb.CastR,Verb.CastW,Verb.CastQ,Verb.Move}[r.Next(7)]; int foe=(i<3?3:0)+r.Next(3); var w=a.World.Heroes[foe].Position-(v==Verb.Move?default:a.World.Heroes[i].Position); seq++;
                        ca.Add(new StampedCommand(t,new Command(i,seq,0,v,0,w.X,w.Y))); cb.Add(new StampedCommand(t,new Command((i+3)%6,seq,0,v,0,-w.X,w.Y))); }
                    a.Step(ca.ToArray()); b.Step(cb.OrderBy(c=>c.Command.Seat).ToArray());
                    bool diff=false; for(int i=0;i<6;i++){var p=a.World.Heroes[i];var q=b.World.Heroes[(i+3)%6]; if(p.Position.X!=-q.Position.X||p.Position.Y!=q.Position.Y||p.Hp!=q.Hp) {diff=true; if(bad<8) ex+=$"\n k{k} t{t} seat{i} {p.Position} hp{p.Hp} vs {q.Position} hp{q.Hp} lastcast {p.Cast?.Slot}";}}
                    if(diff){bad++;break;}
                }
            }
            O.WriteLine($"mirror bad {bad}{ex}");
        }
    }
}
