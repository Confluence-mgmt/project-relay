export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/b.py <<'P'
import subprocess,re
b='Game/Packages/com.relay.core/Runtime/Sim/'
S='Tests/Relay.Sim.Tests';C='Tests/Relay.Client.Tests';T='Tests/Relay.Tools.Tests';M='Tests/Relay.Protocol.Tests'
FS='(FullyQualifiedName~JinwooTests|FullyQualifiedName~BotModeTests|FullyQualifiedName~KickAnswer|FullyQualifiedName~BraumTests|FullyQualifiedName~CampsAlive|FullyQualifiedName~UnitCombat|FullyQualifiedName~GuardTests|FullyQualifiedName~CastingTests|FullyQualifiedName~WalkingCast)&FullyQualifiedName!~Random_play&FullyQualifiedName!~scuffle&FullyQualifiedName!~Numbers_of'
def run(p,f):
    o=subprocess.run(['dotnet','test',p,'--filter',f],capture_output=True,text=True).stdout
    return ('BUILD '+str(re.findall(r'error \w+: [^\[]*',o)[:1]) if ': error ' in o else '')+' '.join(sorted(set(re.findall(r'^  Failed \S+?\.(\w+)(?:\(| \[)',o,re.M)))) or 'SURVIVES'
K=b+'Casting/CastingStage.cs';W=b+'Combat/CombatStage.cs';J=b+'Heroes/Jinwoo/JinwooKit.cs';R=b+'Bots/Whole/BotReflex.cs';Q=b+'Bots/Whole/BotKit.cs';P=b+'Bots/Whole/BotPlayer.cs';H=b+'World/HeroState.cs';O='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs';N='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/SnapshotMessage.cs'
B=[('one hit only',W,'guard.IsHeld ? new GuardWindow(open.EndTick, open.Facing, blocked) : (GuardWindow?)null','(GuardWindow?)null',S,FS),
('bonus of the last hit',W,'long blocked = open.Absorbed + (','long blocked = 0 + (',S,FS),
('minions count for the bonus',W,'(EntityIds.IsHero(hit.SourceId) ? damage : 0)','damage',S,FS),
('74 ticks',J,'controlTick: 75, ticksBetweenCasts: 8, walkingBp: 5_000,\n                guard: new GuardDef(windowTicks: 75','controlTick: 74, ticksBetweenCasts: 8, walkingBp: 5_000,\n                guard: new GuardDef(windowTicks: 74',S,FS),
('attack does not end it',K,'if (command.Verb == Verb.AttackTarget && hero.IsBlocking) Blocks.End(world, tick, hero);','',S,FS),
('second press ignored',K,'                Blocks.End(world, tick, hero);\n                return false;','                return false;',S,FS),
('double press ends it',K,'if (world.Tick < hero.Abilities[(int)order.Slot].NextCastTick) return Refuse(tick, hero, order, CastRefusalReason.Busy);','',S,FS),
('ability cannot end it',K,'Braces.MayAct(hero) || hero.IsBlocking ? null','Braces.MayAct(hero) ? null',S,FS),
('guard outlives the ability',K,'            if (hero.IsBlocking) Blocks.End(world, tick, hero);\n            int castId','            int castId',S,FS),
('stun leaves it up',K,'                if (hero.IsBlocking)\n                {\n                    Blocks.End(world, tick, hero);\n                    return;\n                }\n','                if (hero.IsBlocking) return;\n',S,FS),
('bot times it late',R,'def.IsHeld ? scene.Tick + Math.Abs(error)','def.IsHeld ? landTick',S,FS),
('bot never drops its arms',R,'age < WatchTicks && way.Length','way.Length',S,FS),
('bot drops them at once',P,'if (isBlocking && BotReflex.KeepsArmsUp(scene)) return null;','',S,FS),
('bot hits into the arms',Q,'            scene.Skill.Plans && IsBlocking(foe)','            false && IsBlocking(foe)',S,FS),
('old kick',J,'releaseTick: 12','releaseTick: 20',S,FS),
('others not told',N,' | (IsBlocking ? BlockBit : 0)','',M,'FullyQualifiedName~Message'),
('rank keeps the bit',N,'rank & ~(ImmuneBit | RecallBit | BlockBit)','rank & ~(ImmuneBit | RecallBit)',M,'FullyQualifiedName~Message'),
('slides only in full',O,'for (int steps = to - from; steps > 0; steps--)','for (int steps = to - from; steps > to - from - 1; steps--)',C,'FullyQualifiedName~NewCast'),
('goes on through whom he met',O,'                if (HasStoppedAtSomeone(hero, way, earlier)) continue;\n','',C,'FullyQualifiedName~NewCast'),
('client keeps his own second press',O,'            if (isBlocking && own.Cast!.Value.Slot == slot) return false;\n','',C,'FullyQualifiedName~NewCast'),
('client waits for the block',O,'!isBlocking && own.Cast is','own.Cast is',C,'FullyQualifiedName~NewCast'),
('blocking foe walks fast here',O,'                if (now.IsBlocking) hero.Cast = new ActiveCast(0, AbilitySlot.W, snapshot.Tick, hero.Facing); // slow steps\n','',C,'FullyQualifiedName~NewCast'),
]
for n,f,a,c,p,t in B:
    s=open(f).read()
    if s.count(a)!=1: print(n,'NOT FOUND',s.count(a)); continue
    open(f,'w').write(s.replace(a,c)); print(n,'->',run(p,t),flush=True); open(f,'w').write(s)
P
python3 /tmp/b.py
