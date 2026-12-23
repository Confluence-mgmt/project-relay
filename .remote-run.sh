cat > /tmp/m.py <<"Q"
import subprocess,re
B='Game/Packages/com.relay.core/Runtime/Sim/Stats/'
M=[('StatTable.cs','AmountId.VexLeap, 100','AmountId.VexLeap, 105'),('StatTable.cs','AmountId.MiraHeal, 70','AmountId.MiraHeal, 75'),('StatTable.cs','AmountId.Rail, 310','AmountId.Rail, 300'),
('StatTable.cs','33, 9,','33, 8,'),('StatTable.cs','HealthPerSecond = 1','HealthPerSecond = 2'),('UnitGrowth.cs','UnitKind.Core => StatTable.GateDamagePerMinute','UnitKind.Core => 0'),
('StatTable.cs','AmountId.Dragon, 300, HitKind.Magic','AmountId.Dragon, 300, HitKind.Physical'),('StatSheet.cs','ability.Slot == AbilitySlot.R','true'),('StatTable.cs','5_800, 1_900','5_800, 2_000'),
('AttackPace.cs','hasher.Add(LeftHundredths)','hasher.Add(0)'),('AttackPace.cs','hasher.Add(FilledBp)','hasher.Add(0)'),('LevelRules.cs','hasher.Add(Hundredths)','hasher.Add(Level)'),
('ExperienceRules.cs','h => h.Team != team && (h.HasPart || IsNear(h, place)));\n            return Shares(takers, _ =>','h => h.Team != team && IsNear(h, place));\n            return Shares(takers, _ =>'),
('StatSource.cs','amount < -StatTable.Most || amount > StatTable.Most','false'),('AttackPace.cs','isUnbroken ? LeftHundredths : 0L','LeftHundredths'),('AttackPace.cs','isCrit ? StatTable.FullBp : 0','isCrit ? FilledBp + Chance(critChanceBp) : 0'),
('LevelRules.cs','Math.Min(LevelRules.MostHundredths, (long)Hundredths + hundredths)','(long)Hundredths + hundredths')]
bad=0
for i,(f,a,b) in enumerate(M):
    s=open(B+f).read()
    if s.count(a)!=1: print(i,'NOT FOUND',s.count(a),a); continue
    open(B+f,'w').write(s.replace(a,b))
    o=subprocess.run('dotnet test Tests/Relay.Sim.Tests --nologo --filter "FullyQualifiedName~.Stats."',shell=True,capture_output=True,text=True).stdout
    open(B+f,'w').write(s)
    fails=sorted(set(re.findall(r'^  Failed Relay\.Sim\.Tests\.Stats\.(\w+\.\w+)',o,re.M)))
    print(i,'RED ' if fails else ('NOBUILD' if 'error CS' in o else 'GREEN!!'),f,a[:60],'|',' '.join(fails)[:150],flush=True)
Q
python3 /tmp/m.py
