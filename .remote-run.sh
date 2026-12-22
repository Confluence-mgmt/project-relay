#!/usr/bin/env bash
cat > /tmp/mut.py <<'PY'
import re
S='Game/Packages/com.relay.core/Runtime/Sim/'
def r(f,a,b,n=1):
    t=open(S+f).read(); assert t.count(a)>=1,(f,a); t=t.replace(a,b) if n==0 else t.replace(a,b,n); open(S+f,'w').write(t)
open(S+'M.cs','w').write('namespace Relay.Sim { internal static class M { public static readonly int N = int.Parse(System.Environment.GetEnvironmentVariable("MUT") ?? "0"); } }\n')
r('Casting/Braces.cs','&& Angles.WithinHalfAngle(cast.Aim, toSource, guard.HalfAngleDegrees)','&& (M.N==1 || Angles.WithinHalfAngle(M.N==2 ? hero.Facing : cast.Aim, toSource, guard.HalfAngleDegrees))')
r('World/AbilityDef.cs','castTick >= WindowTicks && castTick <= LastBraceTick','castTick >= WindowTicks + (M.N==3?1:0) && castTick <= LastBraceTick - (M.N==4?1:0)')
r('Combat/CombatStage.cs','Braces.TakenBp(target, hit.ToSource, world.Tick)','(M.N==5 && !hit.CanBeBlocked) || (M.N==6 && !EntityIds.IsHero(hit.SourceId)) ? DamageFormula.FullBp : Braces.TakenBp(target, hit.ToSource, world.Tick)')
r('Casting/Dashes.cs','if (!other.IsAlive || other.Team == heroes[self].Team) continue;','if ((!other.IsAlive && M.N!=7) || other.Team == heroes[self].Team) continue;\n if (M.N==8 && other.Cast?.DashStopped == true) continue;')
r('Casting/Dashes.cs','Vec2 move = ends[i] - starts[i];','Vec2 move = M.N==9 ? default : ends[i] - starts[i];')
r('Casting/Dashes.cs','if (Vec2.Dot(','if (M.N!=10 && Vec2.Dot(')
r('Casting/Dashes.cs','found.HasValue && time >= first','found.HasValue && (M.N==11 ? time < first : M.N==12 ? time > first : time >= first)')
r('Casting/Dashes.cs','hit.Damage, hero.AttackerBp,','hit.Damage, M.N==13 ? 10000 : hero.AttackerBp,')
r('Casting/Dashes.cs','time, status: hit.Status, attackerRank: hero.Rank','M.N==14 ? default : time, status: hit.Status, attackerRank: M.N==15 ? 0 : hero.Rank')
r('Casting/Dashes.cs','tick.Terrain.StopOf(starts[i], Along(starts[i], ends[i], time), hero.Def.RadiusMm)','M.N==16 ? Along(starts[i], ends[i], time) : tick.Terrain.StopOf(starts[i], Along(starts[i], ends[i], time), hero.Def.RadiusMm)')
r('Casting/Dashes.cs','isOver = true;','isOver = M.N!=17;')
r('Loop/Simulation.cs','if (released.Kind == SimEventKind.CastReleased) Rev','if (released.Kind == SimEventKind.CastReleased && !(M.N==18 && released.Amount==2)) Rev')
r('Combat/CombatStage.cs','DamageOn(target.Kind, hit));','DamageOn(target.Kind, hit, M.N==19 ? hit.CampBp : 10000));')
r('Combat/HeroEffects.cs','return Math.Min(speed, (int)((long)hero.Def.SpeedMmPerSec','return Math.Min(speed, (int)((long)(M.N==20 ? speed : hero.Def.SpeedMmPerSec)')
r('World/AbilityDef.cs','            hasher.Add(CampBp);','            if (M.N!=21) hasher.Add(CampBp);')
r('World/AbilityDef.cs','            hasher.Add(Hit.HasValue);\n            Hit?.WriteTo(hasher);','            if (M.N!=22) { hasher.Add(Hit.HasValue); Hit?.WriteTo(hasher); }')
r('World/AbilityDef.cs','            hasher.Add(Brace.HasValue);\n            Brace?.WriteTo(hasher);','            if (M.N!=23) { hasher.Add(Brace.HasValue); Brace?.WriteTo(hasher); }')
r('World/AbilityDef.cs','            AbilityDef.Write(hasher, Status);\n            hasher.Add(CampBp)','            AbilityDef.Write(hasher, Status);\n            hasher.Add(CampBp)') if False else None
r('Heroes/Jinwoo/JinwooKit.cs','private const int CampBp = 3_600;','private static int CampBp => M.N==25 ? 3_000 : M.N==26 ? 4_200 : M.N==27 ? 3_300 : M.N==28 ? 3_900 : M.N==29 ? 10_000 : 3_600;')
r('Combat/CombatStage.cs','if (target.IsAlive && (long)target.Hp *','if (target.IsAlive && !(M.N==30 && Braces.TakenBp(target, hit.ToSource, world.Tick) < 10000) && (long)target.Hp *')
r('Heroes/Braum/BraumKit.cs','controlTick: 14','controlTick: M.N==31 ? 15 : 14')
r('Casting/Dashes.cs','if (step != default) ends[i] = tick.Terrain','if (M.N==32) { if (step != default) ends[i] = starts[i] + step; } else if (step != default) ends[i] = tick.Terrain')
r('Casting/CastingStage.cs','if (ability.Guard.HasValue) hero.Guard = null;','if (M.N!=24 && (M.N==33 || ability.Guard.HasValue)) hero.Guard = null;')
r('World/AbilityDef.cs','if (dash is DashDef way && way.Hit.HasValue','if (M.N!=34 && dash is DashDef way && way.Hit.HasValue')
r('Combat/CombatStage.cs','Compare(hits[place - 1], hit) > 0','Compare(hits[place - 1], hit) > (M.N==35 ? -1 : 0)')
PY
python3 /tmp/mut.py || exit 1
dotnet build Tests/Relay.Sim.Tests -v q 2>&1 | grep -E "error|Error" | head
for m in 0 6 11 12 13 14 15 16 18 24 33 34 35; do
 echo "## $m"
 MUT=$m dotnet test Tests/Relay.Sim.Tests --no-build --filter "FullyQualifiedName~BraumTests|FullyQualifiedName~Combat|FullyQualifiedName~AbilityDef|FullyQualifiedName~Casting" 2>&1 | grep -E "^\s+Failed |Passed!|Failed!|error" | cut -c1-170 | head -8
done
echo DONE
