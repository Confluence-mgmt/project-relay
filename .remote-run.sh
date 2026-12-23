export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
python3 - <<"P"
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/';C=S+'Casting/CastingStage.cs';B=S+'Combat/CombatStage.cs';K=S+'Heroes/Jinwoo/JinwooKit.cs';BL=S+'Casting/Blocks.cs';E=S+'World/Effects.cs';A=S+'World/AbilityDef.cs';O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs';Q='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/SnapshotMessage.cs';T=S+'Bots/Whole/BotReflex.cs';BK=S+'Bots/Whole/BotKit.cs'
muts=[
('attack does not end',C,'if (command.Verb == Verb.AttackTarget && hero.IsBlocking) Blocks.End(world, tick, hero);',''),
('move ends too',C,'command.Verb == Verb.AttackTarget && hero.IsBlocking','(command.Verb == Verb.AttackTarget || command.Verb == Verb.Move) && hero.IsBlocking'),
('double press ends',C,'if (world.Tick < hero.Abilities[(int)order.Slot].NextCastTick) return Refuse(tick, hero, order, CastRefusalReason.Busy);\n                Blocks','Blocks'),
('stun leaves guard',BL,'            hero.Guard = null;\n',''),
('end says nothing',BL,'CastingStage.AddEvent(world, tick, SimEventKind.CastCancelled, hero, cast.CastId, cast.Slot);',''),
('stun does not end',C,'                    Blocks.End(world, tick, hero);\n                    return;','                    return;'),
('stun ends silently later',C,'if (hero.IsBlocking)\n                {\n                    Blocks.End(world, tick, hero);\n                    return;\n                }\n',''),
('other cast no end event',C,'            if (hero.IsBlocking) Blocks.End(world, tick, hero);\n            int castId','            int castId'),
('kept cast waits for the end',C,'(Braces.MayAct(hero) || hero.IsBlocking || hero.Has(StatusKind.Stun))','(Braces.MayAct(hero) || hero.Has(StatusKind.Stun))'),
('one hit only',B,'guard.IsHeld ? new GuardWindow(open.EndTick, open.Facing, blocked) : (GuardWindow?)null','(GuardWindow?)null'),
('minions feed',B,'(EntityIds.IsHero(hit.SourceId) ? damage : 0)','damage'),
('bonus not summed',B,'long blocked = open.Absorbed +','long blocked = 0 +'),
('step floor per hit',B,'blocked / guard.DamagePerStep * guard.BonusBpPerStep','blocked * guard.BonusBpPerStep / guard.DamagePerStep'),
('absorbed not hashed',E,'            hasher.Add(Absorbed);\n',''),
('isheld not hashed',A,'            hasher.Add(IsHeld);\n',''),
('width 2.5',K,'widthMm: 2_000','widthMm: 2_500'),('release 13',K,'releaseTick: 12','releaseTick: 13'),('control 25',K,'controlTick: 24','controlTick: 25'),('angle 61',K,'windowTicks: 75, halfAngleDegrees: 60','windowTicks: 75, halfAngleDegrees: 61'),('speed',K,'walkingBp: 5_000','walkingBp: 5_100'),('again after 9',K,'ticksBetweenCasts: 8','ticksBetweenCasts: 9'),
('wire bit lost',Q,'(IsBlocking ? BlockBit : 0)','0'),
('foe pushes fast',O,'if (now.IsBlocking) hero.Cast = new ActiveCast(0, AbilitySlot.W, snapshot.Tick, hero.Facing); // slow steps','' ),
('slide begun between',O,'for (int steps = to - from; steps > 0; steps--)','for (int steps = to - from; steps == to - from; steps--)'),
('stopped at someone',O,'if (HasStoppedAtSomeone(hero, way, earlier)) continue;',''),
('bot keeps arms for ever',T,'age < WatchTicks && ','' ),
('bot hits the arms',BK,'if (!MayPress(scene) || IsBehindArms(scene, foe)) return null;','if (!MayPress(scene)) return null;'),
]
R=[('Tests/Relay.Sim.Tests',['-c','Release'],'FullyQualifiedName~Tests.Combat|FullyQualifiedName~Tests.Heroes|FullyQualifiedName~Tests.Casting|FullyQualifiedName~Tests.World|FullyQualifiedName~Tests.Bots|FullyQualifiedName~Tests.Camps|FullyQualifiedName~Tests.Replay'),('Tests/Relay.Client.Tests',[],'FullyQualifiedName~Tests'),('Tests/Relay.Protocol.Tests',[],'FullyQualifiedName~Tests')]
for n,f,a,b in muts:
    raw=open(f,'rb').read(); s=raw.decode('utf-8-sig').replace('\r\n','\n')
    if s.count(a)<1: print('NOT FOUND',n,flush=True);continue
    open(f,'w').write(s.replace(a,b,1)); res=[]
    for p,o,flt in R:
        if res: break
        q=subprocess.run(['dotnet','test',p]+o+['--filter',flt],capture_output=True,text=True); t=q.stdout+q.stderr
        if 'error CS' in t: res=['BUILD '+re.findall(r'error CS\d+[^\[]*',t)[0][:110]]
        elif q.returncode: res=sorted({x.split('.')[-1].split('(')[0] for x in re.findall(r'Failed ([\w.]+)',t)}-{''}) or ['?']
    print('caught' if res else 'SURVIVED',n,'|',', '.join(res)[:170],flush=True)
    open(f,'wb').write(raw)
P
