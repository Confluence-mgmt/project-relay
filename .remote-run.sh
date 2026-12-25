cat > /tmp/b.py <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/'; S='FullyQualifiedName~MiraTests'; V='FullyQualifiedName~Mystic'
O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; W='Server/Relay.Server/TeamView.cs'; X='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/SnapshotMessage.cs'
M=[('no-heal-from-smith',C+'Combat/CombatStage.cs','if (guard.Heal > 0) tick','if (guard.Heal > 0 && hit.Wave == WaveKind.None) tick','Sim',S),
('hidden-wall',C+'Casting/Beacons.cs','!ramparts.IsSeenAt(hero.Team, at)','!ramparts.StopsShot(at, at, out _)','Sim',S),
('jump-is-no-cast',C+'Casting/Beacons.cs','            CastingStage.AddEvent(world, tick, SimEventKind.CastStarted, hero, world.TakeCastId(), slot);\n','','Sim',S),
('server-not-coming',C+'Casting/Beacons.cs','hero.Cast?.Slot == slot)','hero.Cast?.Slot == slot && tick0)'.replace(' && tick0',' && world.Tick < 0'),'Sim',S),
('coming-with-any-cast',C+'Casting/Beacons.cs','hero.Cast?.Slot == slot)','true)','Sim',S),
('late-press-new-beacon',C+'Casting/CastingStage.cs','if (isKept && ability.Beacon.HasValue && state.Charges == 0','if (isKept && ability.Beacon.HasValue && state.Charges > 5','Sim',S),
('client-not-coming',X,'Mystic.Mine(Tick, Own.Cast?.Slot == slot)','Mystic.Mine(Tick)','Client',V),
('client-one-window',O,'&& start == started && sequence','&& start == -started - 5 && sequence','Client',V),
('friends-beacon',O,'.Beacons.Where(b => b.IsMine)','.Beacons.Where(b => b.EndTick > 0)','Client',V),
('beacon-in-brush',W,'SeesPlace(world, beacon.Place, false)','SeesPlace(world, beacon.Place, true)','Server',V),
('field-in-brush',W,'Any(p => SeesPlace(world, p, true))','Any(p => SeesPlace(world, p, false))','Server',V)]
for n,f,a,b,p,flt in M:
    s=open(f).read()
    if s.count(a)!=1: print('SKIP',n,s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b))
    o=subprocess.run(['dotnet','test',f'Tests/Relay.{p}.Tests','-p:Optimize=true','--nologo','--filter',flt],capture_output=True,text=True).stdout
    fails=sorted(set(x.split('.')[-1] for x in re.findall(r'^\s*Failed\s+([\w.]+)',o,re.M))); err=re.findall(r'error [A-Z]+\d+[^\n]{0,90}',o)[:1]
    print('CAUGHT' if fails else ('BUILD '+err[0] if err else 'SURVIVED'),n,fails[:5],flush=True)
    open(f,'w').write(s)
P
python3 /tmp/b.py
