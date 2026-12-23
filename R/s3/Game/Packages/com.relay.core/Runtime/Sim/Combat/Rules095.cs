#nullable disable
using System; using System.Collections.Generic; using System.Linq;
namespace Relay.Sim
{
    public static class Rules095
    {
        public static Action<WorldState,TickData> Economy;
        public delegate bool Block(WorldState w,HeroState t,in PendingHit h,int d);
        static int V(string k,int d)=>Forge.V(k,d);
        static int Reduced(long dmg,int res){return (int)Math.Max(1,(2*dmg*100+100+Math.Max(0,res))/(2*(100+Math.Max(0,res))));}
        static int Farm(HeroState by)=>by.Def.S.Is("vanguard")?V("van.farm",10000):by.Def.S.DmgBp;
        static int Minutes(WorldState w)=>w.Tick/1800;
        // units grow with the clock
        public static int OnMinion(WorldState w,in PendingHit h,int d){ var by=w.FindHero(h.SourceId); int g=100+V("min.grow",4)*Minutes(w); if(by==null)return d; long x=Extra(w,by,h,d,out _); if(by.Def.S!=null)x=x*Farm(by)/10000; return (int)Math.Max(1,x*100/g); }
        public static int OnGate(WorldState w,in PendingHit h){ var by=w.FindHero(h.SourceId); long x=h.BaseDamage; if(by?.Def.S!=null){ x=Extra(w,by,h,h.BaseDamage,out _)*Farm(by)/10000; x=x*100/(100+V("gate.ar",12)*Minutes(w)); by.Y.GateHits++; } return (int)Math.Max(1,x); }
        public static int CampTaken(WorldState w,in PendingHit h){ var by=w.FindHero(h.SourceId); int g=100+V("camp.grow",5)*Minutes(w); long bp=10000L*100/g; if(by?.Def.S!=null){ long e=Extra(w,by,h,h.BaseDamage,out _); bp=bp*e/Math.Max(1,h.BaseDamage)*Farm(by)/10000; } return (int)bp; }
        public static void OnUnit(WorldState w,TickData t,in PendingHit h,int taken){ var by=w.FindHero(h.SourceId); if(by?.Def.S==null||taken<=0)return; if(!by.Y.Slot.ContainsKey(h.CastId)) Heal(w,by,taken*by.Def.S.Ls/10000); }
        static long Extra(WorldState w,HeroState by,in PendingHit h,int d,out bool basic)
        {
            basic=!by.Y.Slot.TryGetValue(h.CastId,out int slot); var s=by.Def.S; if(s==null)return d;
            long x=d; int dyn=by.DynAd; if(dyn>0)x+=dyn*(long)(basic?100:s.Ratio[slot])/100;
            if(basic&&by.Y.Crits.Contains(h.CastId))x=x*s.CritDmg/10000; if(!basic&&slot==0&&!EntityIds.IsHero(h.TargetId)){ if(s.Is("iron"))x=x*V("iron.farm",126)/100; if(s.Is("kill"))x=x*V("kill.farm",103)/100; } return x;
        }
        public static void Heal(WorldState w,HeroState h,int amount)
        {
            if(amount<=0||!h.IsAlive)return; if(h.Y.AntiHealEnd>w.Tick)amount=amount*6/10; int room=h.MaxHp-h.Hp,got=Math.Min(room,amount); h.Hp+=got;h.Y.Healed+=got;
            if(amount>got&&h.Def.S.Has.Contains("thread")){ int have=h.Shields.Sum(z=>z.Amount); int more=Math.Min(amount-got,h.MaxHp/10-have); if(more>0)HeroEffects.GiveShield(w,new TickData(w,OpenTerrain.Instance,null,null),h,0,h.EntityId,more,150); }
        }
        public static void Sooner(HeroState hero,AbilitySlot slot,int ticks,int now){ AbilityState s=hero.Abilities[(int)slot]; if(s.NextChargeTick>now)hero.Abilities[(int)slot]=new AbilityState(s.Charges,Math.Max(now+1,s.NextChargeTick-ticks),s.NextCastTick); }
        public static void Blocked(WorldState w,TickData t,HeroState me,in PendingHit h)
        {
            var s=me.Def.S; if(s==null||!EntityIds.IsHero(h.SourceId))return;
            if(s.Is("iron")){ me.Y.Layers=Math.Min(10,me.Y.Layers+(s.U("reversal")?V("iron.rev",10):V("iron.block",1))); me.Y.LayersEnd=w.Tick+120; }
            if(s.Has.Contains("counter"))me.Y.CounterEnd=w.Tick+120;
        }
        public static void Taunt(WorldState w,TickData t,HeroState me,int castId)
        {
            int r=me.Def.S.U("warcry")?5000:V("van.r",3500),n=0;
            foreach(var f in w.Heroes)if(f.IsAlive&&f.Team!=me.Team&&w.Tick>=f.ImmuneEndTick&&Ranges.InRange(me.Position,f.Position,r)){ int ticks=V("van.t",20)*(10000-(f.Def.S?.Ten??0))/10000; HeroEffects.AddStatus(f,new Status(StatusKind.Taunt,me.EntityId,0,w.Tick+ticks)); n++; }
            if(me.Def.S.U("unbreakable")&&n>0)HeroEffects.GiveShield(w,t,me,castId,me.EntityId,n*me.MaxHp*V("van.sh",8)/100,90);
        }
        static bool IsIn(HeroState h,string item)=>h.Def.S!=null&&h.Def.S.Has.Contains(item);
        public static void Resolve(WorldState w,TickData tick,in PendingHit hit,HeroState target,Block block)
        {
            var by=w.FindHero(hit.SourceId); var T=target.Def.S; int now=w.Tick; bool basic=false; long raw=hit.BaseDamage; bool magic=false,truth=false,pure=false; Stats S=by?.Def.S; int slot=-1;
            int bp=Braces.TakenBp(target,hit.ToSource,now);
            if(S!=null)
            {
                raw=Extra(w,by,hit,hit.BaseDamage,out basic); if(!basic)slot=by.Y.Slot[hit.CastId]; magic=!basic&&S.Magic[slot];
                bool cross=slot==0&&S.Hero=="J"&&by.Cast is ActiveCast c&&c.CastId==hit.CastId&&now-c.StartTick>=by.Def.Q.Finisher.Value.FirstTick;
                if(cross&&S.Is("kill")){ int landed=by.Y.ChainCast==hit.CastId?by.Y.ChainHits[target.EntityId]:0; if(landed>=4){raw=raw*V("kill.crit",15000)/10000;pure=true;} }
                if(basic&&S.Is("longbow")){ long mm=(target.Position-by.Position).Length; if(mm<3500)raw=raw*V("long.near",8000)/10000; }
                if(basic&&S.Is("hunter")&&S.U("twin")&&by.Y.TauntHits>0){by.Y.TauntHits=0;raw=raw*15/10;}
                raw=raw*S.DmgBp/10000;
                if(IsIn(by,"giant")&&target.MaxHp>by.MaxHp)raw+=raw*Math.Min(V("giant.max",8),(target.MaxHp-by.MaxHp)/75)/100;
                if(IsIn(by,"ambush")&&now-by.Y.LastHitOn[target.EntityId]>=240)raw+=V("ambush.flat",30)+S.Ad*V("ambush.pct",20)/100;
                if(IsIn(by,"counter")&&by.Y.CounterEnd>now&&!magic){raw+=target.MaxHp*V("counter.pct",8)/100;}
            }
            else if(by==null&&EntityIds.IsStructure(hit.SourceId)&&hit.BaseDamage>=200)truth=true;
            else raw=raw*(100+V("unit.grow",4)*Minutes(w))/100;
            int ar=T.Armor,mr=T.Mr; if(T.Is("iron")){int per=V("iron.per",200)+V("iron.lvl",0)*(T.Level-1);int up=target.Y.Layers*per/100;ar+=up;mr+=up;}
            if(S!=null){ if(S.Is("longbow")&&S.U("eagle")&&basic&&(target.Position-by.Position).Length>=7000)ar=ar*8/10; ar=ar*(10000-S.Pen)/10000-S.Leth; mr=mr*(10000-S.MPen)/10000; }
            long m=raw*(pure?10000:hit.AttackerBp)*bp/100000000L; target.Y.LastCombat=now; int damage=truth?(int)m:Reduced(m,magic?mr:ar);
            if(w.Heroes.Any(a=>a.Team==target.Team&&a.IsAlive&&IsIn(a,"banner")&&Ranges.InRange(a.Position,target.Position,6000)))damage=damage*(100-V("banner",6))/100;
            if(slot>=0&&IsIn(target,"hush")&&now>=target.Y.HushReady){damage=damage*(100-V("hush",40))/100;}
            CombatStage.tick0=tick;
            if(hit.CanBeBlocked&&block(w,target,hit,(int)Math.Max(1,m))){ tick.AddEvent(w,SimEventKind.Blocked,hit.CastId,hit.SourceId,hit.TargetId,damage); if(!(slot==0&&S!=null&&S.Is("warrior")&&S.U("splitter")))return; damage=Math.Max(1,damage*V("war.split",35)/100); }
            if(slot>=0&&T.Has.Contains("hush"))target.Y.HushReady=now+300;
            int shielded=HeroEffects.TakeFromShields(target,damage);
            if(shielded>0)tick.AddEvent(w,SimEventKind.ShieldDamaged,hit.CastId,hit.SourceId,hit.TargetId,shielded);
            int removed=Math.Min(damage-shielded,target.Hp);
            if(by!=null){target.Y.LastCombat=now;by.Y.LastCombat=now;by.Y.LastHitOn[target.EntityId]=now;by.Y.Dealt+=removed;}
            if(removed>0)
            {
                target.Hp-=removed; tick.AddEvent(w,SimEventKind.Damage,hit.CastId,hit.SourceId,hit.TargetId,removed,target.IsAlive?SimEventFlags.None:SimEventFlags.Lethal);
                if(target.IsAlive&&(long)target.Hp*10000<(long)target.MaxHp*hit.ExecuteBelowBp){int left=target.Hp;target.Hp=0;tick.AddEvent(w,SimEventKind.Executed,hit.CastId,hit.SourceId,hit.TargetId,left,SimEventFlags.Lethal);}
            }
            if(S!=null&&by.IsAlive)
            {
                if(basic)Heal(w,by,removed*S.Ls/10000);
                bool jq=S.Hero=="J"&&slot==0;
                if(jq){ if(by.Y.ChainCast!=hit.CastId){by.Y.ChainCast=hit.CastId;Array.Clear(by.Y.ChainHits,0,7);} by.Y.ChainHits[target.EntityId]++; }
                if(pure)by.Y.KillEnd=now+V("kill.ticks",90); if(S.Is("iron")&&(basic||jq)){by.Y.Layers=Math.Min(10,by.Y.Layers+1);by.Y.LayersEnd=now+120;}
                if(S.Is("warrior")){Rage(by,now);if(basic&&S.U("relentless"))Sooner(by,AbilitySlot.E,60,now); if(slot==0&&by.Y.Rage>=10)Heal(w,by,removed*V("war.heal",60)/100);}
                if(S.Is("hunter")&&basic)Sooner(by,AbilitySlot.E,V("hun.e",60),now);
                if(IsIn(by,"grudge")){by.Y.Grudge=Math.Min(5,by.Y.Grudge+1);by.Y.GrudgeEnd=now+120;}
                if(IsIn(by,"storm")&&basic){by.Y.Storm=Math.Min(5,by.Y.Storm+1);by.Y.StormEnd=now+90;}
                if(IsIn(by,"rust"))target.Y.AntiHealEnd=now+90;
                if(IsIn(by,"counter")&&by.Y.CounterEnd>now&&!magic)by.Y.CounterEnd=0;
                if(basic)
                {
                    int th=0; if(T.Is("vanguard"))th+=V("van.th",10)+V("van.thp",10)*(T.Armor)/100; if(T.Has.Contains("nettle")){th+=V("nettle.th",8)+V("nettle.thp",10)*T.BonusArmor/100;by.Y.AntiHealEnd=now+90;}
                    if(th>0&&by.Hp>1){int d=Math.Min(by.Hp-1,Reduced(th,S.Mr));by.Hp-=d;tick.AddEvent(w,SimEventKind.Damage,hit.CastId,target.EntityId,by.EntityId,d);}
                }
            }
            if(!target.IsAlive){ if(by!=null)Takedown(w,by,target,now); return; }
            if(S!=null&&T.Is("warrior"))Rage(target,now);
            if(T.Has.Contains("sash")&&target.Hp*100<target.MaxHp*35&&now>=target.Y.SashReady){target.Y.SashReady=now+1800;HeroEffects.GiveShield(w,tick,target,hit.CastId,target.EntityId,target.MaxHp*V("sash.sh",12)/100,V("sash.t",90));}
            bool steady=T.Is("iron")&&T.U("mountain")&&target.Y.Layers>=10;
            if(hit.Status is HitStatus st&&!steady){ int ticks=st.Kind==StatusKind.Slow?st.Ticks:st.Ticks*(10000-T.Ten)/10000; HeroEffects.AddStatus(target,new Status(st.Kind,hit.SourceId,st.AmountBp,now+ticks)); tick.AddEvent(w,SimEventKind.StatusApplied,hit.CastId,hit.SourceId,hit.TargetId,(int)st.Kind); }
            else if(slot==0&&S.Is("longbow")&&S.U("nail"))HeroEffects.AddStatus(target,new Status(StatusKind.Slow,hit.SourceId,3000,now+30));
            if(hit.Push is HitPush push&&!steady)HeroEffects.Push(target,push,tick.Terrain,now);
        }
        static void Rage(HeroState h,int now){h.Y.Rage=Math.Min(10,h.Y.Rage+1);h.Y.RageEnd=now+150;}
        // who dealt damage within 8 s has a part in it
        static void Takedown(WorldState w,HeroState killer,HeroState dead,int now)
        {
            for(int k=0;k<V("hun.lose",1);k++)if(dead.Y.HeadOrder.Count>0){dead.Y.Heads&=~(1<<dead.Y.HeadOrder[^1]);dead.Y.HeadOrder.RemoveAt(dead.Y.HeadOrder.Count-1);}
            foreach(var h in w.Heroes)
            {
                if(h.Team==dead.Team||(h!=killer&&now-h.Y.LastHitOn[dead.EntityId]>240))continue;
                h.Y.Kills[dead.EntityId]++; h.Y.TakeLog.Add(now*10+dead.EntityId);
                if(!h.IsAlive)continue;
                if(h.Def.S.Is("hunter")&&h.Y.Hunts<3){ int z=(dead.EntityId-1)%3; if((h.Y.Heads&1<<z)==0){h.Y.Heads|=1<<z;h.Y.HeadOrder.Add(z);h.Y.HeadsEver++;} if(h.Y.Heads==7){h.Y.Heads=0;h.Y.HeadOrder.Clear();h.Y.Hunts++;} }
                if(h.Def.S.Has.Contains("cloak")){Sooner(h,AbilitySlot.E,100000,now);h.SpeedBuff=new SpeedBuff(2500,now+60);}
                if(h.Def.S.Is("kill")&&h.Def.S.U("next")&&V("next",1)>0)Sooner(h,AbilitySlot.Q,100000,now);
            }
        }
        // every tick, for all heroes
        public static void Upkeep(WorldState w)
        {
            foreach(var h in w.Heroes){ if(!h.IsAlive||h.Def.S==null)continue; if(h.Def.S.U("trail")&&h.MoveGoal is Vec2 g&&h.SpeedBuff==null){ foreach(var f in w.Heroes)if(f.Team!=h.Team&&f.IsAlive&&(h.Y.Heads&1<<((f.EntityId-1)%3))==0&&Ranges.InRange(f.Position,h.Position,10000)&&(double)(g.X-h.Position.X)*(f.Position.X-h.Position.X)+(double)(g.Y-h.Position.Y)*(f.Position.Y-h.Position.Y)>0){h.SpeedBuff=new SpeedBuff(2000,w.Tick+2);break;} } if(w.Tick%30==0&&h.Hp<h.MaxHp){int k=h.Def.S.Regen; if(h.Def.S.Has.Contains("heart")&&w.Tick-h.Y.LastCombat>150)k+=h.MaxHp*2/100; if(h.Y.AntiHealEnd>w.Tick)k=k*6/10; h.Hp=Math.Min(h.MaxHp,h.Hp+k);} }
        }
    }
}
