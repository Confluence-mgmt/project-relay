export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
rm -f Tests/Relay.Sim.Tests/Items/ItemReview.cs Tests/Relay.Sim.Tests/Items/Paper.cs
python3 - <<"P"
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/Items/';B=S+'HeroBag.cs';M=S+'PassiveMemory.cs';R=S+'PassiveRules.cs';T=S+'ItemTable.cs';A=S+'ShopAdvice.cs'
muts=[
('undo keeps sale gold',B,'            SpentGold = last.SpentGold;\n',''),
('undo from away',B,'            if (!isOpen) return ShopRefusal.NotAtHome;\n            if (_undo','            if (_undo'),
('sell full price',B,'SpentGold -= price;','SpentGold -= ItemTable.Of(_slots[slot] == ItemId.None ? ItemId.IronSpike : _slots[slot]).Price;'),
('undo list shared',B,'            clone._undo = new List<Before>(_undo);\n',''),
('undo not hashed',B,'            foreach (var before in _undo) Write(hasher, before.Slots, before.SpentGold);\n',''),
('undo gold not hashed',B,'Write(hasher, before.Slots, before.SpentGold)','Write(hasher, before.Slots, 0)'),
('boots swap allowed',B,'worn == ItemId.None || worn == ItemId.Sandals ?','true ?'),
('parts stay',B,'foreach (int part in OwnedParts(def)) slots[part] = ItemId.None;',''),
('two parts not twice',B,'|| slots.Contains(slot)',''),
('free slot in boots',B,'ItemId.None, ItemTable.BootsSlot + 1)','ItemId.None)'),
('hits not cloned',M,'            clone._hitAt = (int[])_hitAt.Clone();\n',''),
('hush cast not hashed',M,'            hasher.Add(HushCastId);\n',''),('unfallen not hashed',M,'            hasher.Add(UnfallenReadyTick);\n',''),('last ability not hashed',M,'            hasher.Add(LastAbilityTick);\n',''),('burn start not hashed',M,'                hasher.Add(_startTick);\n',''),('hits not hashed',M,'            foreach (int tick in _hitAt) hasher.Add(tick);\n',''),
('burn restarts',M,'if (!IsAt(now)) _startTick = now;\n                else if','_startTick = now;\n                if'),
('burn last source',M,'sourceId = Math.Min(sourceId, SourceId);','{ }'),
('death leaves fire',M,'            Cinders = default;\n',''),('death leaves cut',M,'            HealingCutEndTick = 0;\n',''),
('death makes sash fresh',M,'            AnswerEndTick = 0;\n            HealingCut','            AnswerEndTick = 0; UnfallenReadyTick = 0;\n            HealingCut'),
('stack end late',M,'now < _endTick ? _count','now <= _endTick ? _count'),
('passive hits count',R,'            if (hit.Way == HitWay.Passive) return default;\n            int now','            int now'),
('passive before',R,'if (hit.Way == HitWay.Passive || hit.Kind == HitKind.True) return default;','if (hit.Kind == HitKind.True) return default;'),
('true before',R,'if (hit.Way == HitWay.Passive || hit.Kind == HitKind.True) return default;','if (hit.Way == HitWay.Passive) return default;'),
('answer by magic',R,'hit.Kind == HitKind.Physical && attacker','attacker'),
('sting all armor',R,'target.Sheet.FromItems(StatKind.Armor)','target.Sheet[StatKind.Armor]'),
('sting on ability',R,'isStung = !isAbility && target','isStung = target'),
('sting no cut',R,'            if (isStung) his.CutHealing(now);\n',''),
('ambush ability only',R,'            his.NoteHitOn(target.HeroId, now);\n','            if (isAbility) his.NoteHitOn(target.HeroId, now);\n'),
('oath dead',R,'team[i].IsAlive && team[i].Owned.Has(ItemPassive.Oath)','team[i].Owned.Has(ItemPassive.Oath)'),
('pact far stone',R,'IsNearer(holder, taker.Value, target.Place)','!IsNearer(holder, taker.Value, target.Place)'),
('unfallen at 35',R,'>= (long)hero.MaxHealth * ItemTable.UnfallenBelowBp','> (long)hero.MaxHealth * ItemTable.UnfallenBelowBp'),
('overflow adds health',R,'(long)overflowLeft + over','(long)overflowLeft + amount'),
('deadeye structures',R,' && !isStructure',''),
('fight only given',R,'his.LastFightTick = theirs.LastFightTick = now;','his.LastFightTick = now;'),
('hush by basic',R,'hit.Way == HitWay.Ability\n            && (','(true)\n            && ('),
('advice whole only',A,'if (price <= gold) return','if (price < gold) return'),
('swap one armored',A,'TwoWearArmor','OneHeals'),
('price table',T,'Plus(AttackDamage, 22), Plus(Haste, 10)','Plus(AttackDamage, 22), Plus(Haste, 11)'),
('build order',T,'Cinderbook, ClearSoles, AshVeil, HollowStar, Frostglass, UnfallenSash),\n        };','Cinderbook, ClearSoles, HollowStar, AshVeil, Frostglass, UnfallenSash),\n        };'),
]
for n,f,a,b in muts:
    raw=open(f,'rb').read(); s=raw.decode('utf-8-sig').replace('\r\n','\n')
    if s.count(a)<1: print('NOT FOUND',n,flush=True);continue
    open(f,'w').write(s.replace(a,b,1))
    q=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','-c','Release','--filter','FullyQualifiedName~Tests.Items'],capture_output=True,text=True); t=q.stdout+q.stderr
    if 'error CS' in t: res=['BUILD '+re.findall(r'error CS\d+[^\[]*',t)[0][:110]]
    elif q.returncode: res=sorted({x.split('.')[-1].split('(')[0] for x in re.findall(r'Failed ([\w.]+)',t)}-{''}) or ['?']
    else: res=[]
    print('caught' if res else 'SURVIVED',n,'|',', '.join(res)[:140],flush=True)
    open(f,'wb').write(raw)
P
