using Relay.Sim;
/// One player. Knows positions at once, sees casts only after React ticks, and errs.
public sealed class Bot
{
    readonly int seat; readonly Random rnd; readonly double skill; readonly int react; int seq=1;
    int target, targetUntil, strafeUntil, strafe=1, wAt=-1, dodgeUntil=-1, nextIdea; Vec2 dodgeDir; int lastMoveTick=-9;
    readonly List<(int see,int hit,int src,char kind,double p)> threats=new();
    int recentDamageTick=-999;
    public Bot(int seat, Random rnd, double skill){this.seat=seat;this.rnd=rnd;this.skill=skill;react=skill<0.3?11:skill<0.6?9:7;}
    static double Len(Vec2 v)=>Math.Sqrt((double)v.X*v.X+(double)v.Y*v.Y);
    static Vec2 Scale(Vec2 v,double to){double l=Math.Max(1,Len(v));return new Vec2((int)(v.X/l*to),(int)(v.Y/l*to));}
    static char KindOf(HeroState h)=>h.Def.Basic.ProjectileSpeedMmPerSec>0?'K':h.Def.R!=null?'J':'B';
    public void Hear(WorldState w, SimEvent e)
    {
        var me=w.Heroes[seat];
        if(e.TargetId==me.EntityId&&e.Kind==SimEventKind.Damage){recentDamageTick=e.Tick;return;}
        if(e.TargetId==me.EntityId&&e.Kind==SimEventKind.Blocked){lastThreat=e.Tick;return;}
        if(!EntityIds.IsHero(e.SourceId))return; var s=w.Heroes[e.SourceId-1]; if(s.Team==me.Team)return;
        double d=Len(s.Position-me.Position);
        if(e.Kind==SimEventKind.AttackStarted&&e.TargetId==me.EntityId)
        {   int fly=s.Def.Basic.ProjectileSpeedMmPerSec>0?(int)((d-500)*30/22000):0;
            threats.Add((e.Tick+react,e.Tick+s.Def.Basic.WindupTicks+fly,e.SourceId,'b',0.25)); }
        if(e.Kind==SimEventKind.CastStarted)
        {   var a=s.Def.Ability((AbilitySlot)e.Amount); char k=KindOf(s);
            // is it aimed at me?
            if(e.Amount==0&&k=='J'&&d<4200){threats.Add((e.Tick+react,e.Tick+(a.Finisher?.FirstTick??a.Strikes.Value.FirstTick),e.SourceId,'c',0.75)); if(rnd.NextDouble()<0.15*skill*2)threats.Add((e.Tick,e.Tick+a.Strikes.Value.FirstTick+a.Strikes.Value.EveryTicks,e.SourceId,'j',1));}
            if(e.Amount==1&&k=='B'&&s.Def.S.Is("vanguard")&&d<4000)threats.Add((e.Tick+react,e.Tick+12,e.SourceId,'u',0));
            if(e.Amount==0&&k=='B'&&d<3700)threats.Add((e.Tick,e.Tick+6,e.SourceId,'s',0.25));
            if(e.Amount==2&&k=='B'&&a.Dash?.Hit!=null&&d<a.Dash.Value.DistanceMm+1500)threats.Add((e.Tick+Math.Min(react,7),e.Tick+3+(int)(Math.Max(0,d-1000)*9/a.Dash.Value.DistanceMm),e.SourceId,'e',0.6));
            if(e.Amount==3&&a.Shot is ShotDef sh&&d<sh.RangeMm+1000)threats.Add((e.Tick+react,e.Tick+sh.ReleaseTick+(int)(Math.Max(0,d-2000)*30/sh.SpeedMmPerSec),e.SourceId,'r',0.8));
            if(e.Amount==0&&k=='K'&&d<a.Shot.Value.RangeMm+500)threats.Add((e.Tick+react,e.Tick+6+(int)(Math.Max(0,d-1000)*30/20000),e.SourceId,'t',0.5));
        }
    }
    StampedCommand Cmd(WorldState w,Verb v,int t,Vec2 aim)=>new(w.Tick,new Command(seat,seq++,w.Tick,v,t,aim.X,aim.Y));
    static bool Ready(WorldState w,HeroState h,AbilitySlot s){var a=h.Def.Ability(s);var st=h.Abilities[(int)s];return a!=null&&st.Charges>0&&w.Tick>=st.NextCastTick&&w.Tick>=a.UnlockTick;}
    public void Think(WorldState w,List<StampedCommand> o)
    {
        var me=w.Heroes[seat]; if(!me.IsAlive)return; int now=w.Tick;
        bool chance(double p)=>rnd.NextDouble()<p;
        var foes=w.Heroes.Where(h=>h.Team!=me.Team&&h.IsAlive).ToList(); if(foes.Count==0)return;
        char kind=KindOf(me);
        if(now>=targetUntil||!w.Heroes[target].IsAlive||w.Heroes[target].Team==me.Team)
        {   target=foes.OrderBy(f=>Len(f.Position-me.Position)/1000+4.0*f.Hp/1500+rnd.NextDouble()*2+(kind=='J'&&KindOf(f)=='K'?-2:0)).First().Seat; targetUntil=now+30; }
        var foe=w.Heroes[target]; Vec2 way=foe.Position-me.Position; double dist=Len(way);
        var near=foes.OrderBy(f=>Len(f.Position-me.Position)).First(); double nd=Len(near.Position-me.Position);
        // threats
        for(int i=threats.Count-1;i>=0;i--)
        {   var t=threats[i]; if(now>t.hit){threats.RemoveAt(i);continue;} if(now<t.see)continue; threats.RemoveAt(i);
            var src=w.Heroes[t.src-1]; if(!src.IsAlive)continue; if(t.kind!='b'&&t.kind!='t'&&t.kind!='s'&&t.kind!='e'&&!src.Cast.HasValue)continue;
            // is it on my line?
            if((t.kind=='r'||t.kind=='t')&&src.Cast is ActiveCast sc){var to=me.Position-src.Position;double side=Math.Abs(((double)sc.Aim.X*to.Y-(double)sc.Aim.Y*to.X)/Math.Max(1,Math.Sqrt((double)sc.Aim.X*sc.Aim.X+(double)sc.Aim.Y*sc.Aim.Y))); if(side>2500)continue;}
            if(wAt<now&&Ready(w,me,AbilitySlot.W)&&!me.Def.S.Is("vanguard")&&chance(t.p*(0.4+skill))) { wAt=Held(me)?now+rnd.Next(3):Math.Max(now,t.hit-3+(int)Math.Round((rnd.NextDouble()+rnd.NextDouble()-1)*(skill<0.3?7:skill<0.6?5:4))); wSrc=t.src; continue; }
            if(t.kind=='u'){ var away=me.Position-src.Position; if(kind!='B'&&Ready(w,me,AbilitySlot.E)&&!me.Cast.HasValue&&!me.Windup.HasValue&&chance(.2+.5*skill)){o.Add(Cmd(w,Verb.CastE,0,away));return;} continue; }
            if(t.kind=='c'||t.kind=='r')
            {
                // interrupt
                if(kind=='B'&&me.Def.E.Dash?.Hit!=null&&Ready(w,me,AbilitySlot.E)&&Len(src.Position-me.Position)<me.Def.E.Dash.Value.DistanceMm&&!me.Cast.HasValue&&chance(0.3+skill*.5)){o.Add(Cmd(w,Verb.CastE,0,src.Position-me.Position));return;}
                var line=src.Position-me.Position; var side=new Vec2(-line.Y,line.X); if(chance(.5))side=-side;
                dodgeDir=t.kind=='c'?-line:side;
                if(chance(0.3+0.6*skill)){ if(kind!='B'&&Ready(w,me,AbilitySlot.E)&&!me.Cast.HasValue&&chance(t.kind=='c'&&kind=='K'?0.9:0.45)&&!me.Windup.HasValue){o.Add(Cmd(w,Verb.CastE,0,dodgeDir));return;}
                    if(t.kind=='r'||kind=='K'||me.Hp<foe.Hp*0.7&&!Ready(w,me,AbilitySlot.Q)) dodgeUntil=t.hit; }
            }
        }
        if(wAt==now){wAt=-1; var s=w.Heroes[wSrc-1]; o.Add(Cmd(w,Verb.CastW,0,s.Position-me.Position));return;}
        if(me.IsBlocking)
        {
            if(upSince<0){upSince=now;lastThreat=now;} foreach(var f in foes)if(Len(f.Position-me.Position)<(KindOf(f)=='K'?7500:3300)&&(f.Windup.HasValue||f.Cast is ActiveCast fc&&fc.Slot!=AbilitySlot.W)&&InFront(me,f.Position))lastThreat=now;
            // a foe beside or behind him: the arms are no use. Nobody hits any more: neither.
            bool flank=foes.Any(f=>Len(f.Position-me.Position)<3000&&!InFront(me,f.Position))&&!foes.Any(f=>Len(f.Position-me.Position)<9000&&InFront(me,f.Position));
            bool full=me.DamageBuff?.BonusBp>=4000&&dist<2100;
            if(now-upSince>8&&(now-lastThreat>react+8||flank||full)&&chance(0.1+0.25*skill)){o.Add(dist<2600&&Ready(w,me,AbilitySlot.Q)?Cmd(w,Verb.CastQ,0,way):Cmd(w,Verb.AttackTarget,foe.EntityId,default));upSince=-1;return;}
            if(me.Order!=OrderKind.Attack&&now%6==0)o.Add(Cmd(w,Verb.Move,0,me.Position+Scale(way,1500)));
            return;
        }
        upSince=-1;
        // Under fire on the way to an archer he comes in behind his arms.
        if(Held(me)&&Ready(w,me,AbilitySlot.W)&&!me.Cast.HasValue&&now%5==0&&foes.Any(f=>Len(f.Position-me.Position)<(KindOf(f)=='K'?7000:2600)&&(f.Windup is AttackWindup fw&&fw.TargetId==me.EntityId))&&chance(0.03+0.06*skill)){wSrc=near.EntityId;o.Add(Cmd(w,Verb.CastW,0,near.Position-me.Position));return;}
        if(me.Cast.HasValue&&me.CastWalkingBp==0)return;
        // Whoever holds up his arms is no target from the front: another one, around him, or wait.
        if(foe.IsBlocking)
        {
            if(seenBlock<0){seenBlock=now+react;respects=chance(0.35+0.6*skill);}
            if(now>=seenBlock&&respects&&InFront(foe,me.Position))
            {
                var other=foes.Where(f=>!f.IsBlocking&&Len(f.Position-me.Position)<dist+2500).OrderBy(f=>Len(f.Position-me.Position)).FirstOrDefault();
                if(other!=null){target=other.Seat;targetUntil=now+30;foe=other;way=foe.Position-me.Position;dist=Len(way);}
                else
                {
                    if(me.Windup.HasValue&&now%3!=0)return;
                    if(now>=blockIdea){blockIdea=now+4; var back=new Vec2(-foe.Facing.X,-foe.Facing.Y); Vec2 to;
                        if(kind=='K'){to=me.Position-Scale(way,2500);}
                        else{ var side=new Vec2(-way.Y,way.X); long c=(long)foe.Facing.X*(me.Position.Y-foe.Position.Y)-(long)foe.Facing.Y*(me.Position.X-foe.Position.X); if(c<0)side=-side; to=dist>3500?me.Position-Scale(way,300):me.Position+Scale(-side,2000)+Scale(way,dist>1700?900:0);}
                        o.Add(Cmd(w,Verb.Move,0,to));}
                    return;
                }
            }
        } else seenBlock=-1;
        if(now<dodgeUntil&&!me.Windup.HasValue){ if(now%5==0)o.Add(Cmd(w,Verb.Move,0,me.Position+Scale(dodgeDir,4000)));return;}
        bool free=!me.Cast.HasValue&&!me.Windup.HasValue&&!me.Has(StatusKind.Stun);
        double lead(double speed,int rel)=>(dist/speed*30+rel);
        Vec2 vel=foe.CanWalk&&foe.MoveGoal is Vec2 g?Scale(g-foe.Position,foe.Def.SpeedMmPerSec/30.0):default;
        Vec2 Aim(double speed,int rel){double k=lead(speed,rel)*(0.4+0.6*skill)*(0.6+rnd.NextDouble()*.6);double noise=(rnd.NextDouble()-.5)*2*dist*0.12*(1.2-skill);var p=way+new Vec2((int)(vel.X*k),(int)(vel.Y*k));var n=Scale(new Vec2(-p.Y,p.X),noise);return p+n;}
        if(free&&now>=nextIdea)
        {
            nextIdea=now+3;
            if(kind=='J')
            {
                bool wAlive=me.DamageBuff.HasValue; double fin=300*(1+.03*me.Rank+(me.DamageBuff?.BonusBp??0)/10000.0)+me.Def.R.Shot.Value.ExecuteBelowBp/10000.0*foe.MaxHp;
                bool held=foe.Has(StatusKind.Stun)||foe.Cast.HasValue&&foe.CastWalkingBp==0;
                if(Ready(w,me,AbilitySlot.R)&&dist<10000&&(foe.Hp<fin?chance(.5):dist>2500&&(held||wAlive)?chance(.15):chance(.01))){o.Add(Cmd(w,Verb.CastR,0,Aim(18000,me.Def.R.Shot.Value.ReleaseTick)));return;}
                if(Ready(w,me,AbilitySlot.Q)&&dist<2500&&chance(.45)){o.Add(Cmd(w,Verb.CastQ,0,way));return;}
                if(Ready(w,me,AbilitySlot.E)&&dist>(KindOf(foe)=='K'?3200:4200)&&dist<9000&&chance(.25)){o.Add(Cmd(w,Verb.CastE,0,Aim(19000,0)));return;}
                if(Ready(w,me,AbilitySlot.E)&&me.Hp<250&&foe.Hp>400&&dist<3000&&!Ready(w,me,AbilitySlot.Q)&&chance(.1)){o.Add(Cmd(w,Verb.CastE,0,-way));dodgeDir=-way;dodgeUntil=now+45;return;}
            }
            if(kind=='B')
            {
                if(me.Def.S.Is("vanguard")&&Ready(w,me,AbilitySlot.W)&&foes.Count(f=>Len(f.Position-me.Position)<(me.Def.S.U("warcry")?4300:2900))>=(foes.Count>1&&skill>.3?1+(rnd.NextDouble()<.5?1:0):1)&&chance(.25)){o.Add(Cmd(w,Verb.CastW,0,way));return;}
                if(false&&Ready(w,me,AbilitySlot.E))
                    foreach(var a in w.Heroes.Where(h=>h.Team==me.Team&&h!=me&&h.IsAlive&&h.Hp<h.MaxHp*(.5+.4*skill)).OrderBy(h=>h.Hp))
                    {   var tw=a.Position-me.Position;double ad=Len(tw); if(ad>6500||ad<1500)continue; if(!foes.Any(f=>Len(f.Position-a.Position)<(KindOf(f)=='K'?8500:4500)))continue; if(!chance(.35))continue;
                        o.Add(Cmd(w,Verb.CastE,0,tw)); return; }
                if(me.Def.E.Dash.Value.Hit!=null&&Ready(w,me,AbilitySlot.E)&&dist>1400&&dist<me.Def.E.Dash.Value.DistanceMm+700&&chance(dist>2800?.35:.08)){o.Add(Cmd(w,Verb.CastE,0,Aim(12000,3)));return;}
                if(Ready(w,me,AbilitySlot.Q)&&dist<2950&&chance(.5)){o.Add(Cmd(w,Verb.CastQ,0,way));return;}
            }
            if(kind=='K')
            {
                var q=me.Def.Q.Shot.Value; double reach=me.Def.Basic.RangeMm;
                if(Ready(w,me,AbilitySlot.R)&&dist>4500&&dist<13500&&(foe.Hp<330*(1+.03*me.Rank)?chance(.4):foe.Has(StatusKind.Stun)||foe.Has(StatusKind.Slow)||foe.Cast.HasValue&&foe.CastWalkingBp==0?chance(.15):chance(.02))){o.Add(Cmd(w,Verb.CastR,0,Aim(20000,24)));return;}
                bool hunter=false;
                if(Ready(w,me,AbilitySlot.E)&&(nd<3300&&chance(.35)||hunter&&nd<5200&&chance(.12))){var aw=me.Position-near.Position;var side=new Vec2(-aw.Y,aw.X);if(chance(.5))side=-side;o.Add(Cmd(w,Verb.CastE,0,Scale(aw,1000)+Scale(side,nd<3300?400:900)));return;}
                if(Ready(w,me,AbilitySlot.Q)&&dist<q.RangeMm-700&&chance(.25)){o.Add(Cmd(w,Verb.CastQ,0,Aim(20000,6)));return;}
            }
        }
        // walking and basics
        if(kind=='K')
        {
            double reach=me.Def.Basic.RangeMm; double keep=reach*0.9;
            bool wait=me.AttackReadyTick>now+2||me.Cast.HasValue;
            if(!me.Windup.HasValue&&wait&&nd<keep){ if(now>=strafeUntil){strafe=chance(.5)?1:-1;strafeUntil=now+12+rnd.Next(18);} var aw=me.Position-near.Position; var side=Scale(new Vec2(-aw.Y,aw.X),600*strafe); if(now-lastMoveTick>=4){lastMoveTick=now;o.Add(Cmd(w,Verb.Move,0,me.Position+Scale(aw,2000)+Scale(side,1200)));} return; }
        }
        if(dist>11000){if(now%10==0)o.Add(Cmd(w,Verb.Move,0,foe.Position));return;}
        if(me.Order!=OrderKind.Attack||me.OrderTargetId!=foe.EntityId)
        {
            o.Add(Cmd(w,Verb.AttackTarget,foe.EntityId,default)); return;
        }
        // weave against shooters while closing in
        if(kind!='K'&&KindOf(foe)=='K'&&dist>3500&&now>=strafeUntil&&chance(.02+.05*skill)){strafeUntil=now+20;var side=Scale(new Vec2(-way.Y,way.X),chance(.5)?1500:-1500);dodgeDir=Scale(way,2200)+side;dodgeUntil=now+7;}
    }
    int wSrc, upSince=-1, lastThreat=-999, seenBlock=-1, blockIdea; bool respects;
    static bool Held(HeroState h)=>h.Def.W?.Guard?.IsHeld==true;
    static bool InFront(HeroState b,Vec2 from)=>Angles.WithinHalfAngle(b.Facing,from-b.Position,62);
}
