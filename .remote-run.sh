export PATH="$HOME/.dotnet:$PATH"; rm -f Tests/Relay.Sim.Tests/Combat/Probe104.cs Tests/Relay.Client.Tests/Probe104c.cs
cat > /tmp/m.py <<'P'
import subprocess
C='Game/Packages/com.relay.core/Runtime/Sim/'
T=C+'Combat/Targets.cs';B=C+'Combat/CombatStage.cs';V=C+'Movement/MovementStage.cs';I=C+'Intake/CommandIntake.cs';K='Game/Packages/com.relay.client/Runtime/Client/';H=C+'World/HeroState.cs'
M=[('nothing changed',T,'',''),
('sees through fog',T,' || !TeamSight.Sees(world, tick.Sight, hero.Team, unit)) continue;',') continue;'),
('farthest first',T,'if (far > best ||','if (best != long.MaxValue && far < best ||'),
('unit before hero on a tie',T,'unit.Id > found.Id','unit.Id < found.Id'),
('click picks 4 m',T,'PickMm = 2_000','PickMm = 4_000'),
('click picks nobody',T,'TryFind(world, tick, hero, click, PickMm, Pick, out target);','TryFind(world, tick, hero, click, 0, Pick, out target);'),
('no leash',T,'OrderKind.AttackMove => IsOnTheWay(world, hero, target, LeashMm),','OrderKind.AttackMove => true,'),
('line does not matter',T,' && hero.March!.Value.IsNear(unit.Place, AcquireMm + moreMm + unit.MoreReachMm)',''),
('wakes camps',T,'(unit.Kind != UnitKind.Camp || IsAwake(world, unit)) && ',''),
('hits what nothing hurts',T,'=> !IsImmune(world, unit);\n','=> true;\n'),
('idle follows',T,'_ => IsWithin(hero.Position, target, hero.BasicRangeMm(world.Tick)),','_ => true,'),
('idle steps',B,'|| hero.Order == OrderKind.Hold || hero.Order == OrderKind.None ? (Vec2?)null','|| hero.Order == OrderKind.Hold ? (Vec2?)null'),
('hold steps',B,'|| hero.Order == OrderKind.Hold || hero.Order == OrderKind.None ? (Vec2?)null','|| hero.Order == OrderKind.None ? (Vec2?)null'),
('idle under the gate',T,'LaneNumbers.Of(structure.Kind).ReachMm)) return false;','LaneNumbers.Of(structure.Kind).ReachMm)) break;'),
('idle calls minions',T,'LaneNumbers.HelpMm)) return false;','0)) return false;'),
('idle out of brush',T,'if (tick.Sight.RevealEnd(hero.Position, world.Tick, 0) != 0) return false;',''),
('idle hits gates',T,'return hasHitHim && !unit.IsStructure;','return hasHitHim;'),
('idle hits any unit',T,'return hasHitHim && !unit.IsStructure;','return !unit.IsStructure;'),
('never forgets',T,'world.Tick - hero.HurtTick <= RememberTicks','true'),
('breaks recall',T,'hero.RecallStartTick.HasValue || ',''),
('breaks the first tick of a claim',T,' || tick.Claiming.Contains(hero.EntityId)',''),
('breaks a waiting claim',T,'hero.WaitingClaim.HasValue || ',''),
('breaks a running claim',T,'if (claim.HeroId == hero.EntityId) return false;','if (claim.HeroId < 0) return false;'),
('stop does not end',T,'hero.IsStopped || ',''),
('stop lasts for ever',V,'hero.IsStopped = command.Verb == Verb.Stop && world.Seats[command.Seat].HitsBack;','hero.IsStopped |= command.Verb == Verb.Stop && world.Seats[command.Seat].HitsBack;'),
('without the setting',T,'!world.Seats[hero.Seat].HitsBack || ',''),
('click takes the blow away',T,'if (hero.Windup is AttackWindup windup &&','if (hero.Windup is AttackWindup windup && world.Tick < 0 &&'),
('stop leaves the blow',B,'else if (isNew && hero.Order != OrderKind.AttackMove || !Targets','else if (!Targets'),
('runs to where he was',B,'hero.MoveGoal = hero.March?.Goal;\n            return false;','hero.MoveGoal = target.Place;\n            return false;'),
('march not in the checksum',H,'            hasher.Add(March.HasValue);\n            if (March is March march)\n            {\n                Add(hasher, march.From);\n                Add(hasher, march.Goal);\n            }\n',''),
('stopped not in the checksum',H,'hasher.Add(IsStopped);',''),
('setting not in the checksum',C+'World/SeatState.cs','hasher.Add(HitsBack);',''),
('setting not in the recording',C+'Replay/ReplayRecorder.cs','if (tick.SettingCommands != null)','if (tick.SettingCommands != null && _tick < 0)'),
('click off the map taken',I,'case Verb.AttackMove:\n                    return Crossroads','case Verb.AttackMove when world.Tick < 0:\n                    return Crossroads'),
('client does not predict it',K+'MatchClient.cs','if (!IsForSmith(verb) && verb != Verb.HitBack) Own?.Give(order);','if (!IsForSmith(verb) && verb != Verb.HitBack && verb != Verb.AttackMove) Own?.Give(order);'),
('client loses the march',K+'OwnHero.cs','hero.March = own.March;','hero.March = null;'),
('setting replaces an order',K+'MatchClient.cs',' && verb != Verb.HitBack;\n\n        private static bool IsForSmith',';\n\n        private static bool IsForSmith'),
('host translates the setting','Server/Relay.Server/MatchHost.cs','intent.Verb == Verb.PingLane || intent.Verb == Verb.HitBack ?','intent.Verb == Verb.PingLane ?')]
import sys
part=int(sys.argv[1]); 
for n,(name,f,a,b) in enumerate(M):
    if n and n%2!=part: continue
    s=open(f).read()
    if a and s.count(a)!=1: print('NOT FOUND',s.count(a),name,flush=True); continue
    if a: open(f,'w').write(s.replace(a,b))
    out=[]
    for t,flt in (('Sim','OrderTests|FullyQualifiedName~WorldStateTests|FullyQualifiedName~CommandTests|FullyQualifiedName~MovementTests'),('Client','PredictionTests'),('Protocol','MessageTests')):
        if t=='Protocol' and n: continue
        r=subprocess.run(f'dotnet test Tests/Relay.{t}.Tests --nologo --filter "FullyQualifiedName~{flt}"',shell=True,capture_output=True,text=True).stdout
        fails=sorted({l.split('.')[-1].split(' [')[0] for l in r.splitlines() if l.strip().startswith('Failed Relay')})
        out.append(f'{t}: '+('BUILD ERROR '+[l for l in r.splitlines() if 'error CS' in l][0][-120:] if 'error CS' in r else 'failed '+', '.join(fails)[:170] if 'Failed!' in r else 'green' if 'Passed!' in r else 'nothing ran'))
    print('##',name,'|',' | '.join(out),flush=True)
    open(f,'w').write(s)
P
cp -r . /tmp/copy; (cd /tmp/copy; python3 /tmp/m.py 1) > /tmp/b1.txt 2>&1 & python3 /tmp/m.py 0; wait; cat /tmp/b1.txt
