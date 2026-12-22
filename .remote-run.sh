P=Sim
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
which dotnet || export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
for p in ${P:-Sim Client Server Protocol Content Tools Architecture}; do echo "== $p"; dotnet test Tests/Relay.$p.Tests 2>&1 | grep -vE "^\s+at (System|Xunit|Interop)|Determining|restored|\.dll$" | tail -150; done
cat > /tmp/b.py <<'PYEND'
import subprocess,re,os
S='Game/Packages/com.relay.core/Runtime/Sim/'
E=S+'Loop/Stages/Economy/EconomyStage.cs';G=S+'Match/GoldRules.cs';R=S+'Match/RankRules.cs';D=S+'Match/RespawnRules.cs';M=S+'Loop/Stages/Lanes/LaneMarch.cs';L=S+'Lanes/LaneNumbers.cs'
B=[
('price uses gold as it is paid',E,'PriceOf(world, victim, goldBefore)','PriceOf(world, victim, world.EconomyMemory.CopyGold())'),
('passive before deaths',E,'            PayForDeaths(world, tick);\n','            Pay(world, tick, 4, GoldRules.Passive(world.Tick)); PayForDeaths(world, tick);\n'),
('min to max of leads',G,'Math.Min(own, team)','Math.Max(own, team)'),
('own lead only',G,'Math.Min(own, team)','own'),
('team behind lowers a leader',G,'Math.Max(0, Math.Min(own, team))','Math.Min(own, team)'),
('team lead caps losers too',G,': own;',': Math.Min(own, team);'),
('min price 0',G,'MinPrice = 60','MinPrice = 0'),
('max price 400',G,'MaxPrice = 300','MaxPrice = 400'),
('average rounded up',G,'killerTeamGold / HeroesPerTeam','(killerTeamGold + 2) / HeroesPerTeam'),
('division rounds down',G,'lead / GoldPerPriceStep','(lead >> 2)'),
('teams swapped in price',E,'return GoldRules.PriceOf(gold[victim.Seat], own, other)','return GoldRules.PriceOf(gold[victim.Seat], victim.Team == Team.Blue ? own : other + gold[victim.Seat], other)'),
('one piece a tick',E,'i < pieces','i < 1'),
('no pieces when it falls',E,'gate.Kind != UnitKind.Gate)','gate.Kind != UnitKind.Gate || !gate.IsAlive)'),
('dead share pieces',E,'if (hero.IsAlive && hero.Team != gate.Team','if (hero.Team != gate.Team'),
('dead unpaid at fall',E,'if (hero.Team != death.Team) Pay','if (hero.IsAlive && hero.Team != death.Team) Pay'),
('owners paid',E,'if (hero.Team != death.Team) Pay','Pay'),
('piece reach +1',G,'GatePieceMm = 12_000','GatePieceMm = 12_001'),
('piece reach -1',G,'GatePieceMm = 12_000','GatePieceMm = 11_999'),
('mark not inclusive',G,'hpBefore > maxHp / 4 * quarter && hpAfter <=','hpBefore >= maxHp / 4 * quarter && hpAfter <'),
('fourth mark',G,'quarter < 4','quarter <= 4'),
('missed for own team',E,'!hero.IsAlive || hero.Team == death.Team','!hero.IsAlive || hero.Team != death.Team'),
('missed for the dead',E,'!hero.IsAlive || hero.Team == death.Team','hero.Team == death.Team'),
('missed reach +1',G,'MissedLastHitMm = 10_000','MissedLastHitMm = 10_001'),
('missed reach -1',G,'MissedLastHitMm = 10_000','MissedLastHitMm = 9_999'),
('tie to highest seat',E,'|| nearest != null && distance == least','|| false'),
('first in reach not nearest',E,'                least = distance;\n','                break;\n'),
('missed pays in full',G,'LastHit(killed) / 2 : 0','LastHit(killed) : 0'),
('missed also with a hero',E,'            foreach (var death in tick.Deaths)\n            {\n','            foreach (var death in tick.Deaths)\n            {\n                if (death.Team != null && EntityIds.IsHero(death.KillerId)) PayForMissedLastHit(world, tick, death);\n'),
('wait max 24',D,'MaxSeconds = 25','MaxSeconds = 24'),
('wait every 46',D,'= 45 *','= 46 *'),
('rank 5 dearer',R,'2_250','2_251'),
('rank hp',R,'HpPerRank = 40','HpPerRank = 39'),
('rank damage',R,'DamageBpPerRank = 300','DamageBpPerRank = 200'),
('gate 3000',L,'new LaneNumbers(2_400,','new LaneNumbers(3_000,'),
('no flip of the side',M,'                    path.Side = path.Side < 0 ? 1 : -1;\n                }','                }'),
('both plugged still turns',M,' && !IsPlugged(structure, me.Place, behind, -hand)',''),
('chaser ignores the plug',M,'if (IsPlugged(structure, me.Place, goal, hand) && !IsPlugged(structure, me.Place, goal, -hand)) hand = -hand;',''),
('side not remembered',M,'                        TurnSide(ref me);\n',''),
]
for name,p,a,b in B:
    s=open(p,encoding='utf-8').read()
    if s.count(a)!=1: print('XX BAD PATCH',name,s.count(a)); continue
    open(p,'w',encoding='utf-8').write(s.replace(a,b))
    o=subprocess.run('dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~.Match.|FullyQualifiedName~.Lanes."',shell=True,capture_output=True,text=True).stdout
    f=sorted(set(re.findall(r'Failed Relay\.Sim\.Tests\.(\S+)',o)))
    print('XX',name,'->',', '.join(f) if f else ('COMPILE '+(re.findall(r'error.*',o) or ['?'])[0] if 'error' in o else 'SURVIVED'),flush=True)
    open(p,'w',encoding='utf-8').write(s)
PYEND
python3 /tmp/b.py
