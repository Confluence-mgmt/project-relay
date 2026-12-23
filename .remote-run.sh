export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/br.py <<'P'
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/Casting/'; C=S+'CastingStage.cs'; K=S+'KeptCasts.cs'; O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; W='Game/Assets/Relay/Runtime/Duel/WaitingSkill.cs'
SIM=('Tests/Relay.Sim.Tests','Casting|JinwooTests|WalkingCastTests|BraumTests|KiteTests'); CL=('Tests/Relay.Client.Tests','PredictionTests|NewCastRulesTests'); U=('Tests/Unity/Relay.Game.CloudTests','')
B=[
('windup not cancelled by a cast without guard',C,'if (hero.Windup is AttackWindup windup)','if (ability.Guard.HasValue && hero.Windup is AttackWindup windup)',SIM),
('cancelled blow costs its time',C,'                hero.Windup = null;\n','                hero.Windup = null; hero.AttackReadyTick = world.Tick + 20;\n',SIM),
('no event for the cancelled blow',C,'tick.AddEvent(world, SimEventKind.AttackCancelled, windup.CastId, hero.EntityId, windup.TargetId);','',SIM),
('refused press eats what waits',C,'if (tick.CastRefusals.Count > refusals) hero.BufferedCast = waited;','',SIM),
('stop keeps what waits',C,'if (!(AbilitySlots.Of(command.Verb) is AbilitySlot slot)) continue;','if (!(AbilitySlots.Of(command.Verb) is AbilitySlot slot)) { hero.BufferedCast = waited; continue; }',SIM),
('older press wins',C,'hero.BufferedCast = isKept ? order : new','hero.BufferedCast = isKept ? order : hero.Cast.HasValue && false ? order : new',SIM),
('two casts on a tick',C,'if (hasCast || world.Tick <','if (world.Tick <',SIM),
('second on the tick refused',C,'            // One cast on a tick.','            if (hasCast && !isKept) return Refuse(tick, hero, order, CastRefusalReason.Busy);\n            // One cast on a tick.',SIM),
('root forgotten',C,'order.Slot == AbilitySlot.E ? Math.Max(stunnedUntil, EndOf(hero, StatusKind.Root)) : stunnedUntil','stunnedUntil',SIM),
('waits only four ticks of the own cast',K,'if (heldUntil <= now && now < free','if (now < free',SIM),
('waits for any stun',K,'if (disabledUntil > Math.Max(now + CastingStage.BufferTicks, heldUntil)) return CastRefusalReason.Disabled;','',SIM),
('stun in the own cast not forgiven',K,'Math.Max(now + CastingStage.BufferTicks, heldUntil)','now + CastingStage.BufferTicks',SIM),
('waits without a charge',K,'return HasCharge(Math.Max(now, free), state) ? (CastRefusalReason?)null : CastRefusalReason.NotReady;','return null;',SIM),
('charge one tick late',K,'state.NextChargeTick <= free','state.NextChargeTick <= free + 1',SIM),
('charge one tick early',K,'state.NextChargeTick <= free','state.NextChargeTick < free',SIM),
('new stun forgiven',K,'stunnedUntil > keptThrough || ','',SIM),
('new root ends it always',K,'disabledUntil > Math.Max(keptThrough, heldUntil)','disabledUntil > keptThrough',SIM),
('new root ends it never',K,' || disabledUntil > Math.Max(keptThrough, heldUntil)','',SIM),
('kept without charge check',K,'return HasCharge(FreeAt(heldUntil, disabledUntil, state), state) ? (CastRefusalReason?)null : CastRefusalReason.NotReady;','return null;',SIM),
('held block holds him',K,'ability.Guard?.IsHeld == true || ','',SIM),
('brace after a block holds him',K,' || (dashStopped && Braces.LetsGo(ability))','',SIM),
('next cast tick ignored',K,'Math.Max(Math.Max(heldUntil, disabledUntil), state.NextCastTick)','Math.Max(heldUntil, disabledUntil)',SIM),
('client: refused press eats what waits',O,'if (HasStarted(kept, slot, snapshot) || Waits(kept, snapshot)) _kept = kept;','_kept = kept;',CL),
('client: never a newer one',O,'if (HasStarted(kept, slot, snapshot) || Waits(kept, snapshot)) _kept = kept;','_kept ??= kept;',CL),
('client: started one not noticed',O,'if (HasStarted(kept, slot, snapshot) || Waits(kept, snapshot)) _kept = kept;','if (Waits(kept, snapshot)) _kept = kept;',CL),
('client: forgets what waits',O,'            kept.Through ??= disabled;','            return false;',CL),
('client: asks anew each time',O,'            kept.Through ??= disabled;','',CL),
('client: started counts as waiting',O,' || HasStarted(kept, slot, snapshot)) return false;',') return false;',CL),
('client: stop keeps it',O,'            {\n                _kept = null;\n                return;\n            }','            {\n                return;\n            }',CL),
('client: second of two on one tick',O,', kept.ReadTo + 1) >= snapshot.Tick',', 0) >= snapshot.Tick',CL),
('client: waits when over',O,'return Math.Max(KeptCasts.FreeAt(held, disabled, state), kept.ReadTo + 1) >= snapshot.Tick;','return true;',CL),
('sign: refused press takes it',W,'                return;\n            }\n            Slot = pressed;','                Slot = null; return;\n            }\n            Slot = pressed;',U),
('sign: refusals not counted',W,'if (Slot.HasValue) refusalsToCome++;','',U),
('sign: charge from the old rule',W,'KeptCasts.WhyNot(tick, held, disabled, state) == null','tick >= held - CastingStage.BufferTicks',U),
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
