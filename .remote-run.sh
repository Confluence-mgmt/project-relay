export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/br.py <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/'
R=C+'Casting/Ramparts.cs'; T=C+'Navigation/RampartTerrain.cs'; W=C+'World/WorldState.cs'; A=C+'World/Rampart.cs'; S=C+'World/TeamSight.cs'; M=C+'Movement/MovementStage.cs'
B_=C+'Casting/Blocks.cs'; CB=C+'Combat/CombatStage.cs'; G=C+'Casting/CastingStage.cs'; L=C+'Loop/Stages/Lanes/LaneMarch.cs'; P=C+'Projectiles/ProjectileStage.cs'; SM=C+'Loop/Stages/Smith/SmithStage.cs'
V='Server/Relay.Server/TeamView.cs'; O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; Q='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; K=C+'Casting/KeptCasts.cs'
SIM=('Tests/Relay.Sim.Tests','Rampart|BraumTests|Smith|WorldState|KeptCast|CastingTests|LaneMarch|Visibility'); CL=('Tests/Relay.Client.Tests','rampart'); SV=('Tests/Relay.Server.Tests','Visibility'); PR=('Tests/Relay.Protocol.Tests','')
X=[
('all barred stretches',T,'while (resume + 1 < way.Count && IsBarred(known, way[resume], way[resume + 1], bodyRadiusMm)) resume++;','for (int i = 1; i < way.Count; i++) if (IsBarred(known, way[i - 1], way[i], bodyRadiusMm)) resume = i;',SIM),
('only the first stretch',T,'while (resume + 1 < way.Count && IsBarred(known, way[resume], way[resume + 1], bodyRadiusMm)) resume++;','',SIM),
('no fallback',T,'for (; resume > 0; resume--)\n                if (WayTo(known, from, way, resume, bodyRadiusMm, allows) is List<Vec2> found) return found;\n            return WayTo(known, from, way, 0,','return WayTo(known, from, way, resume,',SIM),
('turns are no places',T,'for (int i = 0; i < turn; i++) places.Add(way[i]);','',SIM),
('hidden wall counts',R,'ramparts.IsSeenAt(hero.Team, at)','ramparts.StopsShot(at, at, out _)',SIM),
('no wall counts',R,' || ramparts.IsSeenAt(hero.Team, at)','',SIM),
('thrown past friends',R,' && Ranges.InRange(hero.Position, place, AcrossMm)','',SIM),
('always the nearest side',R,'if (!isFree && !IsMoved','if (!IsMoved',SIM),
('walls hide no walls',S,': System.Array.FindAll(world.Ramparts, r => r.CastId != rampart.CastId || r.Place != rampart.Place)',': System.Array.Empty<Rampart>()',SIM),
('a wall hides itself',S,'r => r.CastId != rampart.CastId || r.Place != rampart.Place','r => true',SIM),
('the dead miss the wall',V,' || _fallenViewers.Exists(v => TeamSight.CanSee(world, _sight, v, rampart))','',SV),
('the dead see through it',V,'if (TeamSight.CanSee(world, _sight, viewer, place, isRevealed)) return true;','if (_sight.CanSee(viewer, place, isRevealed)) return true;',SV),
('second hit blocked too',CB,'(open.HasBlocked && guard.LaterTakenBp > 0) || ','',('Tests/Relay.Sim.Tests','One_long_block')),
]
for name,f,a,b,(proj,flt) in X:
    s=open(f).read()
    if s.count(a)!=1: print('BAD',s.count(a),name,flush=True); continue
    open(f,'w').write(s.replace(a,b))
    cmd=['dotnet','test',proj]+(['--filter','|'.join('FullyQualifiedName~'+x for x in flt.split('|'))] if flt else [])
    try: o=subprocess.run(cmd,capture_output=True,text=True,timeout=400).stdout
    except subprocess.TimeoutExpired: o='  Failed TIMEOUT ['
    open(f,'w').write(s)
    fails=sorted(set(re.findall(r'^  Failed (?:\S+\.)?(\w+)',o,re.M)))
    print(name,'->','COMPILE '+re.search(r'error CS.*',o).group(0)[:120] if 'error CS' in o else (', '.join(fails[:5])+f' ({len(fails)})' if fails else 'SURVIVES'),flush=True)
P
python3 /tmp/br.py
