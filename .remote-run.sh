export PATH="$HOME/.dotnet:$PATH"
cat > /tmp/m.py <<'P'
import subprocess
C='Game/Packages/com.relay.core/Runtime/Sim/'
T=C+'Combat/Targets.cs';B=C+'Combat/CombatStage.cs';V=C+'Movement/MovementStage.cs';H=C+'World/HeroState.cs';O='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/OwnSnapshot.cs';S='Server/Relay.Server/MatchHost.cs'
M=[('nothing',T,'',''),
('unseen minions count',T,'\n                    && TeamSight.Sees(world, tick.Sight, hero.Team, minion.Place)) return false;',') return false;'),
('no minions count',T,'LaneNumbers.HelpMm)\n','0)\n'),
('picked has no leash',T,'IsNearTheLine(hero, target, LeashMm),','true,'),
('picked must be near him',T,'hero.BasicRangeMm(world.Tick)) || IsNearTheLine(hero, target, LeashMm),','hero.BasicRangeMm(world.Tick)),'),
('pick is lost in a stun',B,'if (!hasTarget && hero.OrderTargetId == EntityIds.None && !IsHeld(hero))','if (IsHeld(hero) && hero.March is March m) hero.March = new March(m.From, m.Goal);\n                if (!hasTarget && hero.OrderTargetId == EntityIds.None && !IsHeld(hero))'),
('picks in a stun',B,'&& !IsHeld(hero)) hasTarget = Choose','|| false) hasTarget = Choose'),
('picks again and again',B,'if (mayPick) hero.March = hero.March!.Value.Picked();',''),
('hold again is an order',V,'if (command.Verb == Verb.Hold && hero.Order == OrderKind.Hold) continue;',''),
('hold leaves the blow',B,'else if (hero.Windup.HasValue && hero.Order != OrderKind.AttackMove && HasNewOrder(tick, hero.Seat) || ','else if ('),
('new hold waits a tick',B,'hero.Windup.HasValue && hero.Order != OrderKind.AttackMove && HasNew','hero.Order != OrderKind.AttackMove && HasNew'),
('idle steps',B,'|| hero.Order == OrderKind.Hold || hero.Order == OrderKind.None ? (Vec2?)null','|| hero.Order == OrderKind.Hold ? (Vec2?)null'),
('hold steps',B,'|| hero.Order == OrderKind.Hold || hero.Order == OrderKind.None ? (Vec2?)null','|| hero.Order == OrderKind.None ? (Vec2?)null'),
('breaks a waiting claim',T,'hero.WaitingClaim.HasValue || ',''),
('pick not in the checksum',H,'                hasher.Add(march.MayPick);\n',''),
('pick not in the snapshot',O,'to, ReadFlag(ref reader, ref flagsAreGood))','to, ReadFlag(ref reader, ref flagsAreGood) && false)'),
('bot keeps the setting',S,'            ForgetSettingsOfTheGone(arrived);\n',''),
('setting of a gone one at once',S,'if (BotSeats[seat] && World.Seats[seat].HitsBack)','if (_seats[seat] == null && World.Seats[seat].HitsBack)')]
for name,f,a,b in M:
    s=open(f).read()
    if a and s.count(a)!=1: print('NOTAPPLIED',s.count(a),name,flush=True); continue
    if a: open(f,'w').write(s.replace(a,b))
    out=[]
    for t,flt in (('Sim','OrderTests|FullyQualifiedName~WorldStateTests'),('Client','PredictionTests.Attack_move|FullyQualifiedName~PredictionTests.Hold'),('Protocol','MessageTests'),('Server','BotSeatTests.The_bot_does|FullyQualifiedName~BotSeatTests.Comes_back')):
        r=subprocess.run(f'dotnet test Tests/Relay.{t}.Tests --nologo --filter "FullyQualifiedName~{flt}"',shell=True,capture_output=True,text=True).stdout
        fails=sorted({l.strip().split(' [')[0].split('Tests.')[-1] for l in r.splitlines() if l.strip().startswith('Failed Relay')})
        out.append(t+': '+('NOTBUILT' if 'error CS' in r else 'failed '+', '.join(fails) if fails else 'green' if 'Passed!' in r else 'nothing ran'))
    print('##',name,'|','CAUGHT' if any('failed' in x for x in out) else 'SURVIVED','|',' | '.join(out),flush=True)
    open(f,'w').write(s)
P
python3 /tmp/m.py
