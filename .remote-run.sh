cat > /tmp/b.py <<'E'
import subprocess
S='Game/Packages/com.relay.core/Runtime/Sim/'; P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'; U='Game/Assets/Relay/Runtime/'
sim=('Tests/Relay.Sim.Tests','MiraTests|WorldStateTests'); net=('Tests/Relay.Protocol.Tests','Mystic'); srv=('Tests/Relay.Server.Tests','Mystic'); cl=('Tests/Relay.Client.Tests','MysticPrediction'); ui=('Tests/Unity/Relay.Game.CloudTests','MysticWindow')
B=[
('heals before hits',sim,S+'Combat/CombatStage.cs','            Heals.Resolve(world, tick);\n            BreakCamps',"            BreakCamps"),
('heal above full',sim,S+'Combat/Heals.cs','Math.Min(heal.Amount, hero.MaxHp - hero.Hp)','heal.Amount'),
('heals the dead',sim,S+'Combat/Heals.cs',' || !hero.IsAlive',''),
('bolt heals herself',sim,S+'Projectiles/HealingShots.cs','friend == owner || ',''),
('bolt heals twice',sim,S+'Projectiles/HealingShots.cs','            shot.RememberHeal();\n',''),
('bolt heals through walls',sim,S+'Projectiles/HealingShots.cs',' || time > wall',''),
('last friend of two',sim,S+'Projectiles/HealingShots.cs','time >= first','time > first'),
('minion block heals',sim,S+'Combat/CombatStage.cs','            if (!isRewarded) return true;\n','            if (!isRewarded) { if (guard.Heal > 0) tick.Heals.Add(new PendingHeal(hit.CastId, target.EntityId, target.EntityId, guard.Heal)); return true; }\n'),
('beacon too far',sim,S+'Casting/Beacons.cs','(int)Math.Min(aim.Length, def.RangeMm)','(int)aim.Length'),
('beacon into walls',sim,S+'Casting/Beacons.cs','while (far > 0 && !CanStand','while (far < 0 && !CanStand'),
('beacon stays',sim,S+'Casting/Beacons.cs','            world.RemoveBeacon(hero.EntityId);\n',''),
('friend jumps too',sim,S+'Casting/Beacons.cs','beacon.OwnerId == hero.EntityId && ',''),
('up too early/late',sim,S+'World/Beacon.cs','tick < EndTick','tick <= EndTick - 2'),
('walk goes on',sim,S+'Casting/Beacons.cs','                hero.Order = OrderKind.None;\n',''),
('stands on him',sim,S+'Casting/Beacons.cs',' || beside && IsTaken(at)',''),
('crowd stops her',sim,S+'Casting/Beacons.cs',' && !TryFindRoom(world, tick, hero, beacon.Place, beside: false, out place)',''),
('no teleport',sim,S+'Casting/Beacons.cs','tick.Teleport(hero, place);','hero.Position = place;'),
('waits for years',sim,S+'Casting/CastingStage.cs','            if (isKept && ability.Beacon.HasValue && state','            if (false && state'),
('stun leaves it',sim,S+'World/WorldState.cs','(startTick < Tick || castId == 0 || FindHero(ownerId)?.Cast?.CastId == castId)','true'),
('death leaves it',sim,S+'World/WorldState.cs','FindHero(ownerId)?.IsAlive != false && ',''),
('two beats',sim,S+'World/Resonance.cs','tick < EndTick &&','tick < EndTick - 1 &&'),
('beat can be blocked',sim,S+'Casting/Resonances.cs','kind: field.Hit.Kind, canBeBlocked: false','kind: field.Hit.Kind'),
('beat hits gates',sim,S+'Casting/Resonances.cs','unit.IsStructure || ',''),
('field heals minions',sim,S+'Casting/Resonances.cs','else if (unit.IsHero)','else if (!unit.IsHero)'),
('no level on heals',sim,S+'World/HeroState.cs','sheet == null || first == 0 ? first','true ? first'),
('heal not checked',sim,S+'World/HeroDef.cs','amount.First != heal || amount.Hit.HasValue','amount.First != heal'),
('field not in hash',sim,S+'World/WorldState.cs','            foreach (var field in Resonances) field.WriteTo(hasher);\n',''),
('healed not in hash',sim,S+'World/Projectile.cs','            hasher.Add(HasHealed);\n',''),
('delta forgets',net,P+'SnapshotMessage.cs','Match), Ramparts, Smith, Mystic);','Match), Ramparts, Smith, MysticSnapshot.None);'),
('button of a friend',net,P+'MysticSnapshot.cs','Beacons[i].IsMine && ',''),
('no check of a field',net,P+'MysticSnapshot.cs','if (field.Check(tick) is','if (MessageRefusal.None is'),
('everybody sees',srv,'Server/Relay.Server/TeamView.cs','beacon.Team == Team || SeesPlace(world, beacon.Place, false)','true'),
('only the middle',srv,S+'Casting/Resonances.cs','new[] { field.Place, Edge(field, 1, 0), Edge(field, -1, 0), Edge(field, 0, 1), Edge(field, 0, -1) }','new[] { field.Place }'),
('whose is told',srv,P+'MysticSnapshot.cs','b.OwnerId == heroId','true'),
('client has none',cl,C+'OwnHero.cs','snapshot.Mystic.Beacons.Where(b => b.IsMine)','snapshot.Mystic.Beacons.Where(b => false)'),
('client draws the way',cl,C+'OwnHero.cs','_before = Me.Position;\n        ','_before = _before;\n        '),
('client waits not',cl,C+'OwnHero.cs','snapshot.ButtonOf(hero, slot)','own.Abilities[(int)slot]'),
('button dark',ui,U+'Duel/OwnPanel.cs','Beacons.ButtonOf(own.Abilities[(int)slot], hasBeacon)','own.Abilities[(int)slot]'),
('press not sent as waiting',ui,U+'Draw/MysticPainter.cs','radius * beat','radius'),
('no flash',ui,U+'Draw/MysticPainter.cs','if (!isThere) used','if (false) used'),
('dash of no dash',ui,U+'Draw/DuelPainter.cs','case AbilitySlot.E when ability.Dash.HasValue','case AbilitySlot.E'),
('no green number',ui,U+'Draw/DuelHud.cs','note.Kind == NoteKind.Healed ? Palette.Heal :',''),
]
for n,(t,flt),f,a,b in B:
    s=open(f,newline='').read()
    if s.count(a)!=1: print('BREAK',n,'NOT APPLIED',s.count(a),flush=True); continue
    open(f,'w',newline='').write(s.replace(a,b))
    p=subprocess.run(['dotnet','test',t,'--filter',flt],capture_output=True,text=True)
    open(f,'w',newline='').write(s)
    k=[l.strip()[7:].split('.')[-1][:60] for l in p.stdout.splitlines() if l.startswith('  Failed ')]
    print('BREAK',n,'caught' if k else ('BUILD ERROR' if 'error CS' in p.stdout else 'SURVIVED'),k[:4],flush=True)
E
python3 -I /tmp/b.py
