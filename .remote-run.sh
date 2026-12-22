python3 - <<'PY'
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/';R=S+'Loop/Stages/Recall/RecallStage.cs';T='Server/Relay.Server/TeamView.cs';C='Game/Packages/com.relay.client/Runtime/Client/'
breaks=[
 ('shield',R,' || done.Kind == SimEventKind.ShieldDamaged',''),
 ('stun',R,'!hero.IsAlive || hero.Has(StatusKind.Stun) ||','!hero.IsAlive ||'),
 ('root',R,'hero.Has(StatusKind.Root) || IsHurt','IsHurt'),
 ('again',R,'            if (hero.RecallStartTick.HasValue) return;\n',''),
 ('cast',R,'if (hero.RecallStartTick.HasValue && HasCast(tick, hero)) Stop(world, tick, hero);',';'),
 ('replaced',R,'if (!IsReplaced(tick.Commands, i)) ',''),
 ('held start',R,'if (hero.Has(StatusKind.Stun) || hero.Has(StatusKind.Root))','if (false)'),
 ('busy start',R,'if (hero.Cast.HasValue || HasCast(tick, hero))','if (false)'),
 ('busy instant',R,'if (hero.Cast.HasValue || HasCast(tick, hero))','if (hero.Cast.HasValue)'),
 ('149',R,'5 * Simulation.TicksPerSecond','5 * Simulation.TicksPerSecond - 1'),
 ('walks on',R,'            hero.MoveGoal = null;\n',''),
 ('buffered',R,'            hero.BufferedCast = null;\n',''),
 ('lost target',R,'            hero.LostTargetId = EntityIds.None;\n',''),
 ('facing',R,'                hero.Facing = Crossroads.StartFacingOf(hero.Seat);\n',''),
 ('hash',S+'World/HeroState.cs','            hasher.Add(RecallStartTick.HasValue);\n            if (RecallStartTick.HasValue) hasher.Add(RecallStartTick.Value);\n',''),
 ('duel',S+'Intake/CommandIntake.cs','tick.Field == null ? RejectReason.UnknownVerb : (RejectReason?)null','null'),
 ('start to all',T,'case MatchEventKind.RecallStarted: return Sees(e.UnitId);','case MatchEventKind.RecallStarted: return true;'),
 ('end to all',T,'return e.Amount == 1 ? _seenBefore.Contains(e.UnitId) || IsOwnHero(e.UnitId) : Sees(e.UnitId);','return true;'),
 ('end by sight after',T,'return e.Amount == 1 ? _seenBefore.Contains(e.UnitId) || IsOwnHero(e.UnitId) : Sees(e.UnitId);','return Sees(e.UnitId);'),
 ('end at fountain',T,'e.Amount == 1 ? _seenBefore.Contains(e.UnitId) || IsOwnHero(e.UnitId)','e.Amount == 1 ? _seenBefore.Contains(e.UnitId) || Sees(e.UnitId)'),
 ('client keeps',C+'OwnHero.cs','            hero.RecallStartTick = null;\n',''),
 ('client snaps',C+'OwnHero.cs','if (!wasRunning || isBackToLife || isHome)','if (!wasRunning || isBackToLife)'),
 ('client arrives',C+'NoOutcomes.cs','void IRecallStage.Arrive(WorldState world, TickData tick) { }','void IRecallStage.Arrive(WorldState world, TickData tick) => _recall.Arrive(world, tick);'),
]
def run(p,f):
    r=subprocess.run(f'timeout 300 dotnet test Tests/Relay.{p}.Tests --nologo -v q -p:TreatWarningsAsErrors=false --filter "{f}"',shell=True,capture_output=True,text=True); r=r.stdout+r.stderr
    return sorted(set(re.findall(r'Tests\.(?:\w+\.)*(\w+\.\w+)(?:\(.*\))? \[FAIL\]',r))) or ([] if 'Passed!' in r else ['BUILD/HANG '+r[-300:]])
for n,f,a,b in breaks:
    s=open(f).read(); assert s.count(a)==1,(n,s.count(a))
    open(f,'w').write(s.replace(a,b))
    out=run('Sim','FullyQualifiedName~Recall|FullyQualifiedName~WorldStateTests')+run('Server','FullyQualifiedName~Recall|FullyQualifiedName~Hacker')+run('Client','FullyQualifiedName~Recall')
    print(n,'->',out or 'SURVIVED',flush=True)
    open(f,'w').write(s)
PY
