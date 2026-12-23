#!/usr/bin/env bash
# The orchestrator's way to put notes, tickets and scripts on main: GitHub checks the commit first, then main moves to it.
#   scripts/save-notes.sh "<what changed>"
set -euo pipefail
cd "$(dirname "$0")/.."
[ "$(git branch --show-current)" = main ] || { echo "save-notes: run this on main"; exit 2; }
git add -A; git diff --cached --quiet || git commit -q -m "${1:?what changed}"
git fetch -q origin; git merge -q --no-edit origin/main
git checkout -q -B claude/notes
ok=0; scripts/ci.sh || ok=$?
git checkout -q main
[ $ok = 0 ] || exit $ok
# Only heartbeats may have landed meanwhile. They touch one line of PROGRESS.md.
git fetch -q origin; git merge -q --no-edit origin/main
git push -q origin main && echo "save-notes: on main ($(git rev-parse --short HEAD))"
