export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/br.py <<'P'
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/Casting/'; C=S+'CastingStage.cs'; K=S+'KeptCasts.cs'; O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; W='Game/Assets/Relay/Runtime/Duel/WaitingSkill.cs'
R='Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs'
SIM=('Tests/Relay.Sim.Tests','Recall|Casting|JinwooTests|WalkingCastTests|BraumTests|KiteTests'); CL=('Tests/Relay.Client.Tests','PredictionTests|NewCastRulesTests'); U=('Tests/Unity/Relay.Game.CloudTests','')
B=[
('nothing broken',C,'if (hero.Windup is AttackWindup windup)','if (hero.Windup is  AttackWindup windup)',CL),
('older press wins',C,'if (tick.CastRefusals.Count > refusals) hero.BufferedCast = waited;','if (tick.CastRefusals.Count > refusals || (waited.HasValue && hero.BufferedCast.HasValue)) hero.BufferedCast = waited;',SIM),
('starts without its charge',K,'state.Charges > 0 ? 0 : state.NextChargeTick','0',SIM),
('client: refused press eats what waits',O,'if (HasStarted(kept, slot, snapshot) || Waits(kept, snapshot)) _kept = kept;','_kept = kept;',CL),
('client: never a newer one',O,'if (HasStarted(kept, slot, snapshot) || Waits(kept, snapshot)) _kept = kept;','_kept ??= kept;',CL),
('client: started one not noticed',O,'if (HasStarted(kept, slot, snapshot) || Waits(kept, snapshot)) _kept = kept;','if (Waits(kept, snapshot)) _kept = kept;',CL),
('client: forgets what waits',O,'            kept.Through ??= disabled;','            kept.Through ??= disabled; if (kept.ReadTo >= 0) return false;',CL),
('client: asks anew each time',O,'            kept.Through ??= disabled;','',CL),
('client: second of two on one tick',O,', kept.ReadTo + 1) >= snapshot.Tick',', 0) >= snapshot.Tick',CL),
('client: waits when over',O,'return Math.Max(KeptCasts.FreeAt(held, disabled, state), kept.ReadTo + 1) >= snapshot.Tick;','return true;',CL),
('recall leaves the arms up',R,'if (hero.IsBlocking) Blocks.End(world, tick, hero);','',SIM),
('recall refused behind his arms',R,'(!Braces.MayAct(hero) && !hero.IsBlocking)','!Braces.MayAct(hero)',SIM),
('stun leaves the guard',C,'if (ability.Guard.HasValue) hero.Guard = null;','',SIM),
]
for name,f,a,b,(proj,flt) in B:
    s=open(f).read()
    if s.count(a)!=1: print('BAD',s.count(a),name,flush=True); continue
    open(f,'w').write(s.replace(a,b))
    cmd=['dotnet','test',proj]+(['--filter','|'.join('FullyQualifiedName~'+x for x in flt.split('|'))] if flt else [])
    try: o=subprocess.run(cmd,capture_output=True,text=True,timeout=400).stdout
    except subprocess.TimeoutExpired: o='  Failed TIMEOUT ['
    open(f,'w').write(s)
    fails=[x for x in sorted(set(re.findall(r'^  Failed (?:\S+\.)?(\w+)',o,re.M))) if x not in('His_moves_last_as_long_as_the_rules_say','Joins_in_the_middle')]
    print(name,'->','COMPILE '+re.search(r'error CS.*',o).group(0)[:120] if 'error CS' in o else (', '.join(fails[:5])+f' ({len(fails)})' if fails else 'SURVIVES'),flush=True)
P
python3 /tmp/br.py
