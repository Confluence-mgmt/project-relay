#!/usr/bin/env bash
# Merges one approved pull request, only when GitHub's check is green on its latest commit.
#   scripts/merge-pr.sh <number>
# The orchestrator runs it after a reviewer approves. It brings the branch up to date with main first.
set -euo pipefail
n=${1:?pull request number}; R=repos/Confluence-mgmt/project-relay
# A pull request aimed at another branch would "merge" and never reach main (#99, 23 December).
base=$(gh api "$R/pulls/$n" --jq .base.ref)
[ "$base" = main ] || { echo "#$n is aimed at $base, not at main. Set its target to main, look at its files again, then merge."; exit 2; }
# Checks the branch joined with main as it is NOW. If another change reaches main while the check runs, it joins and checks again:
# on 23 December #113 and #114 were each green alone and red together. Notes on main do not count.
newer() { gh api "$R/compare/$sha...main" --jq '[.files[]?.filename|select(test("^docs/|^[A-Z]+\\.md$")|not)]|length'; }   # files on main that this branch lacks
for try in 1 2 3 4; do
  sha=$(gh api "$R/pulls/$n" --jq .head.sha); s=none
  if [ "$(newer)" != 0 ]; then
    gh api -X PUT "$R/pulls/$n/update-branch" >/dev/null 2>&1 || true
    sleep 6; sha=$(gh api "$R/pulls/$n" --jq .head.sha)
  fi
  for _ in $(seq 1 90); do
    s=$(gh api "$R/commits/$sha/check-runs" --jq '[.check_runs[]|select(.name=="check" or .name=="animation")]|group_by(.name)|map(sort_by(.started_at)|last)|(map(select(.conclusion!="success" and .status=="completed"))+map(select(.status!="completed"))+.)[0]|"\(.status) \(.conclusion)"' 2>/dev/null || true)
    case "$s" in "completed "*) break ;; esac
    sleep 8
  done
  echo "#$n ${sha:0:7} check: $s"
  [ "$s" = "completed success" ] || exit 1
  new=$(newer)
  if [ "$new" = 0 ]; then
    gh api -X PUT "$R/pulls/$n/merge" -f merge_method=merge -f "sha=$sha" --jq '"#'"$n"' merged: \(.merged)"'; exit
  fi
  echo "#$n: main got $new changed files meanwhile, joining and checking again"
done
echo "#$n: main moved four times, not merged"; exit 1
