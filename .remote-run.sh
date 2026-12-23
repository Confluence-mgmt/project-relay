python3 - 1 2 <<"X"
import subprocess,sys
R='Game/Packages/com.relay.core/Runtime/Sim/Specs/'
U=R+'SpecRules.cs';M_=R+'SpecMemory.cs';H=R+'HuntState.cs';D=R+'SpecDef.cs'
M=[('BASE',U,'Rounded down.','Rounded  down.'),
('fall keeps leaptick',M_,'BoltTick = LeapTick = LongAgo;','BoltTick = LongAgo;'),
('fall keeps lance',M_,'            LanceTouch = PassiveMemory.Moment.Never;\n            Array','            Array'),
('fall keeps chain',M_,'ChainCastId = BoltCastId = Bolts = 0;','BoltCastId = Bolts = 0;'),
('fall keeps bolts',M_,'ChainCastId = BoltCastId = Bolts = 0;','ChainCastId = BoltCastId = 0;'),
('fall keeps chainjabs',M_,'            Array.Clear(ChainJabs, 0, ChainJabs.Length);\n',''),
('fall keeps blessings',M_,'Layers = Rage = PiercedStacks = Blessings = default','Layers = Rage = PiercedStacks = default'),
('stacks before = now',M_,'now == _changedTick ? _before : CountAt(now)','CountAt(now)'),
('taunt starts now',M_,'now == _startTick ? _lastSourceId','now < _startTick ? _lastSourceId'),
('taunt one longer',M_,'now <= _startTick + _ticks','now <= _startTick + _ticks + 1'),
('bleed last pulse lost',M_,'if (_startTick != now) (_lastPulse, _lastSourceId) = PulseAt(now);','if (_startTick != now) (_lastPulse, _lastSourceId) = (0, 0);'),
('bleed tie id',M_,'_damage == damage && _sourceId < sourceId','false'),
('hunt dies gains',H,'if (hasDied) return','if (hasDied && fallen.Count == 0) return'),
('hunt loses first',H,'new HuntState(Finished, _firstHead, EntityIds.None) :','new HuntState(Finished, _lastHead, EntityIds.None) :'),
('hunt no cap',H,'if (IsOver) return this;',''),
('hunt no sort',H,'heads.Sort();',''),
('hunt part ignores assist',H,'if (share.HeroId == herId) return true','if (share.HeroId == -1) return true'),
('known upgrade early',D,'tick >= ChoiceClock.DeadlineTick(picked.Tier)) return picked','tick >= ChoiceClock.DeadlineTick(ChoiceTier.Branch)) return picked'),
('known own late',D,'Crossroads.TeamOf(seat) == viewer || ',''),
('apply at once',D,'&& tick >= ChoiceClock.DeadlineTick(picked.Tier)',''),
('apply strictly after',D,'&& tick >= ChoiceClock.DeadlineTick(picked.Tier)','&& tick > ChoiceClock.DeadlineTick(picked.Tier)'),
('casting ignored',D,'state.Apply(seat, isCasting)','state.Apply(seat, false)'),
('vanguard on units too',U,'onHero ? SpecTable.VanguardDamageBp : 0','SpecTable.VanguardDamageBp'),
('longbow near on all ranges',U,'IsWithin(distanceSquared, SpecTable.LongbowNearMm)','IsCloser(distanceSquared, SpecTable.LongbowNearMm)'),
('longbow on abilities',U,'case SpecId.Longbow when way == HitWay.Basic:','case SpecId.Longbow:'),
('chain other cast',U,'memory.ChainCastId == hit.Hit.CastId\n','true\n'),
('chain of 3',U,'>= SpecTable.ChainJabs)','>= SpecTable.ChainJabs - 1)'),
('chain not reset',U,'                Array.Clear(memory.ChainJabs, 0, memory.ChainJabs.Length);\n',''),
('block bonus on cross',U,'IgnoresBlockBonus => CritBp > 0','IgnoresBlockBonus => false'),
('iron cross no resist',U,'spec.Spec == SpecId.IronBody && id == AmountId.Cross','spec.Spec == SpecId.IronBody && id == AmountId.Cross && onHero'),
('iron cross all armor',U,'sheet.FromItems(StatKind.Armor)','sheet[StatKind.Armor]'),
('units spec amounts',U,'!onHero && (id','false && (id'),
('dragon layers',U,'if (hit.IsBasic || hit.Amount == AmountId.Jab || hit.Amount == AmountId.Cross) AddLayers','AddLayers'),
('reversal one',U,'blocker.Has(UpgradeId.Reversal) ? SpecTable.IronMostLayers : 1','1'),
('passive block layers',U,'            if (hit.Hit.Way == HitWay.Passive) return;\n            if (blocker','            if (blocker'),
('sting from items only',U,'Share(target.Sheet[StatKind.Armor], SpecTable.StingOfArmorBp)','Share(target.Sheet.FromItems(StatKind.Armor), SpecTable.StingOfArmorBp)'),
('sting on abilities',U,'target.Is(SpecId.Vanguard) && hit.IsBasic','target.Is(SpecId.Vanguard)'),
('rage only given',U,'            if (target.Is(SpecId.Warrior)) AddRage(theirs, now);\n',''),
('sweep heals with rage of tick',U,'his.Rage.CountBefore(now) >= SpecTable.RageMostStacks','his.Rage.CountAt(now) >= SpecTable.RageMostStacks'),
('heal ignores cut',U,'sheet[StatKind.HealPower], isCut);','sheet[StatKind.HealPower], false);'),
('steady at once',U,'hero.Memory.Layers.CountBefore(now) >=','hero.Memory.Layers.CountAt(now) >='),
('taunt no tenacity',U,'enemy.Hero.Sheet[StatKind.Tenacity]','0'),
('taunt holds mountain',U,' || IsSteady(enemy.Hero, now)',''),
('shield once',U,'SpecTable.UnbreakableOfHealthBp * taunted.Count','SpecTable.UnbreakableOfHealthBp'),
('twin twice',U,'            hero.Memory.LeapTick = SpecMemory.LongAgo;\n            return true;','            return true;'),
('trail to taken head',U,'!hero.Memory.Hunt.Has(seen[i].HeroId) && ',''),
('trail any way',U,'\n                    && Angles.WithinHalfAngle(way, seen[i].Place - place, SpecTable.BloodTrailHalfAngleDegrees)',''),
('undertow no cap',U,'if (memory.UndertowHeroes[i] >= SpecTable.UndertowMostHeroes) return 0;',''),
('second lance chains',U,' && !hit.IsSecond',''),
('execution any',U,'(long)now - hero.Memory.LeapHitTick[fallenId - EntityIds.FirstHero] <=','0 <='),
('hunt counts for longbow',U,'if (hero.Is(SpecId.Hunter)) hero.Memory.Hunt','hero.Memory.Hunt'),
('endtick death keeps stacks',U,'            if (hasDied) hero.Memory.Fall();\n',''),
('blood of now not cap',U,'(int)Math.Min(SpecTable.BloodMostBp, steps * SpecTable.BloodStepBp)','(int)(steps * SpecTable.BloodStepBp)'),
('true damage counts',U,'if (hit.Hit.Way == HitWay.Passive || hit.Hit.Kind == HitKind.True) return default;\n            int now','if (hit.Hit.Way == HitWay.Passive) return default;\n            int now'),
('healer all heal',U,'if (healer.Is(SpecId.Healer)) ',''),
('eagle on near',U,'!IsCloser(hit.DistanceSquared, SpecTable.EagleEyeFromMm)','true'),
]
p,q=int(sys.argv[1]),int(sys.argv[2])
for n,(name,f,a,b) in enumerate(M):
    if n%q!=p and n!=0: continue
    s=open(f).read()
    if s.count(a)<1: print('MUT',name,'NOT APPLIED',s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b) if n==0 else s.replace(a,b,1))
    o=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~Specs'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]
    x=[l.strip()[:90].replace('Relay.Sim.Tests.','') for l in o.splitlines() if l.strip().startswith('Failed ')][:2]
    print('MUT',name,('COMPILE '+e[0][-150:]) if e else 'CAUGHT' if x else 'SURVIVED',x,flush=True); open(f,'w').write(s)
X
