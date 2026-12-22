export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/mut72.py <<'P'
import subprocess,re,shutil
D='Game/Packages/com.relay.client/Runtime/Client/'
O,S,N=D+'OwnHero.cs',D+'ShownUnits.cs',D+'NoOutcomes.cs'
M=[('none',O,'',''),
('server id used as is',S,'_minions.TryGetValue(shownId, out int id) ? id : Gone','_minions.ContainsKey(shownId) ? shownId : Gone'),
('minions keep first place',S,'minion.Place = seen.Position;',''),
('camp going home can be hit',S,'seen.Mode == CampMode.Returning ? _returning[i] : _here[i]','_here[i]'),
('gates never open',S,'_world.DropGates(_fallen);',''),
('fallen gate still stands',S,'structure.State = Fallen(structure.Kind);',''),
('old ways kept',O,'if (_units.Load(snapshot.Match)) Array.Clear(_ways, 0, _ways.Length);','_units.Load(snapshot.Match);'),
('gone minion stays',S,'minion.State = Dead(minion.Kind);\n                _minions.Remove(name);','continue;'),
('dead minion is a target',S,'seen.Hp == 0 || _minions.ContainsKey','_minions.ContainsKey'),
('lost target forgotten',O,'hero.LostTargetId = ShownUnits.Gone;',''),
('lost: stays where it is',O,'hero.TargetSeenAt = _targetSeenAt ?? hero.Position;','hero.TargetSeenAt = hero.Position;'),
('null goal not seen as lost',O,' || own.Order == OrderKind.Move && own.MoveGoal == null)',')'),
('windup on the lost one cancelled',O,'windup.TargetId == EntityIds.None ? hero.LostTargetId : IdOf(windup.TargetId)','IdOf(windup.TargetId)'),
('small id told outside',O,'NameOf(w.TargetId), start','w.TargetId, start'),
('lost id not cleared',O,'            hero.LostTargetId = EntityIds.None;\n',''),
('hits are real',N,'public void ResolveHits(WorldState world, TickData tick) { }','public void ResolveHits(WorldState world, TickData tick) { foreach (var h in tick.Hits) { int i = world.IndexOfMinion(h.TargetId); if (i >= 0) world.Minions[i].State = default; } }'),
('walk limit 110',O,'FastestWalkPercent = 130','FastestWalkPercent = 110'),
('walk limit 140',O,'FastestWalkPercent = 130','FastestWalkPercent = 140'),
('order place forgotten',O,'if (_newest != null) order.TargetPlace = PlaceOf(_newest, order.TargetId);',''),
('units not loaded',O,'_units.Load(snapshot.Match)','_units.Load(null)')]
for name,f,a,b in M:
    src=open(f).read()
    if a and src.count(a)!=1: print('BAD',name,src.count(a)); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Relay.Client.Tests --nologo --filter "FullyQualifiedName~Prediction&FullyQualifiedName!~No_stutter"',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    fails=sorted(set(re.findall(r'Relay\.Client\.Tests\.\w+\.(\w+)[^\n]*\[FAIL\]',r)))
    err=re.findall(r'error CS\d+[^\n]*',r)[:1]
    print(name,'->',fails or err or ('SURVIVED' if p.returncode==0 else 'exit %d %s'%(p.returncode,r[-300:])),flush=True)
    open(f,'w').write(src)
P
python3 -I /tmp/mut72.py
git rev-parse -q --verify HEAD >/dev/null
