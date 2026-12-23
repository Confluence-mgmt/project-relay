python3 - <<"X"
import subprocess
R='Game/Packages/com.relay.core/Runtime/Sim/'
F=R+'Stats/StatFormulas.cs';T=R+'Stats/StatTable.cs';I=R+'Items/ItemTable.cs'
M=[('BASE',F,'What a basic gives back','What a  basic gives back'),
('windup down',F,'(2L * baseTicks * StatTable.FullBp + pace) / (2 * pace)','(long)baseTicks * StatTable.FullBp / pace'),
('health heals on re-buy',F,'health + (highest - highestMax)','health + Math.Max(0, newMax - highestMax + 1) * 1'),
('highest forgets',F,', highest);',', newMax);'),
('dead rise',F,'health == 0 ? 0 : Math.Min','Math.Min'),
('no cut',F,'Math.Min(newMax, health + (highest - highestMax))','health + (highest - highestMax)'),
('sable pace',T,'3_150, 7','3_200, 7'),('mira pace',T,'2_850, 6','2_900, 6'),('jinwoo hp',T,'Line(88_000, 3_800)','Line(98_000, 3_800)'),
('dragon',T,'AmountId.Dragon, 200','AmountId.Dragon, 300'),('gate armor',T,'GateArmorPerMinute = 12','GateArmorPerMinute = 8'),
]
import re
s=open(I).read()
for m in re.finditer(r'Part\(.*?\)\)?,',s): M.append(('item '+m.group(0)[:60],I,m.group(0),re.sub(r'(\d+)(\)+,)$',lambda k:str(int(k.group(1))+1)+k.group(2),m.group(0))))
for n,(name,f,a,b) in enumerate(M):
    s=open(f).read()
    if s.count(a)<1 or a==b: print('MUT',name,'NOT APPLIED',flush=True); continue
    open(f,'w').write(s.replace(a,b,1))
    o=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~Stats|FullyQualifiedName~Items'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]
    x=[l.strip()[:90] for l in o.splitlines() if l.strip().startswith('Failed ')][:2]
    print('MUT',name,('COMPILE '+e[0][-150:]) if e else 'CAUGHT' if x else 'SURVIVED',x,flush=True); open(f,'w').write(s)
X
