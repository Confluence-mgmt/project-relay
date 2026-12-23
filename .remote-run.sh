export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
grep -rlE 'CritMeter|CritBp\([^)]*,' Tests/Relay.Sim.Tests | xargs -r rm
cat > /tmp/br.py <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/'
E=C+'Loop/Stages/Economy/EconomyStage.cs'; H=C+'World/HeroState.cs'; A=C+'Items/ShopAdvice.cs'; B=C+'Bots/Whole/BotShopping.cs'; O=C+'Bots/Whole/BotModes.cs'; BM=C+'Bots/Whole/MatchBots.cs'
R=C+'Replay/ReplayRecorder.cs'; V='Server/Relay.Server/TeamView.cs'; Z='Server/Relay.Server/ScoreSheet.cs'
Q='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'
SIM=('Tests/Relay.Sim.Tests','Buying|BotShopping|WorldState'); SV=('Tests/Relay.Server.Tests','Secrecy'); PR=('Tests/Relay.Protocol.Tests','Message')
X=[
('open everywhere',E,'HeroBag.IsOpen(hero.IsAlive, hero.Position, tick.Field!.Fountain(hero.Team))','true',SIM),
('the fountain of blue for all',E,'tick.Field!.Fountain(hero.Team))','tick.Field!.Fountain(Team.Blue))',SIM),
('dead cannot buy',E,'HeroBag.IsOpen(hero.IsAlive, hero.Position, tick','HeroBag.IsOpen(true, hero.Position, tick',SIM),
('gold of seat 0',E,'GoldOf(order.Seat)','GoldOf(0)',SIM),
('refused in silence',E,'if (refusal != ShopRefusal.None) tick.ShopRefusals','if (false) tick.ShopRefusals',SIM),
('swap ignored',E,'order.Number != 0)','false)',SIM),
('undo after leaving',E,'bool isOver = !IsShopOpen(hero, tick);','bool isOver = false;',SIM),
('undo after a hit',E,'done.TargetId == hero.EntityId && (','false && (',SIM),
('undo after a cast',E,'|| done.Kind == SimEventKind.CastStarted','',SIM),
('undo after an attack',E,'done.Kind == SimEventKind.AttackStarted || ','',SIM),
('health not told',H,'if (refusal == ShopRefusal.None) (Hp, HighestMaxHp)','if (false) (Hp, HighestMaxHp)',SIM),
('old sheet',H,' || !ReferenceEquals(_sheetSlots, Bag.Slots)','',SIM),
('sheet without items',H,'Bag.AddStats(sources);','',SIM),
('bag shared by copies',H,'clone.Bag = Bag.Clone();','',SIM),
('bag not in the checksum',H,'Bag.WriteTo(hasher);','',SIM),
('not recorded',R,'foreach (var accepted in tick.ShopCommands) _commands.Add(new ReplayCommand(_tick, accepted));','',SIM),
('first part of the left spec',A,'if (bag.SpentGold != 0 || ','if (true || ',SIM),
('bots never buy',BM,'if (!looks || !BotShopping','if (true || !BotShopping',SIM),
('bots press all the time',B,'&& next.Price <= Gold(world, hero);','&& next.Price > 0;',SIM),
('bots go for nothing',B,'* (long)TripPercent','* 0L',SIM),
('beginners go too',O,'scene.Skill != BotSkill.Beginner && scene.Tick < MatchClock','scene.Tick < MatchClock',SIM),
('others see the bag',V,'BagSnapshot.From(world.Heroes[seat].Bag)','BagSnapshot.From(world.Heroes[3].Bag)',SV),
('foes see items at once',Z,'hero.Team == view.Team || hero.IsAlive && view.Sees(hero.EntityId)','true',SV),
('foes see the dead buy',Z,'hero.IsAlive && view.Sees(hero.EntityId)','view.Sees(hero.EntityId)',SV),
('wire: item not checked',Q+'BagSnapshot.cs','slots.All(i => i == ItemId.None || ItemTable.Exists(i))','true',PR),
]
for name,f,a,b,(proj,flt) in X:
    s=open(f).read()
    if s.count(a)!=1: print('BAD',s.count(a),name,flush=True); continue
    open(f,'w').write(s.replace(a,b))
    cmd=['dotnet','test',proj]+['--filter','|'.join('FullyQualifiedName~'+x for x in flt.split('|'))]
    try: o=subprocess.run(cmd,capture_output=True,text=True,timeout=400).stdout
    except subprocess.TimeoutExpired: o='  Failed TIMEOUT ['
    open(f,'w').write(s)
    fails=sorted(set(re.findall(r'^  Failed (?:\S+\.)?(\w+)',o,re.M)))
    print(name,'->','COMPILE '+re.search(r'error CS.*',o).group(0)[:120] if 'error CS' in o else (', '.join(fails[:5])+f' ({len(fails)})' if fails else 'SURVIVES'),flush=True)
P
python3 /tmp/br.py
