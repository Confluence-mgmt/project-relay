export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
python3 - <<'PYEND'
B=[('client: F only by the answer', 'Game/Packages/com.relay.client/Runtime/Client/MatchClient.cs', 'if (_claim == null) return false;', 'if (_claim == null || newest.Tick > 0) return false;', 'Tests/Relay.Client.Tests|SpecClient'), ('client: own hero without spec', 'Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs', 'hero.Take(spec, snapshot.Tick);', 'hero.Take(default, snapshot.Tick);', 'Tests/Relay.Client.Tests|SpecClient'), ('bots: arms down early', 'Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotReflex.cs', 'if (BotKit.IsAboutToShout(scene)) return true;', '', 'Tests/Relay.Sim.Tests|Specs|BotChoice'), ('bots: never shout', 'Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotKit.cs', 'if (CanShout(scene, distance))', 'if (distance < 0)', 'Tests/Relay.Sim.Tests|Specs|BotChoice'), ('dead get a gift', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Specs/SpecStage.cs', '                if (hero.IsAlive)\n                {\n                    foreach (int id in fallen)', '                if (true)\n                {\n                    foreach (int id in fallen)', 'Tests/Relay.Sim.Tests|Specs|BotChoice'), ('trail stays', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Specs/SpecStage.cs', 'new SpeedBuff(more, world.Tick + 1)', 'new SpeedBuff(more, world.Tick + 60)', 'Tests/Relay.Sim.Tests|Specs|BotChoice'), ('trail stacks', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Specs/SpecStage.cs', 'if (more > (hero.SpeedBuff?.BonusBp ?? 0))', 'if (more > 0)', 'Tests/Relay.Sim.Tests|Specs|BotChoice'), ('steady is slowed by Nail', 'Game/Packages/com.relay.core/Runtime/Sim/Combat/SpecHits.cs', ' && !SpecRules.IsSteady(victim, world.Tick))', ')', 'Tests/Relay.Sim.Tests|Specs|BotChoice'), ('Relentless nothing', 'Game/Packages/com.relay.core/Runtime/Sim/Combat/SpecHits.cs', 'if (done.LeapSoonerTicks > 0)', 'if (done.LeapSoonerTicks < 0)', 'Tests/Relay.Sim.Tests|Specs|BotChoice'), ('no twin', 'Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs', 'if (hero.ForSpecs is SpecHero archer && SpecRules.TakesTwin(archer, windup.StartTick))', 'if (hero.ForSpecs is SpecHero archer && SpecRules.TakesTwin(archer, windup.StartTick) && hero.Seat < 0)', 'Tests/Relay.Sim.Tests|Specs|BotChoice')]
import subprocess,re
for name,f,a,b,t in B:
    s=open(f).read()
    if s.count(a)!=1: print('BAD PATTERN',name,s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b))
    t=t.split('|'); flt='|'.join('FullyQualifiedName~'+x for x in t[1:])
    r=subprocess.run(['timeout','150','dotnet','test',t[0],'--nologo','--filter',flt],capture_output=True,text=True); o=r.stdout
    v='DOES NOT BUILD '+''.join(re.findall(r'error CS.*',o)[:1])[:200] if 'error CS' in o else 'caught' if 'Failed!' in o or r.returncode==124 else 'SURVIVED' if 'Passed!' in o else 'NO TEST '+o[-200:]
    print(v,'|',name,flush=True)
    open(f,'w').write(s)

PYEND
