cat > /tmp/m.py <<"Q"
import subprocess,re
B='Game/Packages/com.relay.core/Runtime/Sim/Stats/'
M=[('StatFormulas.cs','(2 * damage + divisor) / (2 * divisor)','damage / divisor'),
('StatFormulas.cs','(100 + Math.Min(StatTable.Most, Math.Max(0, resist)))','(100L + resist)'),
('StatFormulas.cs','return (int)Math.Max(0, left - Math.Max(0, lethality));','return (int)Math.Max(0, (Math.Max(0L, resist - (long)Math.Max(0, lethality))) * Math.Max(0, StatTable.FullBp - penetrationBp) / StatTable.FullBp);'),
('StatFormulas.cs','(baseTicks * 100L + divisor - 1) / divisor','baseTicks * 100L / divisor'),
('StatFormulas.cs','Math.Max(100L * StatTable.LeastBasicTicks, ','Math.Max(100L, '),
('StatFormulas.cs','((long)health * newMax + oldMax - 1) / oldMax','(long)health * newMax / oldMax'),
('StatFormulas.cs','return health == 0 ? 0 : health + newMax - oldMax;','return health + newMax - oldMax;'),
('StatFormulas.cs','HitKind.Magic => ResistThatCounts(target[StatKind.MagicResist], attacker[StatKind.MagicPenetration], 0)','HitKind.Magic => ResistThatCounts(target[StatKind.MagicResist], attacker[StatKind.MagicPenetration], attacker[StatKind.Lethality])'),
('StatFormulas.cs','Math.Min(value, StatTable.Most);','value;'),
('AttackPace.cs','(isUnbroken ? LeftHundredths : 0L)','LeftHundredths'),
('AttackPace.cs','FilledBp -= StatTable.FullBp;','FilledBp = 0;'),
('AttackPace.cs','Math.Min(bp, StatTable.FullBp)','bp'),
('StatSheet.cs','Hundred * Amount(_others) * StatTable.FullBp','Hundred * Amount(_others) * Share(_ofItemsBp)'),
('StatSheet.cs','- (value % divisor < 0 ? 1 : 0)',''),
('StatSheet.cs','if (isItem) _items = checked(_items + amount);','if (isItem) _items = Amount(checked(_items + amount));'),
('StatSheet.cs','ScalesWith.HealthFromItems => FromItems(StatKind.Health)','ScalesWith.HealthFromItems => Bonus(StatKind.Health)'),
('StatSheet.cs','ScalesWith.BonusAttackDamage => Bonus(StatKind.AttackDamage)','ScalesWith.BonusAttackDamage => FromItems(StatKind.AttackDamage)'),
('LevelRules.cs','Math.Min(LevelRules.MostHundredths, (long)Hundredths + hundredths)','(long)Hundredths + hundredths'),
('LevelRules.cs','level < StatTable.UltimateThirdLevel ? StatTable.UltimateSecondBp : StatTable.UltimateThirdBp','StatTable.UltimateSecondBp + (level < StatTable.UltimateThirdLevel ? 0 : StatTable.UltimateThirdBp)'),
('ExperienceRules.cs','(h.HasPart || IsNear(h, place))','IsNear(h, place)'),
('ExperienceRules.cs','hero.IsAlive && Ranges','Ranges'),
('ExperienceRules.cs','apart > 1 ? apart - 1','apart > 1 ? apart'),
('ExperienceRules.cs','takers.Sort((a, b) => a.HeroId.CompareTo(b.HeroId));',''),
('UnitGrowth.cs','UnitKind.Camp => StatTable.CampHealthPerMinute','UnitKind.Camp => StatTable.MinionHealthPerMinute'),
('UnitGrowth.cs','(100L + (long)Minutes(tick) * perMinute)','(100 + Minutes(tick) * 1L * perMinute * 0)'),
('StatTable.cs','Line(83_000, 3_300)','Line(83_000, 3_310)'),('StatTable.cs','{ 100, 65, 43 }','{ 100, 65, 44 }')]
bad=0
for i,(f,a,b) in enumerate(M):
    if i not in (13,14,16,25): continue
    s=open(B+f).read()
    if s.count(a)!=1: print(i,'NOT FOUND',s.count(a),a); continue
    open(B+f,'w').write(s.replace(a,b))
    o=subprocess.run('dotnet test Tests/Relay.Sim.Tests --nologo --filter "FullyQualifiedName~.Stats."',shell=True,capture_output=True,text=True).stdout
    open(B+f,'w').write(s)
    fails=sorted(set(re.findall(r'^  Failed Relay\.Sim\.Tests\.Stats\.(\w+\.\w+)',o,re.M)))
    print(i,'RED ' if fails else ('NOBUILD' if 'error CS' in o else 'GREEN!!'),f,a[:60],'|',' '.join(fails)[:150],flush=True)
Q
python3 /tmp/m.py
