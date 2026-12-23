cat > /tmp/m.py <<'PYEND'
import subprocess,re
W='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'
M=[
('nothing broken','BotMemory.cs','PlanTicks = 30','PlanTicks = 30'),
('plan at every look','BotMemory.cs','PlanTicks = 30 * Simulation.TicksPerSecond','PlanTicks = 1'),
('mood at every look','BotMemory.cs','MoodTicks = 10 * Simulation.TicksPerSecond','MoodTicks = 1'),
('FoeSince never reset','BotModes.cs','                scene.Memory.FoeSince = -1;\n',''),
('steps at every look','BotPlayer.cs','RestlessTicks = 2 * Simulation.TicksPerSecond','RestlessTicks = 2'),
('steps of 8 m','BotPlayer.cs','return BotWish.Walk(wish.Place + Beside());','return BotWish.Walk(wish.Place + Beside() + Beside() + Beside() + Beside() + Beside() + Beside());'),
('hands not from the seed','BotPlayer.cs','new Vec2(Memory.Error(SlipMm), Memory.Error(SlipMm))','new Vec2(new System.Random().Next(-SlipMm, SlipMm), Memory.Error(SlipMm))'),
('stuck is not waiting','BotPlayer.cs','VainWalks = 2','VainWalks = 2000000'),
('guard waits for the rest','BotReflex.cs','if (!memory.Happens(scene.Skill.GuardPercent)) continue;','if (!memory.Happens(scene.Skill.GuardPercent) || scene.Tick < memory.NextPressTick) continue;'),
('strong planPercent 0','BotSkill.cs','planPercent: 15,','planPercent: 0,'),
('block depends on the plan','BotKit.cs','scene.HasSense && IsBlocking','scene.HasPlan && IsBlocking'),
('chase depends on the plan','BotModes.cs','if (!scene.HasSense || distance','if (!scene.HasPlan || distance'),
('stays at the gate','BotModes.cs','else if (scene.HasSense && scene.IsLastMomentToLeave())','else if (false)'),
('fights under the gate','BotModes.cs','if (!isKill && scene.HasSense && scene.DangerAt(foe.Place).HasValue) continue;',''),
('assault under the gate','BotModes.cs',' && !(scene.HasSense && scene.DangerAt(foe.Place).HasValue)',''),
]
for n,p,a,b in M:
    s=open(W+p).read(); assert s.count(a)==1,(n,s.count(a))
    open(W+p,'w').write(s.replace(a,b))
    o=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~BotHandsTests'],capture_output=True,text=True).stdout
    r=re.findall(r'^\s+Failed \S+\.(\S+)',o,re.M) or re.findall(r'error (.*)',o)[:1]
    print(('CAUGHT ' if r else 'SURVIVED ' if 'Passed!' in o else 'ODD ')+n,r,flush=True)
    open(W+p,'w').write(s)
PYEND
python3 -I /tmp/m.py
