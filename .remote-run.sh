cat > /tmp/mm.py <<'P'
import subprocess,sys
R='Game/Packages/com.relay.core/Runtime/Sim/'
M=[
('leak','Server/Relay.Server/TeamView.cs','new UnitAttack(Name(tell.HeroId)','new UnitAttack(tell.HeroId'),
('break resets held',R+'Camps/CampState.cs','            next.Tell = null;\n            next.UpTick','            next.Tell = null; next.HeldTicks = 0;\n            next.UpTick'),
('turns while kneeling',R+'Loop/Stages/Camps/CampStage.cs','turn.Next.Mode == CampMode.Fighting && !IsSlamming','(turn.Next.Mode == CampMode.Fighting || turn.Next.Mode == CampMode.Kneeling) && !IsSlamming'),
('fang frozen in tell',R+'Loop/Stages/Camps/CampStage.cs','camp.Kind == CampKind.Shell && camp.Tell','camp.Kind != CampKind.Ember && camp.Tell'),
('camp hit keeps recall',R+'Loop/Stages/Recall/RecallStage.cs','if (done.TargetId == heroId &&','if (done.TargetId == heroId && !EntityIds.IsCamp(done.SourceId) &&'),
('throw where the branch was',R+'Combat/CombatStage.cs','                camp.State = camp.State.Break(world.Tick);','                if (camp.State.Tell.HasValue) throw new InvalidOperationException("branch reached");\n                camp.State = camp.State.Break(world.Tick);'),
('none','','',''),
]
for n,p,a,b in M:
    if p:
        s=open(p).read(); assert s.count(a)==1,(n,s.count(a)); open(p,'w').write(s.replace(a,b))
    for t in (('Server',) if n=='leak' else ('Sim',)):
        o=subprocess.run(['dotnet','test',f'Tests/Relay.{t}.Tests','--filter','FullyQualifiedName~Camp|FullyQualifiedName~UnitVisib|FullyQualifiedName~HeroRoute|FullyQualifiedName~Recall|FullyQualifiedName~Random_play'],capture_output=True,text=True).stdout
        print('==',n,t,sorted({l.split('Tests.',1)[1] for l in o.split('\n') if '[FAIL]' in l and 'Tests.' in l}),[l.strip()[:75] for l in o.split('\n') if 'Passed!' in l or 'Failed!' in l or 'error CS' in l][:2],flush=True)
    if p: open(p,'w').write(s)
P
python3 /tmp/mm.py
