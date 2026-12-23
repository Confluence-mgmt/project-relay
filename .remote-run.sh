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
B=[('minions count',W,'(EntityIds.IsHero(hit.SourceId) ? damage : 0)','damage',S,FS),
('client keeps second press',O,'hero.Ability(slot)!.Guard?.IsHeld == true) return false;','hero.Ability(slot)!.Guard?.IsHeld == true && slot == AbilitySlot.Q) return false;',C,'FullyQualifiedName~NewCast'),
('blocking foe fast',O,'                if (now.IsBlocking) hero.Cast = new ActiveCast(0, AbilitySlot.W, snapshot.Tick, hero.Facing); // slow steps\n','',C,'FullyQualifiedName~NewCast'),
('slow walk ignored',O,'* hero.CastWalkingBp / DamageFormula.FullBp / 2','/ 2',C,'FullyQualifiedName~NewCast')]
for n,f,a,c,p,t in B:
    s=open(f).read()
    if s.count(a)!=1: print(n,'NOT FOUND',s.count(a)); continue
    open(f,'w').write(s.replace(a,c)); print(n,'->',run(p,t),flush=True); open(f,'w').write(s)
P
python3 /tmp/b.py
