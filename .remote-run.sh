cat > /tmp/b.py <<'E'
import subprocess
P='Game/Packages/com.relay.core/Runtime/Sim/'; Q='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'
S='Tests/Relay.Sim.Tests'; F='Sable|AreaAndShield|GroundAnswer|WorldStateTests'
A=P+'World/GroundArea.cs'; G=P+'Casting/GroundAreas.cs'; W=P+'World/WorldState.cs'; K=P+'Heroes/Sable/SableKit.cs'
CL=('Tests/Relay.Client.Tests','PredictionTests'); SV=('Tests/Relay.Server.Tests','VisibilityTests'); PR=('Tests/Relay.Protocol.Tests','MessageTests'); SI=(S,F)
M=[
('strip behind her',A,'return along >= 0 && along','return along',SI),
('strip end open',A,'along <= (long)Def.LengthMm','along < (long)Def.LengthMm',SI),
('strip side open',A,'aside <= (long)','aside < (long)',SI),
('strip twice as wide',A,'aside <= (long)Def.RadiusMm','aside <= 2L * Def.RadiusMm',SI),
('ends a tick early',A,'StartTick + Def.LastTick + 1;','StartTick + Def.LastTick;',SI),
('works before release',A,'IsReleased && Def.WorksOn','Def.WorksOn',SI),
('range not limited',G,'Math.Min(aim.Length, def.RangeMm)','aim.Length',SI),
('off the map',G,'while (far > 0 && !Crossroads','while (false && !Crossroads',SI),
('damage not the snapshot',G,'hero.AttackerBp);\n            }','DamageFormula.FullBp);\n            }',SI),
('hurts gates',G,'target.IsStructure || ','',SI),
('hurts friends',G,'!target.IsHostileTo(area.Team) || ','',SI),
('a guard stops it',G,'canBeBlocked: false','canBeBlocked: true',SI),
('source is the area',G,'world.FindHero(area.OwnerId)?.Position ?? area.Place','area.Place',SI),
('status forgotten',G,'status: area.Def.Status,','',SI),
('camp share forgotten',G,', campBp: area.Def.CampBp','',SI),
('slows the immune',G,'world.Tick < hero.ImmuneEndTick || ','',SI),
('slows friends',G,'hero.Team == area.Team || ','',SI),
('told every tick',G,'if (isNew) tick','tick',SI),
('stays after her death',W,'if (area.EndTick <= Tick + 1 || owner?.IsAlive == false) return false;','if (area.EndTick <= Tick + 1) return false;',SI),
('stays after a stun in the windup',W,'return area.IsReleased || area.CastId == 0 || owner?.Cast?.CastId == area.CastId;','return true;',SI),
('never over',W,'if (area.EndTick <= Tick + 1 || ','if (',SI),
('not in the checksum',W,'foreach (var area in GroundAreas) area.WriteTo(hasher);','',SI),
('clone shares',W,'clone.GroundAreas = (GroundArea[])GroundAreas.Clone();','',SI),
('no shield',P+'Combat/CombatStage.cs','if (guard.Shield is ShieldDef shield)','if (false && guard.Shield is ShieldDef shield)',SI),
('shield without power',P+'Combat/CombatStage.cs','target.AmountOf(shield.AmountId, shield.Amount)','shield.Amount',SI),
('kit: Q lands on 16',K,'firstTick: 17','firstTick: 16',SI),
('kit: glyph 89',K,'count: 90','count: 89',SI),
('kit: slow 3 ticks',K,'amountBp: 3_000, ticks: 2','amountBp: 3_000, ticks: 3',SI),
('kit: stun 17',K,'ticks: 18','ticks: 17',SI),
('kit: R radius',K,'radiusMm: 4_000','radiusMm: 3_999',SI),
('kit: E range',K,'rangeMm: 7_000','rangeMm: 6_999',SI),
('kit: R range',K,'rangeMm: 9_000','rangeMm: 8_999',SI),
('kit: window 7',K,'windowTicks: 6','windowTicks: 7',SI),
('kit: shield 61',K,'ticks: 60','ticks: 61',SI),
('replay file: shield',P+'Replay/ReplayFile.cs','writer.Signed(shield.Ticks);','writer.Signed(shield.Ticks + 1);',SI),
('replay file: area',P+'Replay/ReplayFile.cs','writer.Signed(area.EveryTicks);','writer.Signed(area.Count);',SI),
('who stands in it is not told',P+'World/TeamSight.cs','hero.IsAlive && area.Contains(hero.Position)) return true;','false) return true;',SV),
('own team is not told',P+'World/TeamSight.cs','if (area.Team == team) return true;','',SV),
('everyone is told','Server/Relay.Server/TeamView.cs','.Where(a => TeamSight.Sees(world, _sight, Team, a))','',SV),
('wire: count not checked',Q+'SnapshotMessage.cs','if (Areas.Count > MaxAreas) return MessageRefusal.BadCount;','',PR),
('wire: delta loses them',Q+'SnapshotMessage.cs','match, Ramparts, Smith, Areas);','match, Ramparts, Smith, Array.Empty<AreaSnapshot>());',PR),
('client: no field',G,'if (area.Def.Damage == 0 && area.Def.WorksOn(world.Tick - area.StartTick)) Hold(world, tick, area);',';',CL),
('client: never lets go',G,'                    Release(world, hero, cast.CastId);\n            foreach',';\n            foreach',CL),
('client: not loaded',C+'OwnHero.cs','_world.SetGroundAreas(snapshot.Areas.Select(a => a.ToArea()).ToArray());','',CL),
('bots stay in it',P+'Bots/Whole/BotPlayer.cs','if (BotAreas.Leave(scene) is BotWish leave) return leave;','',SI),
('bots see through the fog',P+'Bots/Whole/TeamView.cs','Array.FindAll(world.GroundAreas, a => TeamSight.Sees(world, sight, team, a))','world.GroundAreas',SI),
('bots never draw',P+'Bots/Whole/BotKit.cs','if (ability.Area is AreaDef area && BotAreas.At(','if (false && ability.Area is AreaDef area && BotAreas.At(',SI),
('bots are told who',P+'Bots/Whole/TeamView.cs','new GroundArea(a.Team, EntityIds.None,','new GroundArea(a.Team, a.OwnerId,',SI),
]
for name,f,a,b,(proj,flt) in M:
    s=open(f).read()
    if s.count(a)<1: print('NOT FOUND',name,flush=True); continue
    open(f,'w').write(s.replace(a,b,1))
    r=subprocess.run(['dotnet','test',proj,'--filter','|'.join('FullyQualifiedName~'+x for x in flt.split('|'))],capture_output=True,text=True)
    out=r.stdout+r.stderr
    fails=[l.strip().split(' [')[0].split('.')[-1] for l in out.split('\n') if l.strip().startswith('Failed ')]
    if 'error CS' in out: print('NO BUILD',name,[l for l in out.split('\n') if 'error CS' in l][0][:200],flush=True)
    else: print('SURVIVED' if not fails else 'caught',name,fails[:4],flush=True)
    open(f,'w').write(s)
E
python3 /tmp/b.py
