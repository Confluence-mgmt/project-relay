export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cl(){ dotnet test Tests/Relay.Client.Tests --logger "console;verbosity=detailed" --filter "FullyQualifiedName~PressReviewClient" 2>&1 | grep -E "error CS|RES|xception" | sort -u | sed "s/^/$1 /" | cut -c1-500; }
cl NEW
python3 - <<"P"
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/';C=S+'Casting/CastingStage.cs';K=S+'Casting/KeptCasts.cs';R_=S+'Loop/Stages/Recall/RecallStage.cs';O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'
muts=[
('refused takes away',C,'if (tick.CastRefusals.Count > refusals) hero.BufferedCast = waited;','_ = refusals + (waited.HasValue ? 1 : 0);'),
('older press wins',C,'if (tick.CastRefusals.Count > refusals) hero','if (tick.CastRefusals.Count > refusals || waited.HasValue) hero'),
('two on one tick',C,'if (hasCast || world.Tick <','if (world.Tick <'),
('windup stays',C,'                hero.Windup = null;\n                tick.AddEvent(world, SimEventKind.AttackCancelled','                tick.AddEvent(world, SimEventKind.AttackCancelled'),
('cancel costs',C,'                hero.Windup = null;\n                tick.AddEvent(world, SimEventKind.AttackCancelled','                hero.Windup = null; hero.AttackReadyTick = world.Tick + 30;\n                tick.AddEvent(world, SimEventKind.AttackCancelled'),
('no cancel event',C,'tick.AddEvent(world, SimEventKind.AttackCancelled, windup.CastId, hero.EntityId, windup.TargetId);','_ = windup;'),
('through forgotten',C,'isKept ? order : new BufferedCast','new BufferedCast'),
('root holds all',C,'order.Slot == AbilitySlot.E ? Math.Max','true ? Math.Max'),
('kept is asked as new',C,'CastRefusalReason? why = isKept','CastRefusalReason? why = isKept && world.Tick < 0'),
('held block holds',K,'ability.Guard?.IsHeld == true || ',''),
('brace holds',K,' || (dashStopped && Braces.LetsGo(ability))',''),
('one tick late',K,'return startTick + ability.ControlTick;','return startTick + ability.ControlTick + 1;'),
('cast holds four only',K,'if (heldUntil <= now && now < free','if (now < free'),
('five ticks',K,'now < free - CastingStage.BufferTicks','now < free - CastingStage.BufferTicks - 1'),
('stun five',K,'now + CastingStage.BufferTicks, heldUntil','now + CastingStage.BufferTicks + 1, heldUntil'),
('stun not through cast',K,'Math.Max(now + CastingStage.BufferTicks, heldUntil)','now + CastingStage.BufferTicks'),
('charge one late',K,'state.NextChargeTick <= Math.Max(now, free)','state.NextChargeTick <= Math.Max(now, free) + 1'),
('charge one early',K,'state.NextChargeTick <= Math.Max(now, free)','state.NextChargeTick < Math.Max(now, free)'),
('waits for any charge',K,'return isCharged ?','return isCharged || heldUntil > now ?'),
('charge not in FreeAt',K,'state.Charges > 0 ? 0 : state.NextChargeTick);','0);'),
('new stun ignored',K,'stunnedUntil > keptThrough || ',''),
('new root ignored',K,' || disabledUntil > Math.Max(keptThrough, heldUntil)',''),
('new root always',K,'disabledUntil > Math.Max(keptThrough, heldUntil)','disabledUntil > keptThrough'),
('recall keeps cast',R_,'            hero.BufferedCast = null;\n',''),
('recall refused in block',R_,'(!Braces.MayAct(hero) && !hero.IsBlocking)','!Braces.MayAct(hero)'),
('recall block silent',R_,'            if (hero.IsBlocking) Blocks.End(world, tick, hero); // ruling R120\n',''),
('client: refused replaces',O,'if (HasStarted(kept, slot, snapshot) || Waits(kept, snapshot)) _kept = kept;','_kept = kept;'),
('client: started does not',O,'HasStarted(kept, slot, snapshot) || Waits(kept, snapshot)) _kept','Waits(kept, snapshot)) _kept'),
('client: second not next',O,'kept.ReadTo + 1) >=','0) >='),
('client: through lost',O,'kept.Through ??= disabled;',''),
('client: through 0',O,'kept.Order.Aim, kept.Through ?? 0','kept.Order.Aim, 0'),
]
F='&FullyQualifiedName!~PressReview'
R=[('Tests/Relay.Sim.Tests',['-c','Release'],'|'.join('(FullyQualifiedName~Tests.'+x+F+')' for x in ['Casting','Heroes','Combat','Recall','World'])),('Tests/Relay.Client.Tests',[],'FullyQualifiedName!~PressReview')]
for n,f,a,b in muts:
    raw=open(f,'rb').read(); s=raw.decode('utf-8-sig').replace('\r\n','\n')
    if s.count(a)<1: print('NOT FOUND',n,flush=True);continue
    open(f,'w').write(s.replace(a,b,1)); res=[]
    for p,o,flt in R:
        if res: break
        q=subprocess.run(['dotnet','test',p]+o+['--filter',flt],capture_output=True,text=True); t=q.stdout+q.stderr
        if 'error CS' in t: res=['BUILD '+re.findall(r'error CS\d+[^\[]*',t)[0][:110]]
        elif q.returncode: res=sorted({x.split('.')[-1].split('(')[0] for x in re.findall(r'Failed ([\w.]+)',t)}-{''}) or ['?']
    print('caught' if res else 'SURVIVED',n,'|',', '.join(res)[:170],flush=True)
    open(f,'wb').write(raw)
P
git fetch -q --depth 1 origin da74c78151b7c0c7423328c95e9a261d7f00a6f2 2>/dev/null || git fetch -q --unshallow origin; git rm -rq --cached Game >/dev/null; rm -rf Game Tests/Relay.Client.Tests.bak; cp Tests/Relay.Client.Tests/PressReviewClient.cs /tmp/p.cs
git checkout -f da74c78151b7c0c7423328c95e9a261d7f00a6f2 -- Game Tests && cp /tmp/p.cs Tests/Relay.Client.Tests/PressReviewClient.cs && cl OLD
