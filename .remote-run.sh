cat > /tmp/mut059.py <<'XEOF'
import os,subprocess,shutil,concurrent.futures as cf,re,sys
V='Server/Relay.Server/TeamView.cs';H='Server/Relay.Server/MatchHost.cs';N='Server/Relay.Server/UnitNames.cs';B='Server/Relay.Server/Baselines.cs';K='Server/Relay.Server/MatchBooks.cs'
P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'
M=[('idof',V,'return Sees(id) ? id : EntityIds.None;','return id;'),
('names',N,'name = EntityIds.FirstMinion + _idOf.Count;','name = id; while (_idOf.Count < id - EntityIds.FirstMinion) _idOf.Add(0);'),
('nameless',V,'CastName(e.CastId, !seesSource)','CastName(e.CastId, false)'),
('eventnumber',V,'++_lastEventNumber, CastName','_lastEventNumber = e.Number + 1, CastName'),
('goldall',V,'e.UnitId == seat + EntityIds.FirstHero && e.OtherId','IsOwnHero(e.UnitId) && e.OtherId'),
('passivegold',V,' && e.OtherId != EntityIds.None;',';'),
('campsight',V,'case MatchEventKind.RankReached: return Sees(e.UnitId);','case MatchEventKind.RankReached: return true;'),
('timers',V,'c.State.TimerFor(Team)','c.State.TimerFor(Team == Team.Blue ? Team.Red : Team.Blue)'),
('away',V,'if (unit.Kind == UnitKind.Camp && !world.Camps[unit.Id - EntityIds.FirstCamp].State.IsHere) return false;',''),
('attackname',V,'new UnitAttack(Name(attack.TargetId)','new UnitAttack(_names.NameOf(attack.TargetId)'),
('corpse',V,'if (death.Team != Team && !SeesPlace(world, death.Place, false)) continue;',''),
('annshared',V,'++_lastAnnouncement[seat]','++_lastAnnouncement[Team == Team.Blue ? 0 : 3]'),
('annglobal',V,'++_lastAnnouncement[seat]','e.Number'),
('healed',V,' && (IsOwnHero(e.UnitId) || Sees(e.OtherId))',''),
('removed',V,'case MatchEventKind.Removed: return false;','case MatchEventKind.Removed: return Sees(e.UnitId);'),
('spawnminion',V,'!EntityIds.IsMinion(e.UnitId) && Sees(e.UnitId)','Sees(e.UnitId)'),
('spawnhidden',V,'!EntityIds.IsMinion(e.UnitId) && Sees(e.UnitId)','!EntityIds.IsMinion(e.UnitId)'),
('otherraw',V,'? e.OtherId : Name(e.OtherId);','? e.OtherId : e.OtherId;'),
('ordername',V,'Name(own.OrderTargetId)','own.OrderTargetId'),
('laneunit',V,'if (IsLaneUnit(e.SourceId) && (IsLaneUnit(e.TargetId) || e.TargetId == EntityIds.None)) return null;',''),
('fallen',V,'if (LaneNumbers.IsMinion(death.Kind)) _fallenViewers.Add(new Viewer(death.Place, Vision.MinionRadiusMm));','if (false) {}'),
('nearest',V,'.ThenBy(u => (u.Position - place).LengthSquared)','.ThenByDescending(u => (u.Position - place).LengthSquared)'),
('maxunits',V,'_units.Count <= MatchSnapshot.MaxUnits && ',''),
('deltafit',B,'if (MessageCodec.Fits(delta)) return delta;','return delta;'),
('makeall',H,'if (Map?.Map.Field != null) Map.Map.MakeAll();',''),
('herolost',H,'!_hasUnits && HasLost(Team.Blue)','HasLost(Team.Blue)'),
('reason',H,'before == MatchStatus.Overtime ? FinishReason.RingCaptured','before == MatchStatus.Playing ? FinishReason.RingCaptured'),
('goldseat',K,'GoldOf(seat);','GoldOf(seat / 3 * 3);'),
('returns',K,'!h.IsAlive && ','h.Team == Team.Blue && !h.IsAlive && '),
('gone',P+'MatchChange.cs','before++) gone.Add(old.Units[before].Id);\n            return','before++) { }\n            return'),
('maxhp',P+'SnapshotMessage.cs','hero.Hp, hero.MaxHp, windup','hero.Hp, hero.Def.MaxHp, windup'),
('land',P+'UnitSnapshot.cs','LandTick - tick <= MaxTicksAhead','LandTick - tick <= 6000'),
('restbits',P+'MatchChange.cs','if (!bits.IsRestEmpty) reader.Fail();',''),
('emptyseat',H,'''                    if (!(_views[(int)hero.Team].Tell(announcement, hero.Seat) is AnnouncementMessage told)) continue;
                    if (!(_seats[hero.Seat] is Connection to)) continue;''','''                    if (!(_seats[hero.Seat] is Connection to)) continue;
                    if (!(_views[(int)hero.Team].Tell(announcement, hero.Seat) is AnnouncementMessage told)) continue;'''),
]
M+=[('fits0',V,'MessageCodec.Fits(all) ? all','true ? all'),
('revealraw',V,'Vision.IsRevealed(unit.BrushRevealEndTick, world.Tick - 1)','unit.BrushRevealEndTick > 0'),
('returnhp',V,'if (!isTold) return null;','if (!isTold && !IsLaneUnit(e.TargetId)) return null;'),
('statuskind',V,': seesTarget;',': seesTarget || seesSource;'),
('structures',V,'if (unit.Team == Team || unit.IsStructure) return true;','if (unit.Team == Team) return true;')]
M+=[('oldlook','Game/Packages/com.relay.core/Runtime/Sim/Camps/CampState.cs','return sight.SeesHome && known.Kind','return sight.SeesHome && !IsHere && known.Kind')]
root=os.getcwd()
def run(m):
    n,f,a,b=m; d=f'/tmp/T-059-review/m/{n}'
    shutil.copytree(root,d,ignore=shutil.ignore_patterns('.git','bin','obj'))
    s=open(f'{d}/{f}').read()
    if s.count(a)<1: return f'{n}: NOT APPLIED'
    open(f'{d}/{f}','w').write(s.replace(a,b,1))
    out=''; T=subprocess.TimeoutExpired
    for t,flt in (('Relay.Sim.Tests','FullyQualifiedName~Camp'),('Relay.Server.Tests','FullyQualifiedName!~Review'),('Relay.Server.Tests','FullyQualifiedName~ReviewProbe')):
        try: r=subprocess.run(['dotnet','test',f'Tests/{t}','--filter',flt],cwd=d,capture_output=True,text=True,env={**os.environ,'SEEDS':'150'},timeout=700)
        except T: out+='\n   '+t+' '+flt[-12:]+': HANGS'; continue
        o=r.stdout
        if ' error CS' in o: return f'{n}: DOES NOT BUILD '+re.search(r'error CS.*',o)[0][:200]
        out+=f'\n   {t} {flt[-12:]}: '+(', '.join(sorted(set(x.split('(')[0].split('.')[-1] for x in re.findall(r'^  Failed (\S+)',o,re.M)))) or 'ALL PASS '+str(r.returncode))
    shutil.rmtree(d); return n+out
part=int(sys.argv[1]);of=int(sys.argv[2])
with cf.ThreadPoolExecutor(3) as e:
    for r in e.map(run,[m for m in M if m[0] in os.environ['PICK'].split(',')]): print(r,flush=True)
XEOF
mkdir -p /tmp/T-059-review/m; PICK=idof,away,returns,laneunit,emptyseat,fallen,statuskind,oldlook python3 /tmp/mut059.py 0 1
