#!/usr/bin/env bash
export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
cat > /tmp/mut.py <<'XEOF'
import subprocess,sys,re,os
R='Game/Packages/com.relay.core/Runtime/Sim/'
P,C,E,H,K,A,F,CA=[R+x for x in('Projectiles/ProjectileStage.cs','Combat/CombatStage.cs','Combat/HeroEffects.cs','World/HeroState.cs','Heroes/Kite/KiteKit.cs','World/AbilityDef.cs','Replay/ReplayFile.cs','Casting/CastingStage.cs')]
M=[
('later same as first',P,'shot.HitIds.Length == 0 ? shot.Shot.Damage : shot.Shot.LaterDamage','shot.Shot.Damage'),
('shots hit structures',P,'!unit.IsAlive || unit.IsStructure ||','!unit.IsAlive ||'),
('shots hit the dead',P,'!unit.IsAlive || unit.IsStructure ||','unit.IsStructure ||'),
('camps no target',P,'unit.Team.HasValue && unit.Team != shot.TargetTeam','unit.Team != shot.TargetTeam'),
('own minions hit',P,'(shot.TargetTeam.HasValue && unit.Team.HasValue &&','(shot.TargetTeam.HasValue && unit.IsHero &&'),
('highest id wins tie',P,'time >= first','time > first'),
('through walls',P,'if (time > wall || (','if (('),
('camp share lost',P,', campBp: shot.Shot.CampBp',''),
('minion shot rank lost',P,'time, shot.Shot.ExecuteBelowBp,\n                        attackerRank: shot.AttackerRank','time, shot.Shot.ExecuteBelowBp,\n                        attackerRank: 0'),
('own move of units ignored',P,'Vec2 start = tick.SweptFrom(unit);','Vec2 start = unit.IsHero ? tick.SweptFrom(unit) : unit.Place;'),
('teleport swept',P,'Vec2 start = tick.SweptFrom(unit);','Vec2 start = unit.IsHero ? tick.StartPositions[unit.Id - 1] : unit.StartPlace;'),
('next basic not used up',C,'                hero.NextBasic = null;\n',''),
('blow lands at plain reach',C,'rangeMm + target.MoreReachMm + ReleaseGraceMm','basic.RangeMm + target.MoreReachMm + ReleaseGraceMm'),
('pursue plain reach',C,'hero.BasicRangeMm(world.Tick) + target.MoreReachMm','hero.Def.Basic.RangeMm + target.MoreReachMm'),
('speed for any source',C,'            if (!EntityIds.IsHero(hit.SourceId)) return true;\n','            if (guard.Haste is HasteDef h0) target.SpeedBuff = new SpeedBuff(h0.BonusBp, world.Tick + h0.Ticks);\n            if (!EntityIds.IsHero(hit.SourceId)) return true;\n'),
('cancel clears next basic',C,'            hero.Windup = null;\n            tick.AddEvent(world, SimEventKind.AttackCancelled','            hero.Windup = null; hero.NextBasic = null;\n            tick.AddEvent(world, SimEventKind.AttackCancelled'),
('W clears next basic',CA,'                hero.Guard = new GuardWindow','                hero.NextBasic = null;\n                hero.Guard = new GuardWindow'),
('expire in windup',H,'NextBasic?.EndTick <= tick && !Windup.HasValue','NextBasic?.EndTick <= tick'),
('range ignores windup',H,'(Windup.HasValue || next.EndTick > tick)','(next.EndTick > tick)'),
('range ignores end',H,'(Windup.HasValue || next.EndTick > tick)','(true)'),
('speed never ends',H,'            if (SpeedBuff?.EndTick <= tick) SpeedBuff = null;\n',''),
('hash without speed',H,'            SpeedBuff?.WriteTo(hasher);\n',''),
('hash without next',H,'            NextBasic?.WriteTo(hasher);\n',''),
('slow of own speed',E,'speed - Share(speed, slowBp)','speed - Share(own, slowBp)'),
('half of the raised speed',E,'own - Share(own, DamageFormula','speed - Share(speed, DamageFormula'),
('cap always own speed',E,'hero.CastWalkingBp < DamageFormula.FullBp ? Math.Min(speed, Share(own, hero.CastWalkingBp)) : speed','Math.Min(speed, Share(own, hero.CastWalkingBp))'),
('cap from raised speed',E,'Share(own, hero.CastWalkingBp)','Share(own + Share(own, hero.SpeedBuff?.BonusBp ?? 0), hero.CastWalkingBp)'),
('ShotDef hash without campBp',A,'            hasher.Add(CampBp);\n        }\n    }\n\n    /// <summary>\n    /// A short time','        }\n    }\n\n    /// <summary>\n    /// A short time'),
('replay mixes next basic',F,'writer.Signed(next.Ticks);\n                writer.Signed(next.MoreRangeMm)','writer.Signed(next.MoreRangeMm);\n                writer.Signed(next.Ticks)'),
('replay drops minions flag',F,'writer.Flag(shot.HitsMinionsAndCamps)','writer.Flag(false)'),
('no limit on later damage',A,'            if (!pierces && (laterDamage ?? damage) != damage)','            if (false)'),
('kit W angle 45',K,'halfAngleDegrees: 60','halfAngleDegrees: 45'),
('kit W window 7',K,'windowTicks: 6','windowTicks: 7'),
('kit R control 29',K,'controlTick: 30','controlTick: 29'),
('kit E control 12',K,'controlTick: 13','controlTick: 12'),
('kit Q width 900',K,'damage: 145, widthMm: 1_000','damage: 145, widthMm: 900'),
('kit R speed 21',K,'rangeMm: 14_000, speedMmPerSec: 20_000','rangeMm: 14_000, speedMmPerSec: 21_000'),
('kit R camps/minions off',K,'executeBelowBp: 0,\n                    hitsMinionsAndCamps: true),\n                unlock','executeBelowBp: 0),\n                unlock'),
('kit Q campBp 50%',K,'laterDamage: 95, hitsMinionsAndCamps: true','laterDamage: 95, hitsMinionsAndCamps: true, campBp: 5_000'),
('guard outlives: block gives no speed when it is on',C,'if (guard.Haste is HasteDef haste) target','if (guard.Haste is HasteDef haste && target.SpeedBuff == null) target'),
('shot not remembered as first when blocked/immune hero skipped',P,'shot.RememberHit(target.Id);\n','if (!(world.FindHero(target.Id)?.ImmuneEndTick > world.Tick)) shot.RememberHit(target.Id); else { shot.RememberHit(target.Id); }\n'),
]
part,parts=int(sys.argv[1]),int(sys.argv[2])
def run():
    b=subprocess.run('dotnet build Tests/Relay.Sim.Tests -v q --nologo',shell=True,capture_output=True,text=True)
    if b.returncode: return 'BUILD '+' '.join(sorted(set(re.findall(r'error [^\[]*',b.stdout)))[:2])
    t=subprocess.run('timeout 400 dotnet test Tests/Relay.Sim.Tests --no-build --nologo',shell=True,capture_output=True,text=True).stdout
    f=sorted(set(re.findall(r'^\s*(?:Failed|\[FAIL\]) (?:Relay\.Sim\.Tests\.)?(\S+)',t,re.M)))
    return (f'{len(f)} failed: '+', '.join(f[:14])) if f else 'SURVIVED '+t.strip().split('\n')[-1]
if part==0: print('BASE',run(),flush=True)
for i,(n,file,a,b) in enumerate(M[:-1]):
    if i%parts!=part: continue
    s=open(file,newline='').read(); crlf='\r\n' in s; u=s.replace('\r\n','\n')
    if u.count(a)!=1: print('NOMATCH',n,u.count(a),flush=True); continue
    open(file,'w',newline='').write(u.replace(a,b)); print(f'MUT {n}:',run(),flush=True); open(file,'w',newline='').write(s)
XEOF
python3 /tmp/mut.py 0 2
