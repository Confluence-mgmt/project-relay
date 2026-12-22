export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
python3 - <<"P"
import subprocess,re
R='Game/Packages/com.relay.core/Runtime/Sim/'
E=R+'Loop/Stages/Economy/EconomyStage.cs';S=R+'Loop/Stages/Economy/EconomyState.cs';B=R+'Match/BountyRules.cs'
muts=[
('taker rate from now',E,'BountyRules.GainFromTakedown(bountiesBefore[seat].Units, gold','BountyRules.GainFromTakedown(world.EconomyMemory.BountyOf(seat).Units, gold'),
('victim bounty from now',E,'int bounty = bountiesBefore[victim.Seat].Units','int bounty = memory.BountyOf(victim.Seat).Units + memory.BountyOf(victim.Seat).WaitingUnits'),
('cut with gold now',E,'ShutdownPercentOf(world, victim.Team, goldBefore)','ShutdownPercentOf(world, victim.Team, memory.CopyGold())'),
('cut of other team',E,'ShutdownPercentOf(world, victim.Team, goldBefore)','ShutdownPercentOf(world, 1 - victim.Team, goldBefore)'),
('given without assists',E,'                    given += share.Gold;\n',''),
('assist shutdown wrong',E,'PayForTakedown(share.HeroId, share.Gold, 0)','PayForTakedown(share.HeroId, share.Gold, share.Gold)'),
('fight only source',E,'                NoteFight(world, target.Seat);\n',''),
('fight only target',E,'                NoteFight(world, source.Seat);\n',''),
('fight only damage',E,'                NoteFight(world, source.Seat);\n','                if (!isDamage) continue;\n                NoteFight(world, source.Seat);\n'),
('death clears waiting',E,'left.Units = BountyRules.AfterDeath(bounty, given);','left.Units = BountyRules.AfterDeath(bounty, given); left.WaitingUnits = 0;'),
('death by nobody changes',E,'            memory.ForgetContacts(victim.Seat);','            if (taker == EntityIds.None) { var q = memory.BountyOf(victim.Seat); q.Units = BountyRules.AfterDeath(q.Units, 120); memory.SetBounty(victim.Seat, q); }\n            memory.ForgetContacts(victim.Seat);'),
('out of combat strict',E,'world.Tick >= bounty.OutOfCombatTick','world.Tick > bounty.OutOfCombatTick'),
('shown at any death',E,'isShown |= death.Kind == UnitKind.Hero','isShown = true'),
('shown before passive',E,'if (isShown) bounty.ShownGold','if (isShown && hero.IsAlive) bounty.ShownGold'),
('shown for the other team',E,'BountyRules.ShownGold(bounty.Units, ShutdownPercentOf(world, hero.Team, gold))','BountyRules.ShownGold(bounty.Units, ShutdownPercentOf(world, 1 - hero.Team, gold))'),
('half pay no bounty',E,'if (nearest != null) PayForFarm(world, tick, nearest.EntityId, gold, death.VictimId, bountiesBefore);','if (nearest != null) Pay(world, tick, nearest.EntityId, gold, death.VictimId);'),
('rival no bounty',E,'PayForFarm(world, tick, death.RivalId, gold, death.VictimId, bountiesBefore);','Pay(world, tick, death.RivalId, gold, death.VictimId);'),
('gate fall counts',E,'Pay(world, tick, hero.EntityId, GoldRules.GateFall, death.VictimId);','PayForFarm(world, tick, hero.EntityId, GoldRules.GateFall, death.VictimId, world.EconomyMemory.CopyBounties());'),
('clone shares',S,'            clone._bounties = (HeroBounty[])_bounties.Clone();\n',''),
('hash misses',S,'            foreach (var bounty in _bounties) bounty.WriteTo(hasher);\n',''),
('hash misses shown',B,'            hasher.Add(ShownGold);\n',''),
('buffer 41',B,'BufferGold = 40','BufferGold = 41'),('most 281',B,'MostShutdownGold = 280','MostShutdownGold = 281'),('least 21',B,'LeastKillGold = 20','LeastKillGold = 21'),('assist 61',B,'MostAssistGold = 60','MostAssistGold = 61'),
('5 s 151',B,'5 * Simulation.TicksPerSecond','5 * Simulation.TicksPerSecond + 1'),('3:00',B,'tick < SuppressionStartTick','tick <= SuppressionStartTick'),
('takedown at 0 negative',B,'ownBounty < 0 ? gold * TakedownUnitsNegative','ownBounty <= 0 ? gold * TakedownUnitsNegative'),
('farm at 0 negative',B,'(ownBounty < 0 ? FarmUnitsNegative','(ownBounty <= 0 ? FarmUnitsNegative'),
('negative shutdown not counted',B,'ownBounty < 0 ? gold * Take','ownBounty < 0 ? (gold - shutdownGold) * Take'),
('death at 40',B,'bounty > BufferUnits','bounty >= BufferUnits'),('carry leaves buffer',B,'bounty - BufferUnits - MostShutdownUnits','bounty - MostShutdownUnits'),
('lead 2',B,'lead < 2L * enemyGold','lead <= 2L * enemyGold'),('lead 8',B,'lead < 8L','lead <= 8L'),
('shown round down',B,' + step / 2)',')'),
('int overflow',B,'(int)((long)ShutdownUnits(bounty) * shutdownPercent','(int)((short)ShutdownUnits(bounty) * shutdownPercent'),
]
for n,f,a,b in muts:
    raw=open(f,'rb').read(); s=raw.decode('utf-8-sig')
    if s.count(a)<1: print('NOT FOUND',n);continue
    open(f,'w').write(s.replace(a,b,1))
    p=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','-c','Release','--filter','FullyQualifiedName!~BountyOracle&FullyQualifiedName~Tests.Match'],capture_output=True,text=True)
    fails=sorted(set(re.findall(r'Failed ([\w.]+)',p.stdout))-{''})
    print('BUILD' if 'error CS' in p.stdout else 'caught' if p.returncode else 'SURVIVED',n,'|',', '.join(x.split('.')[-1] for x in fails)[:140],flush=True)
    open(f,'wb').write(raw)
P
