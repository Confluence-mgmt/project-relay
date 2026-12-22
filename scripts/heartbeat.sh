#!/usr/bin/env bash
# Shows that the loop is alive: updates the Heartbeat line in PROGRESS.md on main and renews the run lock.
#   scripts/heartbeat.sh <run-id> "<what is running now>"      when something happens, no timer
# Run it from the main checkout. Exit 3 means another run took over: stop.
set -euo pipefail
cd "$(dirname "$0")/.."
me=${1:?run id}; what=${2:?what is running now}
[ "$(git branch --show-current)" = main ] || { echo "heartbeat: run this on main"; exit 2; }
scripts/loop-lock.sh renew "$me"
git fetch -q origin main
# It pushes straight to main, so nothing unchecked may ride along. That happened twice on 22 December.
if [ "$(git rev-list --count origin/main..HEAD)" != 0 ]; then
  echo "heartbeat: lock renewed, but local main has commits that no check has passed. Run scripts/save-notes.sh first"; exit 4
fi
git pull -q --rebase --autostash origin main
HB="Heartbeat: $(date -u +%Y-%m-%dT%H:%MZ) | $me | ${what//$'\n'/ }" python3 -I - <<'P'
import os, re
p = "PROGRESS.md"; t = open(p, encoding="utf-8").read()
t, n = re.subn(r"^Heartbeat: .*$", lambda _: os.environ["HB"], t, count=1, flags=re.M)
assert n == 1, "PROGRESS.md has no Heartbeat line"
open(p, "w", encoding="utf-8").write(t)
P
git commit -q -m "Heartbeat [skip ci]" -- PROGRESS.md
git push -q origin main 2>/tmp/heartbeat.err || { cat /tmp/heartbeat.err; exit 1; }
grep -m1 '^Heartbeat:' PROGRESS.md
