cat > /tmp/b.py <<'PX'
import subprocess,re,sys
C='Game/Packages/com.relay.core/Runtime/Sim/'
S='FullyQualifiedName~MiraTests|FullyQualifiedName~SmithAlive|FullyQualifiedName~WorldStateTests|FullyQualifiedName~RampartTests'; V='FullyQualifiedName~Mystic'
O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; W='Server/Relay.Server/TeamView.cs'; B='FullyQualifiedName~MiraBotTests'
M=[('dead-are-healed',C+'Combat/Heals.cs',' || !hero.IsAlive','','Sim',S),
('over-full-health',C+'Combat/Heals.cs','Math.Min(heal.Amount, hero.MaxHp - hero.Hp)','heal.Amount','Sim',S),
('no-heal-from-smith-strike',C+'Combat/CombatStage.cs','if (guard.Heal > 0) tick','if (guard.Heal > 0 && hit.Wave == WaveKind.None) tick','Sim',S),
('heal-for-minion-block',C+'Combat/CombatStage.cs','            if (!isRewarded) return true;','            if (!isRewarded && guard.Heal == 0) return true;','Sim',S),
('hidden-wall-moves-beacon',C+'Casting/Beacons.cs','!ramparts.IsSeenAt(hero.Team, at)','!ramparts.StopsShot(at, at, out _)','Sim',S),
('late-press-becomes-new-beacon',C+'Casting/CastingStage.cs','if (isKept && ability.Beacon.HasValue && state','if (tick == null && ability.Beacon.HasValue && state','Sim',S),
('jump-is-no-cast',C+'Casting/Beacons.cs','            CastingStage.AddEvent(world, tick, SimEventKind.CastStarted, hero, world.TakeCastId(), slot);\n','','Sim',S),
('copy-forgets-beacon',C+'World/WorldState.cs','            clone.Beacons = (Beacon[])Beacons.Clone();\n','','Sim',S),
('checksum-forgets-field',C+'World/WorldState.cs','            foreach (var field in Resonances) field.WriteTo(hasher);\n','','Sim',S),
('jump-into-people',C+'Casting/Beacons.cs','beside: true, out Vec2 place)','beside: false, out Vec2 place)','Sim',S),
('beacon-told-to-all',W,'beacon.Team == Team || SeesPlace(world, beacon.Place, false)','beacon.Place == beacon.Place','Server',V),
('beacon-seen-in-brush',W,'SeesPlace(world, beacon.Place, false)','SeesPlace(world, beacon.Place, true)','Server',V),
('field-hides-in-brush',W,'Any(p => SeesPlace(world, p, true))','Any(p => SeesPlace(world, p, false))','Server',V),
('friends-beacon-is-mine',O,'.Beacons.Where(b => b.IsMine)','.Beacons.Where(b => b.EndTick > 0)','Client',V),
('drawn-on-the-way',O,'if (!Ranges.InRange(_before, Me.Position, TickData.TeleportMm)) _before = Me.Position;','','Client',V),
('bots-stay-in-field',C+'Bots/Whole/BotPlayer.cs','BotMystic.LeaveField(scene) is BotWish outward','(own.IsWindingUp ? BotMystic.LeaveField(scene) : null) is BotWish outward','Tools',B),
('bots-never-mend',C+'Bots/Whole/BotPlayer.cs','BotMystic.Mend(scene) is BotWish mended','(own.IsWindingUp ? BotMystic.Mend(scene) : null) is BotWish mended','Tools',B)]
lo,hi=map(int,sys.argv[1:3])
for n,f,a,b,p,flt in M[lo:hi]:
    s=open(f).read()
    if s.count(a)!=1: print('SKIP',n,s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b))
    o=subprocess.run(['dotnet','test',f'Tests/Relay.{p}.Tests','-p:Optimize=true','--nologo','--filter',flt],capture_output=True,text=True).stdout
    fails=sorted(set(x.split('.')[-1] for x in re.findall(r'^\s*Failed\s+([\w.]+)',o,re.M))); err=re.findall(r'error CS\d+[^\n]{0,90}',o)[:1]
    print('CAUGHT' if fails else ('BUILD '+err[0] if err else 'SURVIVED'),n,fails[:4],flush=True)
    open(f,'w').write(s)
PX
python3 /tmp/b.py 9 17
