#!/usr/bin/env bash
# One orchestrator at a time. Hourly runs can overlap, so each run takes this lock first.
#   scripts/loop-lock.sh acquire <run-id>   exit 0 = yours, exit 3 = another run holds it
#   scripts/loop-lock.sh renew   <run-id>   call at every report or merge, at least every 15 minutes (scripts/heartbeat.sh does it); exit 3 = you lost it, stop
#   scripts/loop-lock.sh release <run-id>
#   scripts/loop-lock.sh status
# The lock is one file on the branch "loop-state". A push that is not a fast-forward is refused by
# GitHub, so two runs can never both win. Nothing is force pushed or deleted.
# A lock not renewed for STALE_MIN minutes counts as abandoned.
set -euo pipefail
cd "$(dirname "$0")/.."
BRANCH=loop-state; STALE_MIN=${STALE_MIN:-20}
cmd=${1:?usage: loop-lock.sh acquire|renew|release|status [run-id]}; me=${2:-}
[ "$cmd" = status ] || [[ "$me" =~ ^[A-Za-z0-9._-]+$ ]] || { echo "lock: a simple run id is needed"; exit 2; }

owner=""; at=0; parent=""
if git ls-remote --exit-code --heads origin "$BRANCH" >/dev/null 2>&1; then
  git fetch -q origin "+refs/heads/$BRANCH:refs/remotes/origin/$BRANCH"
  parent=$(git rev-parse "refs/remotes/origin/$BRANCH")
  read -r owner at < <(git show "$parent:LOCK") || true
fi
now=$(date +%s); age=$(( (now - ${at:-0}) / 60 ))
held=no; [ -n "$owner" ] && [ "$owner" != free ] && [ "$age" -lt "$STALE_MIN" ] && held=yes

case $cmd in
  status)  echo "lock: owner=${owner:-none} age=${age}m held=$held"; exit 0 ;;
  acquire) if [ $held = yes ] && [ "$owner" != "$me" ]; then echo "lock: held by $owner for ${age}m"; exit 3; fi; new=$me ;;
  renew)   if [ "$owner" != "$me" ]; then echo "lock: lost to ${owner:-nobody}"; exit 3; fi; new=$me ;;
  release) if [ "$owner" != "$me" ]; then echo "lock: not yours, left alone"; exit 0; fi; new=free ;;
  *) echo "lock: unknown command $cmd"; exit 2 ;;
esac
blob=$(printf '%s %s\n' "$new" "$now" | git hash-object -w --stdin)
tree=$(printf '100644 blob %s\tLOCK\n' "$blob" | git mktree)
commit=$(git commit-tree "$tree" ${parent:+-p "$parent"} -m "loop lock: $cmd $me")
if git push -q origin "$commit:refs/heads/$BRANCH" 2>/tmp/loop-lock.err; then echo "lock: $cmd ok ($me)"
else echo "lock: push refused, another run got there first or GitHub is unreachable"; tail -3 /tmp/loop-lock.err; exit 3; fi
