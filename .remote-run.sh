export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
python3 - <<"P"
import subprocess,re
R='Game/Packages/com.relay.core/Runtime/Sim/'
E=R+'Loop/Stages/Economy/EconomyStage.cs';G=R+'Match/GoldRules.cs';M=R+'Loop/Stages/Lanes/LaneMarch.cs';K=R+'Match/RankRules.cs';W=R+'Match/RespawnRules.cs';L=R+'Lanes/LaneNumbers.cs'
muts=[
('price uses gold now',E,'PriceOf(world, victim, goldBefore), victim','PriceOf(world, victim, world.EconomyMemory.CopyGold()), victim'),
('swap teams in price',E,'GoldRules.PriceOf(gold[victim.Seat], own, other)','GoldRules.PriceOf(gold[victim.Seat], own, own)'),
('passive before deaths',E,'            PayForDeaths(world, tick);\n            PayForPieces(world, tick);\n','            if (GoldRules.Passive(world.Tick) > 0) foreach (var h in world.Heroes) if (h.Team == Team.Blue) world.EconomyMemory.AddGold(h.Seat, 4);\n            PayForDeaths(world, tick);\n            PayForPieces(world, tick);\n'),
('pieces: only last hit',E,'lost += done.Amount;','lost = done.Amount;'),
('pieces: hero hits only',E,'done.TargetId == gate.Id) lost','done.TargetId == gate.Id && EntityIds.IsHero(done.SourceId)) lost'),
('pieces: one only',E,'i < pieces; i++','i < 1; i++'),
('pieces: skipped when gate falls',E,'if (gate.Kind != UnitKind.Gate) continue;','if (gate.Kind != UnitKind.Gate || !gate.IsAlive) continue;'),
('pieces: dead share',E,'if (hero.IsAlive && hero.Team != gate.Team','if (hero.Team != gate.Team'),
('pieces: own team',E,'hero.Team != gate.Team && Ranges','Ranges'),
('half: own hero',E,'if (!hero.IsAlive || hero.Team == death.Team) continue;','if (!hero.IsAlive) continue;'),
('half: dead',E,'if (!hero.IsAlive || hero.Team == death.Team) continue;','if (hero.Team == death.Team) continue;'),
('half: tie highest seat',E,'nearest != null && distance == least','false'),
('half: strict 10m',E,'if (distance > least ||','if (distance >= least ||'),
('half also on hero kill',E,'else if (EntityIds.IsHero(death.KillerId)) PayForLastHit(world, tick, death);','else if (EntityIds.IsHero(death.KillerId)) { PayForLastHit(world, tick, death); PayForMissedLastHit(world, tick, death); }'),
('gate fall only alive',E,'if (hero.Team != death.Team) Pay(','if (hero.IsAlive && hero.Team != death.Team) Pay('),
('gate fall only hero kill',E,'else if (death.Kind == UnitKind.Gate) PayForGate','else if (death.Kind == UnitKind.Gate && EntityIds.IsHero(death.KillerId)) PayForGate'),
('forget contacts',E,'memory.ForgetContacts(victim.Seat);',''),
('CopyGold aliases',R+'Loop/Stages/Economy/EconomyState.cs','(int[])_gold.Clone();\n\n        internal void SetR','_gold;\n\n        internal void SetR'),
('min(own,team)->own',G,'Math.Min(own, team)','own'),
('min->max',G,'Math.Min(own, team)','Math.Max(own, team)'),
('no max 0',G,'Math.Max(0, Math.Min(own, team))','Math.Min(own, team)'),
('own uses own team avg',G,'gold - killerTeamGold / HeroesPerTeam','gold - teamGold / HeroesPerTeam'),
('floor div shift',G,'lead / GoldPerPriceStep','(lead >> 2)'),
('min 61',G,'MinPrice = 60','MinPrice = 61'),('max 301',G,'MaxPrice = 300','MaxPrice = 301'),
('mark strict',G,'hpAfter <= maxHp','hpAfter < maxHp'),('mark twice',G,'hpBefore > maxHp / 4','hpBefore >= maxHp / 4'),
('12m',G,'12_000','12_001'),('10m',G,'10_000','10_001'),
('ranks 3',K,'1_050','1_051'),('hp 41',K,'HpPerRank = 40','HpPerRank = 41'),('bp 301',K,'= 300;','= 301;'),
('wait 44',W,'45 * Sim','44 * Sim'),('wait max 26',W,'= 25;','= 26;'),
('gate 2401',L,'new LaneNumbers(2_400','new LaneNumbers(2_401'),
('march: no flip',M,'                    path.Side = path.Side < 0 ? 1 : -1;\n',''),
('march: always north',M,'                    path.Side = path.Side < 0 ? 1 : -1;\n','                    path.Side = 1;\n'),
('march: flip breaks mirror',M,'                    path.Side = path.Side < 0 ? 1 : -1;\n','                    if (me.Team == Team.Blue) path.Side = path.Side < 0 ? 1 : -1;\n'),
]
for n,f,a,b in muts:
    s=open(f,encoding='utf-8-sig').read(); raw=open(f,'rb').read()
    if s.count(a)<1: print('NOT FOUND',n);continue
    open(f,'w').write(s.replace(a,b,1))
    p=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','-c','Release','--filter','FullyQualifiedName!~ReviewOracle&(FullyQualifiedName~Tests.Match|FullyQualifiedName~Tests.Lanes|FullyQualifiedName~Tests.Combat|FullyQualifiedName~Tests.Ending)'],capture_output=True,text=True)
    o=p.stdout; fails=sorted(set(re.findall(r'\[FAIL\]|Failed ([\w.]+)',o))-{''})
    print(('BUILD ' if 'error CS' in o else 'caught' if p.returncode else 'SURVIVED'),n,'|',', '.join(x.split('.')[-1] for x in fails)[:160],flush=True)
    open(f,'wb').write(raw)
P
