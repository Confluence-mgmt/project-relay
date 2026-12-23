#!/usr/bin/env bash
export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
git fetch -q --depth 1 origin bf0435b2520bf8e344e5ce9a31251ef5722b2b01
git worktree add -f /tmp/old bf0435b2520bf8e344e5ce9a31251ef5722b2b01 >/dev/null 2>&1
for d in "$PWD" /tmp/old; do ( cd $d; sed -i '/hasher.Add(f.Place.X);/d;/hasher.Add(f.Place.Y);/d' Tools/Relay.Tools/Matrix/Exchange.cs; dotnet run -c Release --project Tools/Relay.Tools -- matrix accept 2>&1 | tail -2; ) & done; wait
cp Tools/Relay.Tools/Matrix/known.txt /tmp/n.txt; echo "lines $(grep -c '|' /tmp/n.txt)"; diff /tmp/old/Tools/Relay.Tools/Matrix/known.txt /tmp/n.txt && echo "SAME WITHOUT PLACES"
git checkout -q -- Tools
# breaks
S=Game/Packages/com.relay.core/Runtime/Sim
T() { dotnet build Tests/Relay.Sim.Tests -v q --nologo 2>&1 | grep -E " error " | sort -u | head -2 | cut -c1-250; dotnet test Tests/Relay.Sim.Tests --no-build --nologo 2>&1 | grep -E "^\s+Failed |^(Passed|Failed)!" | cut -c1-170 | head -12; }
m() { cp $S/$2 /tmp/f.cs; python3 - "$S/$2" "$3" "$4" <<'PY'
import sys
p,a,b=sys.argv[1:]; s=open(p).read(); print('matches',s.count(a)); open(p,'w').write(s.replace(a,b))
PY
echo "### $1"; T; cp /tmp/f.cs $S/$2; }
echo "### BASE"; T
m "arrow ignores own way" Projectiles/ProjectileStage.cs 'Vec2 start = tick.SweptFrom(unit);' 'Vec2 start = unit.IsHero ? tick.SweptFrom(unit) : unit.Place;'
m "dash hit without its time" Casting/Dashes.cs 'hero.Position - Along(starts[met], ends[met], time), time, status' 'hero.Position - Along(starts[met], ends[met], time), default, status'
m "first step ignored" Casting/Dashes.cs 'bool hasLeft = !isFirstStep || hero.Position != starts[i];' 'bool hasLeft = isFirstStep || !isFirstStep;'
m "charge makes room for foes" Movement/Landings.cs 'dash.Hit.HasValue ? standing.FindAll(h => h.Team == hero.Team) : standing' 'standing'
m "foe lands in a charge" Movement/Landings.cs 'h.Team != hero.Team);' 'h.Team != hero.Team && h == hero);'
m "no side" Movement/Landings.cs 'if (place != end) return place;' 'if (place != end || hero != null) return place;'
m "same side for both teams" Movement/Landings.cs 'hero.Team == Team.Blue ? 1 : -1' 'hero.Team == Team.Blue ? 1 : 1'
