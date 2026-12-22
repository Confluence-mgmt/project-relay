import subprocess,re,sys
C='Game/Packages/com.relay.client/Runtime/Client/'
O,S=C+'OwnHero.cs',C+'ShownUnits.cs'
M=[
('no units',O,'            _units.Load(snapshot.Match);\n',''),
('lost id dropped',O,'                hero.LostTargetId = ShownUnits.Gone;\n',''),
('walks in the windup',O,'seen.Windup.HasValue ? (Vec2?)null : hero.TargetSeenAt','hero.TargetSeenAt'),
('last seen unknown',O,'_targetSeenAt ?? hero.Position','hero.Position'),
('last seen not renewed',O,'_targetSeenAt = PlaceOf(snapshot, _targetId) ?? _targetSeenAt;',';'),
('order place not kept',O,'order.TargetPlace = PlaceOf(_newest, order.TargetId)','order.TargetPlace = null'),
('move without goal ignored',O,' || own.Order == OrderKind.Move && own.MoveGoal == null',''),
('order uses raw id',O,'Math.Max(IdOf(order.TargetId), EntityIds.None)','order.TargetId'),
('order target raw',O,'hero.OrderTargetId = IdOf(own.OrderTargetId)','hero.OrderTargetId = own.OrderTargetId'),
('windup target raw',O,'hero.LostTargetId : IdOf(windup.TargetId)','hero.LostTargetId : windup.TargetId'),
('windup name raw',O,'new OwnWindup(NameOf(w.TargetId)','new OwnWindup((w.TargetId)'),
('110%',O,'FastestWalkPercent = 130','FastestWalkPercent = 110'),
('124%',O,'FastestWalkPercent = 130','FastestWalkPercent = 124'),
('133%',O,'FastestWalkPercent = 130','FastestWalkPercent = 133'),
('gates never fall',S,'            LoadStructures(match);\n',''),
('returning is here',S,'seen.Mode == CampMode.Returning ? _returning[i] : _here[i]','_here[i]'),
('camp place',S,'                camp.Place = seen.Position;\n',''),
('camp stays when away',S,'                camp.State = _away[i];\n',''),
('camp corpse stays',S,' || seen.Hp == 0) continue;\n                camp',') continue;\n                camp'),
('minion corpse stays',S,'is UnitSnapshot seen && seen.Hp > 0)','is UnitSnapshot seen)'),
('minion corpse spawns',S,' || seen.Hp == 0 || _minions',' || _minions'),
('minions never move',S,'                    minion.Place = seen.Position;\n',''),
('unseen minion stays',S,'                minion.State = Dead(minion.Kind);\n',''),
('name of the gone kept',S,'                _minions.Remove(name);\n',''),
('team swapped',S,'seen.Team!.Value, SmithLane','1 - seen.Team!.Value, SmithLane'),
('away camp named',S,'.State.IsHere ? shownId : Gone','.State.IsHere ? shownId : shownId'),
]
M=[('CONTROL no change',O,'using System;\n','using System;\n')]+M[int(sys.argv[1])::2]
for n,f,a,b in M:
    s=open(f).read()
    if s.count(a)!=1: print('MUT',n,'NOT APPLIED',s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b))
    p=subprocess.run(['dotnet','test','Tests/Relay.Client.Tests','--filter','FullyQualifiedName~PredictionTests'],capture_output=True,text=True)
    r=p.stdout+p.stderr
    open(f,'w').write(s)
    names=sorted(set(re.findall(r'^\s*Failed Relay\.Client\.Tests\.\w+\.(.+?) \[',r,re.M)))
    err=re.findall(r'error CS[^\n]{0,160}',r)[:1]
    tot=re.findall(r'(?:Passed!|Failed!)[^\n]*Total:\s*\d+',r)
    print('MUT',n,'exit',p.returncode,'BUILD' if err else 'KILLED' if names else 'SURVIVED',len(names),names[:5],err,tot,flush=True)
    if n.startswith('CONTROL') and not tot: print(r[-1500:],flush=True)
