cat > /tmp/b.py <<'P'
import subprocess
W='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'
B=[
('BotSmith.cs','return tick + at - age;','return tick + at - age + 12;','strike clock late'),
('BotSmith.cs','public const int ReadyPercent = 50;','public const int ReadyPercent = 0;','goes hurt'),
('BotSmith.cs','if (!isThere && Rank(scene) >= Party) return Wants.None;','','all three go'),
('BotSmith.cs','if (!(isThere && IsTheirs(smith, scene)) && !IsWorthTheRisk(scene)) return Wants.None;','','never minds foes'),
('BotSmith.cs','if (!(isThere && IsTheirs(smith, scene)) && !IsWorthTheRisk','if (!IsWorthTheRisk','leaves their claim'),
('BotSmith.cs','return BotWish.Ping(TeamPlan.Lane(scene.View));','return default;','no ping'),
('BotSmith.cs','if (Disturbs(scene) is SeenHero rival)','if (false && Disturbs(scene) is SeenHero rival)','claims beside a foe'),
('BotSmith.cs','Math.Max(DisturbMm, foe.Def.Basic.RangeMm + 500)','DisturbMm','claims under fire'),
('BotSmith.cs','if (smith.ClaimOf(foe.Id).HasValue) return Fight(scene, foe);','{ }','hits the nearer one'),
('BotSmith.cs','if (age < scene.Skill.SmithFromTicks && !isThere) return Wants.None;','','everybody early'),
('BotSmith.cs','if (!smith.IsKneeling && BotSmith.StrikesLeft(','if (false && BotSmith.StrikesLeft(','too late'),
('BotSmith.cs',"age < -SmithClock.WarnTicks || ",'','before the warning'),
('BotReflex.cs','public bool IsStepping(int tick) => tick > _stepsFrom && tick <= _stepsUntil;','public bool IsStepping(int tick) => false;','walks back'),
('BotReflex.cs','if (scene.Memory.SmithLands + 1 >= scene.Tick && !scene.View.Smith.IsKneeling) return true;','','arms down'),
('BotReflex.cs','if (memory.Smith.Next(100) >= scene.Skill.SmithPercent) return;','','all levels block alike'),
('BotReflex.cs','|| !IsNearestToSmith(scene, distance)) return;',') return;','all guards at once'),
('BotReflex.cs','if (scene.NearestFoe(SmithWaves.Return.RangeMm) is SeenHero foe) aim = foe.Place - scene.Me.Place;','','return at nobody'),
('BotPlayer.cs','if (_heldLooks > VainWalks) _side = -_side;','','one side only'),
('BotPlayer.cs','_heldLooks = isHeld ? _heldLooks + 1 : 0;','_heldLooks = 0;','stands at the wall'),
('MatchBots.cs','','','CONTROL'),
]
for f,a,b,name in B:
    p=W+f; s=open(p).read()
    if a:
        assert s.count(a)==1,(name,s.count(a)); open(p,'w').write(s.replace(a,b))
    r=subprocess.run('dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~BotSmithTests|FullyQualifiedName~Goes_along"',shell=True,capture_output=True,text=True).stdout
    open(p,'w').write(s)
    bad=sorted({l.split('Tests.')[-1].split(' [')[0] for l in r.splitlines() if l.startswith('  Failed ')})
    print(name,'->','COMPILE' if 'error CS' in r else bad or 'SURVIVED',flush=True)
P
python3 /tmp/b.py
