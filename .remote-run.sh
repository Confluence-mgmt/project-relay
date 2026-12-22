export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/b.py <<'PYEND'
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/'
E=S+'Loop/Stages/Economy/EconomyStage.cs';R=S+'Match/BountyRules.cs';M=S+'Loop/Stages/Economy/EconomyState.cs'
B=[
('takedown 1/4',R,'TakedownUnits = UnitsPerGold / 3','TakedownUnits = UnitsPerGold / 4'),
('takedown negative 1/3',R,'TakedownUnitsNegative = UnitsPerGold / 5','TakedownUnitsNegative = UnitsPerGold / 3'),
('farm 1/21',R,'FarmUnits = UnitsPerGold / 20','FarmUnits = UnitsPerGold / 21'),
('farm negative 1/10',R,'FarmUnitsNegative = UnitsPerGold / 7','FarmUnitsNegative = UnitsPerGold / 10'),
('death 1/4',R,'UnitsPerGold * 2 / 7','UnitsPerGold / 4'),
('zero counts as negative',R,'ownBounty < 0 ? gold * TakedownUnitsNegative','ownBounty <= 0 ? gold * TakedownUnitsNegative'),
('zero farm as negative',R,'(ownBounty < 0 ? FarmUnitsNegative','(ownBounty <= 0 ? FarmUnitsNegative'),
('own shutdown gold counts',R,'(gold - shutdownGold) * TakedownUnits','gold * TakedownUnits'),
('no buffer in death',R,'bounty - BufferUnits - MostShutdownUnits','bounty - MostShutdownUnits'),
('death at 40 resets',R,'bounty > BufferUnits','bounty >= BufferUnits'),
('no floor at -100',R,': Math.Max(LowestUnits, bounty - goldGiven * DeathUnits)',': bounty - goldGiven * DeathUnits'),
('cut from 3:01',R,'SuppressionStartTick = 3 * 60 * Simulation.TicksPerSecond','SuppressionStartTick = 3 * 60 * Simulation.TicksPerSecond + 1'),
('8% strict',R,'lead < 8L','lead <= 8L'),('6% strict',R,'lead < 6L','lead <= 6L'),('4% strict',R,'lead < 4L','lead <= 4L'),('2% strict',R,'lead < 2L','lead <= 2L'),
('assist cap 40',R,'MostAssistGold = 60','MostAssistGold = 40'),
('assist full',R,'killGold / 2)','killGold)'),
('4.9 s',R,'5 * Simulation.TicksPerSecond','5 * Simulation.TicksPerSecond - 1'),
('shown rounds down',R,'+ step / 2)',')'),
('shown each minute',R,'30 * Simulation.TicksPerSecond','60 * Simulation.TicksPerSecond'),
('shown not on death',E,'isShown |= death.Kind == UnitKind.Hero','isShown |= false'),
('shown on any death',E,'isShown |= death.Kind == UnitKind.Hero','isShown = true'),
('shown without cut',E,'ShownGold(bounty.Units, ShutdownPercentOf(world, hero.Team, gold))','ShownGold(bounty.Units, 100)'),
('cut uses live gold',E,'ShutdownPercentOf(world, victim.Team, goldBefore)','ShutdownPercentOf(world, victim.Team, world.EconomyMemory.CopyGold())'),
('cut for the wrong team',E,'if (hero.Team == victims) own','if (hero.Team != victims) own'),
('live bounty for the rate',E,'GainFromTakedown(bountiesBefore[seat].Units','GainFromTakedown(world.EconomyMemory.BountyOf(seat).Units'),
('live bounty for the farm rate',E,'GainFromFarm(bountiesBefore[seat].Units','GainFromFarm(world.EconomyMemory.BountyOf(seat).Units'),
('only the victim fights',E,'                NoteFight(world, source.Seat);\n',''),
('only the attacker fights',E,'                NoteFight(world, target.Seat);\n',''),
('gains at once',E,'if (world.Tick >= bounty.OutOfCombatTick)','if (true)'),
('waiting lost at death',E,'left.Units = BountyRules.AfterDeath(bounty, given);','left.Units = BountyRules.AfterDeath(bounty, given); left.WaitingUnits = 0;'),
('assists not in the loss',E,'                    given += share.Gold;\n',''),
('loss without a killer',E,'            if (taker != EntityIds.None)\n','            if (taker == EntityIds.None) memory.SetBounty(victim.Seat, default);\n            if (taker != EntityIds.None)\n'),
('pieces count',E,'foreach (var share in GoldRules.Split(GoldRules.GatePiece, near)) Pay(world','foreach (var share in GoldRules.Split(GoldRules.GatePiece, near)) PayForFarmX(world'),
('fall counts',E,'Pay(world, tick, hero.EntityId, GoldRules.GateFall, death.VictimId);','PayForFarm(world, tick, hero.EntityId, GoldRules.GateFall, death.VictimId, world.EconomyMemory.CopyBounties());'),
('shown not in checksum',R,'            hasher.Add(ShownGold);\n',''),
('waiting not in checksum',R,'            hasher.Add(WaitingUnits);\n',''),
('clone shares bounties',M,'            clone._bounties = (HeroBounty[])_bounties.Clone();\n',''),
]
for name,p,a,b in B:
    s=open(p,encoding='utf-8').read()
    if s.count(a)!=1: print('XX BAD PATCH',name,s.count(a)); continue
    b=b.replace('PayForFarmX(world, tick','PayForFarmX(world, tick')
    t=s.replace(a,b)
    if 'PayForFarmX' in t:
        t=t.replace('PayForFarmX(world, tick, share.HeroId, share.Gold, gate.Id)','PayForFarm(world, tick, share.HeroId, share.Gold, gate.Id, world.EconomyMemory.CopyBounties())')
    open(p,'w',encoding='utf-8').write(t)
    o=subprocess.run('dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~.Match."',shell=True,capture_output=True,text=True).stdout
    f=sorted(set(re.findall(r'Failed Relay\.Sim\.Tests\.Match\.(\S+)',o)))
    print('XX',name,'->',', '.join(f) if f else ('COMPILE '+(re.findall(r'error.*',o) or ['?'])[0] if 'error' in o else 'SURVIVED'),flush=True)
    open(p,'w',encoding='utf-8').write(s)
PYEND
python3 /tmp/b.py
