#!/usr/bin/env bash
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
S=Game/Packages/com.relay.core/Runtime/Sim; M=Tools/Relay.Tools/Matrix
git config user.email a@b.c; git config user.name x; git add -A; git commit -qm base
r(){ sed -i -E "$3" $2; if git diff --quiet; then echo "NOT APPLIED | $1"; return; fi
 o=$(dotnet run -c Release --project Tools/Relay.Tools -- matrix check 2>&1); c=$?; echo "exit $c | $(echo "$o"|tail -1|cut -c1-90) | changed $(echo "$o"|grep -c '^before') effect-flag $(echo "$o"|grep -c 'no verdict yet: EffectWithoutCause') | $1"; git checkout -q .; }
r "baseline (comment only)" Tools/Relay.Tools/Matrix/Pairs.cs '$ a // x'
r "buffer 4->3 ticks" $S/Casting/CastingStage.cs 's/BufferTicks = 4;/BufferTicks = 3;/'
r "release grace 250->0" $S/Combat/CombatStage.cs 's/ReleaseGraceMm = 250/ReleaseGraceMm = 0/'
r "guard ignores where the hit comes from" $S/Combat/CombatStage.cs 's/if \(!Angles.WithinHalfAngle\(open.Facing, hit.ToSource, guard.HalfAngleDegrees\)\) return false;//'
r "guard is not used up by a block" $S/Combat/CombatStage.cs 's/^( +)target.Guard = null;/\1/'
r "brace from every side" $S/Casting/Braces.cs 's/&& Angles.WithinHalfAngle\(cast.Aim, toSource, guard.HalfAngleDegrees\)//'
r "slow floor 50->90%" $S/Combat/HeroEffects.cs 's/MinSpeedBp = 5_000/MinSpeedBp = 9_000/'
r "stun one tick longer" $S/Combat/CombatStage.cs 's/world.Tick \+ status.Ticks\)/world.Tick + status.Ticks + 1)/'
r "stun cancels a cast in its recovery too" $S/Casting/CastingStage.cs 's/ && castTick <= ability.LastEffectTick\)/)/'
r "stun does not stop a cast" $S/Casting/CastingStage.cs 's/else if \(hero.Has\(StatusKind.Stun\) \&\& castTick/else if (castTick < 0 \&\& castTick/'
r "dash hits who stands behind" $S/Casting/Dashes.cs 's/if \(Vec2.Dot\(step, .*<= 0\) continue;//'
r "strike cone ignored" $S/Casting/CastingStage.cs 's/if \(!Angles.WithinHalfAngle\(cast.Aim, toTarget, strike.HalfAngleDegrees\)\) continue;//'
r "a perfect block gives no bonus" $S/Combat/CombatStage.cs 's/target.DamageBuff = bonusBp > 0/target.DamageBuff = bonusBp > 99999/'
r "dead may still release" $S/Casting/CastingStage.cs 's/if \(!hero.IsAlive \|\| !\(hero.Cast is ActiveCast cast\)\) continue;/if (!(hero.Cast is ActiveCast cast)) continue;/'
r "blocked hit still stuns" $S/Combat/CombatStage.cs 's/^( +)return;$/\1if (hit.Status is HitStatus q) HeroEffects.AddStatus(target, new Status(q.Kind, hit.SourceId, q.AmountBp, world.Tick + q.Ticks)); return;/'
r "refusal reason busy instead of disabled" $S/Casting/CastingStage.cs 's/CastRefusalReason.Disabled/CastRefusalReason.Busy/'
r "separation off" $S/Movement/Separation.cs 's/MostRounds = 200/MostRounds = 0/'
K=$S/Heroes
r "J W guard 60->20" $K/Jinwoo/JinwooKit.cs 's/halfAngleDegrees: 60/halfAngleDegrees: 20/'
r "J W guard 60->59" $K/Jinwoo/JinwooKit.cs 's/halfAngleDegrees: 60/halfAngleDegrees: 59/'
r "played page edited" docs/design/MATRIX.md 's/^\| jinwoo basic \| 6 \| 100 \|/| jinwoo basic | 7 | 999 |/'
r "BothLost and ShotFromTheGrave rows gone" docs/design/MATRIX.md '/^\| (BothLost|ShotFromTheGrave) /d'
r "unlock tick only" $K/Jinwoo/JinwooKit.cs 's/WithUltimateFrom\(0\)/WithUltimateFrom(1)/'
r "one fingerprint digit" Tools/Relay.Tools/Matrix/known.txt '3 s/\| ([0-9a-f])/| 0\1/'
