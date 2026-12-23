python3 - <<"X"
import subprocess
R='Game/Packages/com.relay.core/Runtime/Sim/';B=R+'Combat/CombatStage.cs';O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'
M=[('BASE',B,'when each part','When each part','S'),
('hunt ends when dead',B,"else if (hero.Order != OrderKind.Move)","else if (hero.Order != OrderKind.Move || !target.IsAlive)",'S'),
('sight through brush in a hunt',B,"if (exists && TeamSight.Sees(world, tick.Sight, hero.Team, target))","if (exists && (TeamSight.Sees(world, tick.Sight, hero.Team, target) || hero.LostTargetId == target.Id && Ranges.InRange(hero.Position, target.Place, 6_000)))",'S'),
('windup cut by death',B,"windup.TargetId != (hasTarget ? target.Id : hero.LostTargetId)","(windup.TargetId != (hasTarget ? target.Id : hero.LostTargetId) || world.FindHero(windup.TargetId) is HeroState q && !q.IsAlive)",'S'),
('client forgets',O,"hero.BrushRevealEndTick = int.MaxValue;","",'C')]
for n,f,a,b,k in M:
    s=open(f).read()
    if n!='BASE' and s.count(a)!=1: print('MUT',n,'NOT APPLIED',s.count(a)); continue
    open(f,'w').write(s.replace(a,b))
    p,t=('Relay.Server.Tests','HackerProbe') if k=='S' else ('Relay.Client.Tests','Attacks_a_shown')
    o=subprocess.run(['dotnet','test','Tests/'+p,'--filter','FullyQualifiedName~'+t,'--logger','console;verbosity=detailed'],capture_output=True,text=True).stdout
    print('MUT',n,[l.strip()[:200] for l in o.splitlines() if l.strip().startswith('Failed ') or 'error CS' in l or 'hidden heroes,' in l][:4],flush=True); open(f,'w').write(s)
X
