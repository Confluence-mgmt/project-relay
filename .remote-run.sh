cat > /tmp/mm.py <<'X'
import subprocess,re
D='Game/Packages/com.relay.core/Runtime/Sim/Items/'
B,M,R,A,F,T=[D+x for x in('HeroBag.cs','PassiveMemory.cs','PassiveRules.cs','ShopAdvice.cs','ItemDef.cs','ItemTable.cs')]
L=[(None,B,'',''),
('undo keeps spent',B,'            SpentGold = last.SpentGold;\n',''),
('undo keeps slots',B,'            _slots = last.Slots;\n',''),
('sale at full price',T,'SaleBp = 7_000','SaleBp = 10_000'),
('sale closed ok',B,'            if (!isOpen) return ShopRefusal.NotAtHome;\n            int price = SalePrice','            int price = SalePrice'),
('undo anywhere',B,'            if (!isOpen) return ShopRefusal.NotAtHome;\n            if (_undo.Count','            if (_undo.Count'),
('price >=',B,'price > gold','price >= gold'),
('same part counted twice',B,' || slots.Contains(slot)',''),
('parts stay',B,'slots[part] = ItemId.None;',';'),
('first part not lowest',B,'            slots.Sort();\n',''),
('full twice',B,'            if (def.Kind == ItemKind.Full && Has(def.Id)) return ShopRefusal.AlreadyOwned;\n',''),
('boots over boots',B,'worn == ItemId.None || worn == ItemId.Sandals','true'),
('full item in boots slot',B,'ItemId.None, ItemTable.BootsSlot + 1)','ItemId.None)'),
('clone shares undo',B,'            clone._undo = new List<Before>(_undo);\n',''),
('hash without undo',B,'            foreach (var before in _undo) Write','            foreach (var before in new List<Before>()) Write'),
('shop edge',T,'ShopRadiusMm = FountainRules.RadiusMm','ShopRadiusMm = FountainRules.RadiusMm + 1'),
('advice ignores owned parts',A,'            foreach (var owned in bag.Slots) missing.Remove(owned);','').__class__((
 'advice ignores owned parts',A,'foreach (var owned in bag.Slots) missing.Remove(owned);','')),
('advice insists on boots',A,' || bag.Fits(goal) != ShopRefusal.None',''),
('advice part without room',A,'if (bag.Fits(part) == ShopRefusal.None) return','return'),
('swap place',F,'SwapPlace - 1','Math.Min(5, SwapPlace)'),
('armor 41',T,'MuchArmor = 40','MuchArmor = 47'),
('grudge sixth',M,'Math.Min(most, CountAt(now) + 1)','Math.Min(most + 1, CountAt(now) + 1)'),
('stacks never end',M,'now < _endTick ? _count : 0','_count'),
('stacks not renewed',M,'_endTick = now + ticks','_endTick = CountAt(now) > 1 ? _endTick : now + ticks'),
('storm with abilities',R,'if (!isAbility && attacker.Owned.Has(ItemPassive.Storm))','if (attacker.Owned.Has(ItemPassive.Storm))'),
('answer not spent',R,'if (isAnswer) his.AnswerEndTick = 0;',';'),
('answer spent by magic',R,'if (isAnswer) his','if (true) his'),
('answer for magic',R,'hit.Kind == HitKind.Physical && attacker','attacker'),
('ambush by items not noted',R,'            his.NoteHitOn(target.HeroId, now);\n',''),
('ambush edge',M,'>= ItemTable.AmbushAfterTicks','> ItemTable.AmbushAfterTicks'),
('giant no cap',R,'(int)Math.Min(ItemTable.GiantfellerMostBp, (long)steps * ItemTable.GiantfellerStepBp)','steps * ItemTable.GiantfellerStepBp'),
('giant below zero',R,'Math.Max(0, target.MaxHealth - attacker.MaxHealth)','(target.MaxHealth - attacker.MaxHealth - 74)'),
('dead eye on gates',R,' && !isStructure',''),
('hush only first hit',R,'hit.CastId == target.HushCastId || ',''),
('hush order',R,'hit.Tick == target.HushTick || ',''),
('hush cast order',R,'target.HushCastId = Math.Min(target.HushCastId, hit.CastId);',';'),
('hush not renewed',R,'            target.LastAbilityTick = hit.Tick;\n','            if (IsFirstAbility(hit, target)) target.LastAbilityTick = hit.Tick;\n'),
('hush by basics',R,'if (isAbility) NoteAbility','NoteAbility'),
('passive before',R,'if (hit.Way == HitWay.Passive || hit.Kind == HitKind.True) return default;','if (hit.Kind == HitKind.True) return default;'),
('passive after',R,'            if (hit.Way == HitWay.Passive) return default;\n            int now','            int now'),
('passive block',R,'hit.Way != HitWay.Passive && blocker','blocker'),
('sting all armor',R,'target.Sheet.FromItems(StatKind.Armor)','target.Sheet[StatKind.Armor]'),
('sting by abilities',R,'isStung = !isAbility && ','isStung = '),
('sting cuts not',R,'            if (isStung) his.CutHealing(now);\n',''),
('sting kills',R,'healthAndShields - 1','healthAndShields'),
('rust only abilities',R,'attacker.Owned.Has(ItemPassive.Rust) ||','isAbility && attacker.Owned.Has(ItemPassive.Rust) ||'),
('cut shortened? max',M,'Math.Max(HealingCutEndTick, now + ItemTable.HealingCutTicks)','HealingCutEndTick > now ? HealingCutEndTick : now + ItemTable.HealingCutTicks'),
('oath the dead',R,'team[i].IsAlive && team[i].Owned.Has(ItemPassive.Oath)','team[i].Owned.Has(ItemPassive.Oath)'),
('pact any friend',R,' || NearestFriend(holder, team) != heroId',''),
('pact ties',R,'a < b : one.HeroId < other.HeroId','a < b : one.HeroId > other.HeroId'),
('pact last stone',R,'if (taker == null || IsNearer(holder, taker.Value, target.Place)) taker','taker'),
('unfallen edge',R,'* StatTable.FullBp >= ','* StatTable.FullBp > '),
('unfallen always',R,'now + ItemTable.UnfallenAgainTicks','now'),
('unfallen anew after death',M,'            HealingCutEndTick = 0;\n            Cinders','            HealingCutEndTick = 0;\n            UnfallenReadyTick = 0;\n            Cinders'),
('unfallen no power',R,'UnfallenOfHealthBp), hero.Sheet[StatKind.HealPower]','UnfallenOfHealthBp), 0'),
('slow blood taken only',R,'his.LastFightTick = theirs.LastFightTick = now','theirs.LastFightTick = now'),
('slow blood given only',R,'his.LastFightTick = theirs.LastFightTick = now','his.LastFightTick = now'),
('slow blood uncut',R,'memory.IsHealingCut(now)','false'),
('overflow no cap',R,'(int)Math.Min(Share(hero.MaxHealth, ItemTable.OverflowOfHealthBp), (long)overflowLeft + over)','overflowLeft + over'),
('overflow forgets',R,'(long)overflowLeft + over','over'),
('burn restarts',M,'if (!IsAt(now)) _startTick','if (!IsAt(now) || now > _lastTick) _startTick'),
('burn source order',M,'else if (_lastTick == now) sourceId = Math.Min(sourceId, SourceId);',''),
('burn long',M,'now <= LastPulse','now <= LastPulse + 30'),
('burn by basics',R,'if (isAbility && attacker.Owned.Has(ItemPassive.Cinders))','if (attacker.Owned.Has(ItemPassive.Cinders))'),
('burn each rounded',R,'BurnedUntil(pulse, hero.MaxHealth) - BurnedUntil(pulse - 1, hero.MaxHealth)','BurnedUntil(1, hero.MaxHealth)'),
('stacks without item',R,'owned.Has(ItemPassive.Grudge) ? memory','true ? memory'),
('death keeps burn',M,'            HealingCutEndTick = 0;\n            Cinders = default;','            HealingCutEndTick = 0;'),
('clone shares hits',M,'            clone._hitAt = (int[])_hitAt.Clone();\n',''),
]
KEEP=(None,'clone shares undo','hash without undo','pact last stone','unfallen always','burn restarts','slow blood uncut','stacks not renewed')
for m in L:
    if m[0] not in KEEP: continue
    n,f,a,b=m; o=open(f).read()
    if n:
        if o.count(a)!=1: print('MUT',n,'NOT APPLIED',o.count(a),flush=True); continue
        open(f,'w').write(o.replace(a,b))
    out=subprocess.run(['timeout','120','dotnet','test','Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~.Items.'],capture_output=True,text=True).stdout
    red=sorted(set(re.findall(r'Failed Relay\S*?Items\.(\S+?)[ (]',out)))
    err=re.findall(r'error \w+: .{0,80}',out)[:1]
    print('MUT',n,'COMPILE '+err[0] if err else ('CAUGHT' if red else 'SURVIVED'),red[:3],flush=True)
    open(f,'w').write(o)
X
sed -i "s/^('advice ignores owned parts',A,'            foreach.*\$/('advice ignores owned parts',A,'foreach (var owned in bag.Slots) missing.Remove(owned);',''),/; /^ 'advice ignores owned parts',A/d" /tmp/mm.py
python3 /tmp/mm.py
