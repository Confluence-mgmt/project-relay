cat > /tmp/m.py <<'X'
import subprocess
P='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'
M=[('BASE','BotKit.cs','namespace Relay.Sim','namespace  Relay.Sim'),
('no slips','BotPlayer.cs','Memory.Happens(Skill.SlipPercent)','Memory.Happens(0)'),
('slips far away','BotPlayer.cs','return BotWish.Walk(place + Beside());','return BotWish.Walk(place + Beside() + Beside() + Beside());'),
('no fidgets','BotPlayer.cs','Memory.Happens(Skill.FidgetPercent)','Memory.Happens(0)'),
('stands like a post','BotPlayer.cs','else if (view.Tick >= _waitsUntil)','else if (view.Tick >= _waitsUntil + 99999)'),
('no rest','BotKit.cs','scene.Tick + scene.Skill.RestTicks','scene.Tick'),
('notices at once','BotMemory.cs','tick + Random.Next(skill.NoticeTicks + 1)','tick'),
('no hesitation','BotMemory.cs','return isPressed || tick - FoeSince >= hesitateTicks;','return true;'),
('home like the exact','BotModes.cs','scene.HpPercent < scene.Skill.HomePercent) memory','scene.HpPercent < BotState.RetreatPercent) memory'),
('always a plan','BotMemory.cs','HasPlan = Happens(','HasPlan = true | Happens('),
('late like early','BotMemory.cs','view.Tick >= BotSkill.LateTick ? skill.LatePlanPercent : skill.PlanPercent','skill.PlanPercent'),
('not brave','BotScene.cs',' + Skill.BravePercent',''),
('archer far behind','Lanes.cs','Math.Min(scene.Me.Def.Basic.RangeMm, ArcherPostMm)','scene.Me.Def.Basic.RangeMm'),
('beginner is regular','BotSkill.cs','slipPercent: 50, fidgetPercent: 45, noticeTicks: 150, hesitateTicks: 30, homePercent: 20, bravePercent: 20, restTicks: 180','slipPercent: 40, fidgetPercent: 30, noticeTicks: 90, hesitateTicks: 20, homePercent: 24, bravePercent: 20, restTicks: 120'),
]
for n,f,a,b in M:
    s=open(P+f).read()
    if s.count(a)!=1: print('MUT',n,'NOT APPLIED',s.count(a)); continue
    open(P+f,'w').write(s.replace(a,b))
    o=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','-p:Optimize=true','--filter','FullyQualifiedName~Bots'],capture_output=True,text=True).stdout
    x=sorted({l.strip().split('Bots.')[-1][:60] for l in o.splitlines() if l.strip().startswith('Failed Relay')} | {l[-90:] for l in o.splitlines() if 'error CS' in l})[:4]
    print('MUT',n,'CAUGHT' if x else 'SURVIVED',x,flush=True); open(P+f,'w').write(s)
X
python3 /tmp/m.py