export PATH="$HOME/.dotnet:$PATH"; K=Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs; cp $K /tmp/new.cs
probe() { for t in Sim Client; do dotnet test Tests/Relay.$t.Tests --nologo --filter "FullyQualifiedName~Probe105" --logger "console;verbosity=detailed" 2>&1 | grep -vE "xUnit|VSTest|^\s*$|dll$|->|Restored|Determining|Standard Output|test files matched|Test Run|Total" | cut -c1-520 | awk '!/error/||!s[$0]++' | head -70; done; }
echo "=== NEW"; probe
sed -i 's/cooldownTicks: 330, controlTick: 15, walkingBp: 10_000,/cooldownTicks: 330, controlTick: 0,/; s/windowTicks: 15, halfAngleDegrees: 180/windowTicks: 6, halfAngleDegrees: 60/' $K; echo "=== OLD"; git diff --stat -- $K | cat; probe; cp /tmp/new.cs $K
rm Tests/Relay.Sim.Tests/Heroes/Kite/Probe105.cs Tests/Relay.Client.Tests/Probe105c.cs
cat > /tmp/m.py <<'P'
import subprocess
S='Game/Packages/com.relay.core/Runtime/Sim/';K=S+'Heroes/Kite/KiteKit.cs';C=S+'Combat/CombatStage.cs';G=S+'Casting/CastingStage.cs'
M=[('nothing changed',None,'',''),
('window 14',K,'windowTicks: 15','windowTicks: 14'),('window 16',K,'windowTicks: 15','windowTicks: 16'),
('not from behind',K,'halfAngleDegrees: 180','halfAngleDegrees: 170'),
('held 14',K,'controlTick: 15, walkingBp','controlTick: 14, walkingBp'),('held 16',K,'controlTick: 15, walkingBp','controlTick: 16, walkingBp'),
('slow steps',K,'controlTick: 15, walkingBp: 10_000','controlTick: 15, walkingBp: 9_000'),
('no speed',K,', haste: new HasteDef(bonusBp: 2_500, ticks: 30)',''),
('cooldown',K,'cooldownTicks: 330','cooldownTicks: 331'),
('blocks every hit',C,'hasBlocked: true) : (GuardWindow?)null;','hasBlocked: true) : new GuardWindow(open.EndTick, open.Facing);'),
('speed for minions too',C,'if (!isRewarded) return true;\n','\n'),
('a stun leaves the guard',G,'if (ability.Guard.HasValue) hero.Guard = null;','')]
for name,f,a,b in M:
    if f:
        s=open(f).read()
        if s.count(a)!=1: print('NOT FOUND',s.count(a),name,flush=True); continue
        open(f,'w').write(s.replace(a,b))
    r=subprocess.run('dotnet test Tests/Relay.Sim.Tests --nologo --filter "FullyQualifiedName~KiteTests|FullyQualifiedName~BraumTests|FullyQualifiedName~GuardTests"',shell=True,capture_output=True,text=True).stdout
    fails=sorted({l.split('.')[-1].split(' [')[0].split('(')[0] for l in r.splitlines() if l.strip().startswith('Failed Relay')})
    print('##',name,'|','BUILD ERROR' if 'error CS' in r else 'failed '+', '.join(fails) if 'Failed!' in r else 'green' if 'Passed!' in r else 'nothing ran',flush=True)
    if f: open(f,'w').write(s)
P
python3 /tmp/m.py
