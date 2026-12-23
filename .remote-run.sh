python3 - 0 <<"X"
import subprocess,sys
R='Game/Packages/com.relay.core/Runtime/Sim/'
S=R+'Camps/CampState.cs';C=R+'Combat/CombatStage.cs';G=R+'Loop/Stages/Camps/CampStage.cs';T='Server/Relay.Server/TeamView.cs';U='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/UnitSnapshot.cs'
M=[
('BASE break resets held',S,'Its patience stands still.','Its patience stands  still.'),
('kneel forget memory',S,"                Forget(tick);\n                if (tick < UpTick) return null;","                if (tick < UpTick) return null;"),
('held not reset outside',S,"                HeldTicks = 0;\n                Patience--;","                Patience--;"),
('patience refills at 59',S,"if (HeldTicks == CampNumbers.CalmDownTicks) Patience","if (HeldTicks >= CampNumbers.CalmDownTicks - 1) Patience"),
('break resets held',S,"            next.Tell = null;\n            next.UpTick","            next.Tell = null; next.HeldTicks = 0;\n            next.UpTick"),
('break resets patience',S,"            next.Tell = null;\n            next.UpTick","            next.Tell = null; next.Patience = 30;\n            next.UpTick"),
('break ready no max',S,"Math.Max(ReadyTick, next.UpTick.Value + CampNumbers.RecoverTicks)","next.UpTick.Value + CampNumbers.RecoverTicks"),
('second block extends kneel',S,"if (Mode != CampMode.Fighting) return this;","if (Mode != CampMode.Fighting && Mode != CampMode.Kneeling) return this;"),
('own id tie',S,"int right = hero.Id == TargetId ? 2 : IsIntruder(hero.Id) ? 1 : 0;","int right = IsIntruder(hero.Id) ? 1 : 0;"),
('uptick not hashed',S,"            WriteTo(hasher, UpTick);\n",""),
('break inside loop first only',C,"                camp.State = camp.State.Break(world.Tick);","                camp.State = camp.State.Break(world.Tick); if (e >= 0) { return; }"),
('ring about camp place for hits',C,"HurtsCamp(world, world.Camps[index].State, hit)) return;","!(world.FindHero(hit.SourceId) is HeroState hh && Ranges.InRange(world.Camps[index].Place, hh.Position, CampNumbers.LeashMm))) return;"),
('dead shooter does nothing',C,"is HeroState hero && camp.IsInRing(hero.Position);","is HeroState hero && hero.IsAlive && camp.IsInRing(hero.Position);"),
('archer walks to place not ring',C,"IsInRing(hero.Position)) inRange = false;","IsInRing(target.Place)) inRange = false;"),
('no cancel event on break',C,"if (wasTelling && !camp.State.Tell.HasValue) tick","if (wasTelling && camp.State.Tell.HasValue) tick"),
('faces while kneeling',G,"turn.Next.Mode == CampMode.Fighting && !IsSlamming","turn.Next.IsHere && !IsSlamming"),
('fang does not face in tell',G,"camp.Kind == CampKind.Shell && camp.Tell.HasValue","camp.Tell.HasValue"),
('tell names unseen hero',T,"new UnitAttack(Name(tell.HeroId), tell.LandTick)","new UnitAttack(tell.HeroId, tell.LandTick)"),
('double only for fighter team',C,"* target.State.TakenBp / DamageFormula.FullBp))","* (world.FindHero(hit.SourceId)!.Team == Team.Blue ? target.State.TakenBp : 10_000) / DamageFormula.FullBp))"),
]
part=int(sys.argv[1]);
for n,(name,f,a,b) in enumerate(M):
    if name not in ('BASE break resets held','faces while kneeling','tell names unseen hero','break resets held','no cancel event on break','fang does not face in tell'): continue
    s=open(f).read()
    if s.count(a)!=1: print('MUT',name,'NOT APPLIED',s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b))
    fails=[]; 
    for proj,flt in [('Relay.Sim.Tests','FullyQualifiedName!~ReviewDrive&(FullyQualifiedName~Camps|FullyQualifiedName~Heroes|FullyQualifiedName~Combat|FullyQualifiedName~Determinism)'),('Relay.Server.Tests','FullyQualifiedName~UnitVisib'),('Relay.Client.Tests','FullyQualifiedName~UnitPrediction')]:
        r=subprocess.run(['dotnet','test','Tests/'+proj,'--filter',flt],capture_output=True,text=True)
        o=r.stdout
        print(proj,[l for l in o.splitlines() if 'Passed!' in l or 'Failed!' in l or 'error' in l][:2]); fails+=[l.strip()[:110] for l in o.splitlines() if l.strip().startswith('Failed ') or 'error CS' in l][:3]
        if fails: break
    print('MUT',name,'CAUGHT' if fails else 'SURVIVED',fails[:2],flush=True)
    open(f,'w').write(s)
X
