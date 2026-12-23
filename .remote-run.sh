export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/br.py <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/'
R=C+'Casting/Ramparts.cs'; T=C+'Navigation/RampartTerrain.cs'; W=C+'World/WorldState.cs'; A=C+'World/Rampart.cs'; S=C+'World/TeamSight.cs'; M=C+'Movement/MovementStage.cs'
B_=C+'Casting/Blocks.cs'; CB=C+'Combat/CombatStage.cs'; G=C+'Casting/CastingStage.cs'; L=C+'Loop/Stages/Lanes/LaneMarch.cs'; P=C+'Projectiles/ProjectileStage.cs'; SM=C+'Loop/Stages/Smith/SmithStage.cs'
V='Server/Relay.Server/TeamView.cs'; O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; Q='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; K=C+'Casting/KeptCasts.cs'
SIM=('Tests/Relay.Sim.Tests','Rampart|BraumTests|Smith|WorldState|KeptCast|CastingTests|LaneMarch|Visibility'); CL=('Tests/Relay.Client.Tests','rampart'); SV=('Tests/Relay.Server.Tests','Visibility'); PR=('Tests/Relay.Protocol.Tests','')
X=[
('reach not limited',R,'Math.Clamp(aim.Length, NearestMm, wall.RangeMm)','Math.Max(aim.Length, NearestMm)',SIM),
('middle in the forest',R,'far = Math.Max(far - BackMm, NearestMm)','break',SIM),
('gate forgotten',R,'if (world.Structures[i].IsAlive && Covers','if (false && Covers',SIM),
('ruins count too',R,'if (world.Structures[i].IsAlive && Covers','if (Covers',SIM),
('fountain forgotten',R,'Covers(field.Fountain(Team.Red), FountainRules.RadiusMm)','false',SIM),
('pit forgotten',R,'|| Covers(SmithState.Place, NearestMm)','',SIM),
('off the map',R,'if (!Crossroads.Contains(rampart.Place)) return false;','',SIM),
('hurts friends',R,'|| !target.IsHostileTo(hero.Team)','',SIM),
('hurts from the edge of the wall',R,'rampart.LengthMm / 2, rampart.LengthMm / 2), 0)','rampart.LengthMm / 2, rampart.LengthMm / 2), Math.Clamp(seen.Y, -250, 250))',SIM),
('can be blocked',R,', canBeBlocked: false','',SIM),
('dash goes on through it',R,'hero.Cast = cast.WithoutDash();','{ }',SIM),
('minions stay inside',R,'world.Minions[i].Place = place;','',SIM),
('camps stay inside',R,'world.Camps[i].Place = place;','',SIM),
('onto someone',R,'if (!terrain.TryAside(hero.Position, hero.Position, hero.Def.RadiusMm, out Vec2 place, IsTaken) && !IsMoved','if (!IsMoved',SIM),
('new units inside',G,'            Ramparts.MakeRoom(world, tick); // for a minion or a camp that has just come to the map\n','',SIM),
('up a tick early',A,'RiseTick < tick','RiseTick <= tick',SIM),
('stands a tick longer',W,'rampart.EndTick <= Tick + 1','rampart.EndTick <= Tick',SIM),
('outlives him',W,' || owner?.IsAlive == false','',SIM),
('stun leaves the seam',W,'|| owner?.Cast?.CastId == rampart.CastId','|| true',SIM),
('not in the checksum',W,'foreach (var rampart in Ramparts) rampart.WriteTo(hasher);','',SIM),
('clone without',W,'clone.Ramparts = (Rampart[])Ramparts.Clone();','',SIM),
('ends by team',A,'isTurned = Aim.X < 0 || Aim.X == 0 && Aim.Y > 0 != Place.X > 0','isTurned = Team == Team.Red',SIM),
('sight through it',S,'if (rampart.IsUp(world.Tick) && rampart.Touches(viewer.Position, place, out _)) return false;','',SIM),
('the seam blocks sight',S,'rampart.IsUp(world.Tick) && ','',SIM),
('everybody knows of it',T,'(team == Team.Blue ? _blueSees : _redSees)[index] || ','true || ',SIM),
('only who sees it knows',T,' || _up[index].Overlaps(from, from, FeelsMm)','',SIM),
('shots go through',T,'if (!StopsAtRampart(from, to, out ImpactTime touched)) return stops;','return stops; ImpactTime touched = default;',SIM),
('no spare room at corners',T,'SpareMm = 20','SpareMm = -60',SIM),
('first way and not the shortest',T,'long length = lengths[at] + (places[next] - places[at]).Length;','long length = lengths[at] + 1;',SIM),
('tie to the near side',T,'isFarSide != isAway ? isFarSide','isFarSide != isAway ? !isFarSide',SIM),
('patience runs out',M,'RestartPatience(hero, world.Tick); // it will fall soon','',SIM),
('searches around it',M,'ITerrain ground = ramparts?.Ground ?? terrain;','ITerrain ground = terrain;',SIM),
('waves run into it',L,'around.Count > 0)','around.Count > 99)',SIM),
('waves leave the road',L,'p => LaneGround.Allows(field, road, p)','null',SIM),
('gate shoots through',P,'tick.Terrain is RampartTerrain ramparts && ramparts.StopsAtRampart(from, to, out wall)','false',SIM),
('second hit blocked too',CB,'(open.HasBlocked && guard.LaterTakenBp > 0) || ','',SIM),
('later hits in full',B_,'? guard.LaterTakenBp','? DamageFormula.FullBp',SIM),
('unblockable in full before the first',B_,'(open.HasBlocked || !hit.CanBeBlocked)','open.HasBlocked',SIM),
('half also from behind',B_,'            && IsInFront(open, guard, hit)\n','',SIM),
('Smith only from the front',B_,'hit.Wave == WaveKind.Strike || ','',SIM),
('F behind the shield',SM,'(!hero.Cast.HasValue || hero.IsBlocking)','!hero.Cast.HasValue',SIM),
('new stun forgiven',K,'stunnedUntil > keptThrough || ','',SIM),
('server tells all',V,'Where(r => TeamSight.Sees(world, _sight, Team, r))','Where(r => true)',SV),
('server tells nothing',V,'ramparts: ramparts);\n','ramparts: null);\n',SV),
('client without ramparts',O,'_world.SetRamparts(','_ = (',CL),
('wire: no check',Q+'SnapshotMessage.cs','var refusal = rampart.Check(Tick);','var refusal = MessageRefusal.None;',PR),
('wire: too many',Q+'SnapshotMessage.cs','if (count > MaxRamparts) return MessageRefusal.BadCount;','',PR),
('wire: lost in a delta',Q+'SnapshotMessage.cs','Own ?? baseline.Own!, match, Ramparts);','Own ?? baseline.Own!, match);',PR),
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
